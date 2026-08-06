import { CommonModule } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import { Component, OnDestroy, OnInit, inject } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Subscription, finalize } from 'rxjs';

import {
  PipelineDefinition,
  PipelineDefinitionApiService,
  FtpRemoteFile,
  PipelineRunResult,
  PipelineStatusUpdate,
  PipelineStep,
  PipelineStepType,
  SavePipelineDefinition
} from '../../core/services/pipeline-definition-api.service';
import { MappingDetailsResponse } from '../../core/models/mapping.models';
import { MappingApiService } from '../../core/services/mapping-api.service';
import { RoleService } from '../../core/services/role.service';
import { readExcelColumns } from '../mappings/source-mapping-page/excel-column-reader';

interface StepCatalogItem {
  type: PipelineStepType;
  name: string;
  description: string;
  icon: string;
}

interface MappingConnectionView {
  sourceField: string;
  targetField: string;
  transformType: string;
  sequence: number;
}

const STEP_CATALOG: StepCatalogItem[] = [
  { type: 'source', name: 'Kaynak dosya', description: 'Dosyayı yükle ve oku', icon: '⇧' },
  { type: 'pattern-detection', name: 'Desen tanıma', description: 'Satır uzunluğundan deseni bul', icon: '⌕' },
  { type: 'parse', name: 'Ayrıştırma', description: 'Sabit genişlikli alanları ayır', icon: '≡' },
  { type: 'validation', name: 'Doğrulama', description: 'Seçilen aşamadaki veriyi doğrula', icon: '♢' },
  { type: 'mapping', name: 'Alan eşleştirme', description: 'Kaynak alanları hedefe eşleştir', icon: '⇄' },
  { type: 'transform', name: 'Dönüştürme', description: 'Çıktıyı dönüştür', icon: '↻' },
  { type: 'output', name: 'Çıktı oluştur', description: 'TXT veya JSON çıktı hazırla', icon: '□' },
  { type: 'save', name: 'Onay ve kaydet', description: 'Sonucu kaydet', icon: '✓' },
  { type: 'notification', name: 'Bildirim', description: 'Çalışma sonucunu bildir', icon: '◉' }
];

const VISUAL_UPDATE_INTERVAL_MS = 350;

@Component({
  selector: 'app-pipeline-builder-page',
  standalone: true,
  imports: [CommonModule, FormsModule],
  templateUrl: './pipeline-builder-page.component.html',
  styleUrl: './pipeline-builder-page.component.css'
})
export class PipelineBuilderPageComponent implements OnInit, OnDestroy {
  private readonly api = inject(PipelineDefinitionApiService);
  private readonly mappingApi = inject(MappingApiService);
  private readonly roleService = inject(RoleService);
  private readonly subscriptions = new Subscription();
  private readonly displayLanguage = (
    document.documentElement.lang
    || navigator.language
    || 'en'
  ).toLowerCase();
  private readonly visualUpdateQueue: PipelineStatusUpdate[] = [];
  private visualUpdateTimer?: ReturnType<typeof setTimeout>;
  private pendingRunResult?: PipelineRunResult;
  private backendRunFinished = false;

  protected readonly catalog = STEP_CATALOG;
  protected readonly addableCatalog = STEP_CATALOG.filter(
    item => item.type !== 'source' && item.type !== 'output'
  );
  protected definitions: PipelineDefinition[] = [];
  protected mappingOptions: MappingDetailsResponse[] = [];
  protected isLoadingMappings = false;
  protected selected?: PipelineDefinition;
  protected draft: SavePipelineDefinition = this.emptyDraft();
  protected selectedFile?: File;
  protected sourceType: 'upload' | 'ftp' = 'upload';
  protected ftpPath = '';
  protected ftpFiles: FtpRemoteFile[] = [];
  protected saveOutputToFtp = false;
  protected isLoadingFtpFiles = false;
  protected runResult?: PipelineRunResult;
  protected liveStatuses = new Map<string, PipelineStatusUpdate>();
  protected mappingConnections = new Map<string, MappingConnectionView[]>();
  protected isLoading = false;
  protected isSaving = false;
  protected isRunning = false;
  protected errorMessage = '';
  protected feedbackMessage = '';
  protected draggedIndex = -1;
  protected searchExpanded = false;
  protected pipelineSearchTerm = '';

  protected get isAdmin(): boolean {
    return this.roleService.isAdmin();
  }

  protected get canRunSelected(): boolean {
    return !!this.selected
      && this.selected.status === 'active'
      && (this.sourceType === 'ftp'
        ? !!this.ftpPath.trim()
        : !!this.selectedFile)
      && !this.isRunning;
  }

  protected get outputText(): string {
    if (this.runResult?.output === undefined
      || this.runResult.output === null) {
      return '';
    }
    const fileContent = this.readFileContent(this.runResult.output);
    return fileContent ?? (
      typeof this.runResult.output === 'string'
        ? this.runResult.output
        : JSON.stringify(this.runResult.output, null, 2)
    );
  }

  protected get outputType(): 'TXT' | 'JSON' {
    return this.runResult
      && (typeof this.runResult.output === 'string'
        || this.readFileContent(this.runResult.output) !== null)
      ? 'TXT'
      : 'JSON';
  }

  protected get filteredDefinitions(): PipelineDefinition[] {
    const term = this.pipelineSearchTerm
      .trim()
      .toLocaleLowerCase('tr-TR');
    if (!term) {
      return this.definitions;
    }
    return this.definitions.filter(definition =>
      [definition.name, definition.description ?? '']
        .join(' ')
        .toLocaleLowerCase('tr-TR')
        .includes(term)
    );
  }

  protected togglePipelineSearch(): void {
    this.searchExpanded = !this.searchExpanded;
    if (!this.searchExpanded) {
      this.pipelineSearchTerm = '';
    }
  }

  ngOnInit(): void {
    this.subscriptions.add(
      this.api.updates$.subscribe(update => {
        this.enqueueVisualUpdate(update);
      })
    );
    this.loadDefinitions();
    if (this.isAdmin) {
      this.loadMappingOptions();
    }
  }

  ngOnDestroy(): void {
    this.resetVisualPlayback();
    this.subscriptions.unsubscribe();
    void this.api.disconnect();
  }

  protected newDefinition(): void {
    this.selected = undefined;
    this.draft = this.emptyDraft();
    this.errorMessage = '';
    this.feedbackMessage = '';
  }

  protected selectDefinition(definition: PipelineDefinition): void {
    this.selected = definition;
    this.draft = {
      name: definition.name,
      description: definition.description ?? '',
      status: definition.status,
      steps: this.normalizeSteps(definition.steps).map(step => ({
        ...step,
        settings: { ...step.settings }
      }))
    };
    this.resetRun();
  }

  protected addStep(item: StepCatalogItem): void {
    const steps = [...this.draft.steps];
    steps.splice(Math.max(1, steps.length - 1), 0, {
      id: crypto.randomUUID().replaceAll('-', ''),
      type: item.type,
      name: item.name,
      settings: item.type === 'validation' ? { scope: 'current' } : {}
    });
    this.draft.steps = steps;
  }

  protected removeStep(index: number): void {
    if (this.isFixedStep(index)) {
      return;
    }
    this.draft.steps = this.draft.steps.filter((_, current) => current !== index);
  }

  protected moveStep(index: number, direction: -1 | 1): void {
    const target = index + direction;
    if (this.isFixedStep(index)
      || target <= 0
      || target >= this.draft.steps.length - 1) {
      return;
    }
    const steps = [...this.draft.steps];
    [steps[index], steps[target]] = [steps[target], steps[index]];
    this.draft.steps = steps;
  }

  protected dragStart(index: number): void {
    this.draggedIndex = this.isFixedStep(index) ? -1 : index;
  }

  protected drop(index: number): void {
    if (this.draggedIndex < 0 || this.draggedIndex === index) {
      return;
    }
    if (index === 0 || index === this.draft.steps.length - 1) {
      return;
    }
    const steps = [...this.draft.steps];
    const [step] = steps.splice(this.draggedIndex, 1);
    steps.splice(index, 0, step);
    this.draft.steps = steps;
    this.draggedIndex = -1;
  }

  protected save(): void {
    if (!this.draft.name.trim() || this.draft.steps.length === 0) {
      this.errorMessage = 'Pipeline adı ve en az bir adım zorunludur.';
      return;
    }
    this.isSaving = true;
    this.errorMessage = '';
    this.feedbackMessage = '';
    const request: SavePipelineDefinition = {
      ...this.draft,
      name: this.draft.name.trim(),
      description: this.draft.description?.trim(),
      steps: this.draft.steps.map(step => ({
        ...step,
        name: step.name.trim(),
        settings: { ...step.settings }
      }))
    };
    const operation = this.selected
      ? this.api.update(this.selected.id, request)
      : this.api.create(request);
    this.subscriptions.add(operation.pipe(finalize(() => {
      this.isSaving = false;
    })).subscribe({
      next: definition => {
        this.feedbackMessage = definition.status === 'active'
          ? 'Pipeline aktif kaydedildi ve kullanıcı ekranına açıldı.'
          : 'Pipeline taslak kaydedildi. Kullanıcı ekranında görünmez.';
        this.loadDefinitions(definition.id);
      },
      error: error => {
        this.errorMessage = this.readError(error, 'Pipeline kaydedilemedi.');
      }
    }));
  }

  protected deleteSelected(): void {
    if (!this.selected
      || !window.confirm(`“${this.selected.name}” pipeline tanımı silinsin mi?`)) {
      return;
    }
    this.subscriptions.add(this.api.delete(this.selected.id).subscribe({
      next: () => {
        this.newDefinition();
        this.loadDefinitions();
      },
      error: error => {
        this.errorMessage = this.readError(error, 'Pipeline silinemedi.');
      }
    }));
  }

  protected async chooseFile(event: Event): Promise<void> {
    const input = event.target as HTMLInputElement;
    const file = input.files?.[0];
    this.errorMessage = '';
    this.resetRun();
    if (!file) {
      this.selectedFile = undefined;
      return;
    }

    try {
      if (file.name.toLowerCase().endsWith('.csv')) {
        const excel = await readExcelColumns(file);
        this.selectedFile = new File(
          [JSON.stringify(excel.records)],
          file.name.replace(/\.csv$/i, '.json'),
          { type: 'application/json' }
        );
      } else {
        this.selectedFile = file;
      }
    } catch (error) {
      this.selectedFile = undefined;
      this.errorMessage = error instanceof Error
        ? error.message
        : 'Dosya okunamadı.';
      input.value = '';
    }
  }

  protected changeSourceType(): void {
    this.errorMessage = '';
    this.resetRun();
    if (this.sourceType === 'ftp') {
      this.loadFtpFiles();
    }
  }

  protected loadFtpFiles(): void {
    if (this.isLoadingFtpFiles) {
      return;
    }
    this.isLoadingFtpFiles = true;
    this.ftpPath = '';
    this.subscriptions.add(this.api.getFtpFiles().pipe(finalize(() => {
      this.isLoadingFtpFiles = false;
    })).subscribe({
      next: files => {
        this.ftpFiles = files;
        this.ftpPath = files[0]?.path ?? '';
        if (files.length === 0) {
          this.errorMessage = 'FTP klasöründe uygun dosya bulunamadı.';
        }
      },
      error: error => {
        this.ftpFiles = [];
        this.errorMessage = this.readError(
          error,
          'FTP dosyaları alınamadı.');
      }
    }));
  }

  protected async run(): Promise<void> {
    if (!this.selected || !this.canRunSelected) {
      return;
    }
    const runId = crypto.randomUUID().replaceAll('-', '');
    this.liveStatuses.clear();
    this.mappingConnections.clear();
    this.mappingConnections = new Map(this.mappingConnections);
    this.resetVisualPlayback();
    this.backendRunFinished = false;
    this.pendingRunResult = undefined;
    this.runResult = undefined;
    this.errorMessage = '';
    this.isRunning = true;
    try {
      await this.api.connect(runId);
    } catch {
      this.isRunning = false;
      this.errorMessage = 'Canlı durum bağlantısı kurulamadı.';
      return;
    }
    this.subscriptions.add(this.api.run(
      this.selected.id,
      this.selectedFile,
      runId,
      this.isAdmin ? 'admin' : 'user',
      this.sourceType,
      this.sourceType === 'ftp' ? this.ftpPath.trim() : undefined,
      this.saveOutputToFtp
    ).pipe(finalize(() => {
      this.backendRunFinished = true;
      void this.api.disconnect();
      this.finishVisualRunIfReady();
    })).subscribe({
      next: result => {
        this.pendingRunResult = result;
        this.finishVisualRunIfReady();
      },
      error: error => {
        this.resetVisualPlayback();
        this.isRunning = false;
        this.errorMessage = this.readError(error, 'Pipeline çalıştırılamadı.');
      }
    }));
  }

  private enqueueVisualUpdate(update: PipelineStatusUpdate): void {
    this.visualUpdateQueue.push(update);
    if (this.visualUpdateTimer === undefined) {
      this.playNextVisualUpdate();
    }
  }

  private playNextVisualUpdate(): void {
    const update = this.visualUpdateQueue.shift();
    if (update) {
      this.applyVisualUpdate(update);
    }

    this.visualUpdateTimer = setTimeout(() => {
      this.visualUpdateTimer = undefined;
      if (this.visualUpdateQueue.length > 0) {
        this.playNextVisualUpdate();
        return;
      }
      this.finishVisualRunIfReady();
    }, VISUAL_UPDATE_INTERVAL_MS);
  }

  private applyVisualUpdate(update: PipelineStatusUpdate): void {
    this.liveStatuses.set(update.stage, update);
    this.liveStatuses = new Map(this.liveStatuses);
    if (!update.sourceField || !update.targetField) {
      return;
    }

    const connections = [
      ...(this.mappingConnections.get(update.stage) ?? [])
    ];
    if (connections.some(item =>
      item.sourceField === update.sourceField
      && item.targetField === update.targetField)) {
      return;
    }

    connections.push({
      sourceField: update.sourceField,
      targetField: update.targetField,
      transformType: update.transformType ?? 'direct',
      sequence: update.sequence ?? connections.length + 1
    });
    connections.sort((left, right) => left.sequence - right.sequence);
    this.mappingConnections.set(update.stage, connections);
    this.mappingConnections = new Map(this.mappingConnections);
  }

  private finishVisualRunIfReady(): void {
    if (!this.backendRunFinished
      || this.visualUpdateQueue.length > 0
      || this.visualUpdateTimer !== undefined) {
      return;
    }
    this.runResult = this.pendingRunResult;
    this.pendingRunResult = undefined;
    this.isRunning = false;
  }

  private resetVisualPlayback(): void {
    if (this.visualUpdateTimer !== undefined) {
      clearTimeout(this.visualUpdateTimer);
      this.visualUpdateTimer = undefined;
    }
    this.visualUpdateQueue.length = 0;
  }

  protected downloadOutput(): void {
    if (!this.runResult || !this.outputText || this.hasRunError()) {
      return;
    }
    const isText = this.outputType === 'TXT';
    const blob = new Blob([this.outputText], {
      type: isText ? 'text/plain;charset=utf-8' : 'application/json;charset=utf-8'
    });
    const link = document.createElement('a');
    link.href = URL.createObjectURL(blob);
    const sourceName = this.runResult.fileName.replace(/\.[^.]+$/, '');
    link.download = `${sourceName}.output.${isText ? 'txt' : 'json'}`;
    link.click();
    URL.revokeObjectURL(link.href);
  }

  protected stepStatus(step: PipelineStep): string {
    return this.liveStatuses.get(step.id)?.status
      ?? this.runResult?.steps.find(item => item.stepId === step.id)?.status
      ?? 'pending';
  }

  protected stepMessage(step: PipelineStep): string {
    const message = this.liveStatuses.get(step.id)?.message
      ?? this.runResult?.steps.find(item => item.stepId === step.id)?.message
      ?? '';
    return this.stepStatus(step) === 'error'
      ? this.formatPipelineError(message)
      : message;
  }

  protected stepDetails(step: PipelineStep): Array<{ label: string; value: string }> {
    const details = this.runResult?.steps.find(
      item => item.stepId === step.id
    )?.details;
    return Object.entries(details ?? {}).map(([label, value]) => ({
      label,
      value
    }));
  }

  protected statusLabel(status: string): string {
    switch (status) {
      case 'running':
        return 'Çalışıyor';
      case 'completed':
        return 'Tamamlandı';
      case 'warning':
        return 'Uyarı';
      case 'error':
        return 'Hata';
      default:
        return 'Bekliyor';
    }
  }

  protected hasRunError(): boolean {
    return this.runResult?.steps.some(step => step.status === 'error') === true;
  }

  protected errorSteps(): PipelineRunResult['steps'] {
    return this.runResult?.steps.filter(step => step.status === 'error') ?? [];
  }

  protected errorDetails(message?: string): string[] {
    if (!message?.trim()) {
      return ['Bu adım başarısız oldu ancak ayrıntılı hata mesajı alınamadı.'];
    }
    return message
      .split('|')
      .map(detail => this.formatPipelineError(detail.trim()))
      .filter(Boolean);
  }

  protected connectionsFor(stepId: string): MappingConnectionView[] {
    return this.mappingConnections.get(stepId) ?? [];
  }

  protected catalogItem(type: PipelineStepType): StepCatalogItem {
    return this.catalog.find(item => item.type === type) ?? this.catalog[0];
  }

  protected mappingOptionLabel(mapping: MappingDetailsResponse): string {
    const kind = mapping.isTemplate ? 'Şablon' : 'Mapping';
    const institution = mapping.institution
      ? ` · ${mapping.institution}`
      : '';
    return `${mapping.name}${institution} — ${kind}`;
  }

  protected isFixedStep(index: number): boolean {
    return index === 0 || index === this.draft.steps.length - 1;
  }

  private loadDefinitions(selectId?: string): void {
    this.isLoading = true;
    this.subscriptions.add(this.api.getAll(!this.isAdmin).pipe(finalize(() => {
      this.isLoading = false;
    })).subscribe({
      next: definitions => {
        this.definitions = definitions;
        const next = definitions.find(item => item.id === selectId)
          ?? definitions.find(item => item.id === this.selected?.id)
          ?? definitions[0];
        if (next) {
          this.selectDefinition(next);
        } else if (this.isAdmin) {
          this.newDefinition();
        }
      },
      error: error => {
        this.errorMessage = this.readError(error, 'Pipeline listesi alınamadı.');
      }
    }));
  }

  private loadMappingOptions(): void {
    this.isLoadingMappings = true;
    this.subscriptions.add(this.mappingApi.getMappings().pipe(finalize(() => {
      this.isLoadingMappings = false;
    })).subscribe({
      next: mappings => {
        this.mappingOptions = mappings
          .filter(mapping =>
            mapping.isTemplate || mapping.status === 'completed')
          .sort((left, right) =>
            left.name.localeCompare(right.name, 'tr'));
      },
      error: error => {
        this.errorMessage = this.readError(
          error,
          'Mapping ve şablon listesi alınamadı.');
      }
    }));
  }

  private resetRun(): void {
    this.runResult = undefined;
    this.liveStatuses.clear();
    this.mappingConnections.clear();
  }

  private normalizeSteps(steps: PipelineStep[]): PipelineStep[] {
    const middle = steps.filter(
      step => step.type !== 'source' && step.type !== 'output'
    );
    return [
      {
        id: steps.find(step => step.type === 'source')?.id
          ?? crypto.randomUUID().replaceAll('-', ''),
        type: 'source',
        name: 'Kaynak dosya',
        settings: {}
      },
      ...middle,
      {
        id: steps.find(step => step.type === 'output')?.id
          ?? crypto.randomUUID().replaceAll('-', ''),
        type: 'output',
        name: 'Çıktı oluştur',
        settings: {}
      }
    ];
  }

  private emptyDraft(): SavePipelineDefinition {
    return {
      name: '',
      description: '',
      status: 'active',
      steps: [
        {
          id: crypto.randomUUID().replaceAll('-', ''),
          type: 'source',
          name: 'Kaynak dosya',
          settings: {}
        },
        {
          id: crypto.randomUUID().replaceAll('-', ''),
          type: 'output',
          name: 'Çıktı oluştur',
          settings: {}
        }
      ]
    };
  }

  private readError(error: unknown, fallback: string): string {
    if (error instanceof HttpErrorResponse) {
      const errors = error.error?.errors;
      if (Array.isArray(errors)) {
        return errors.join(' ');
      }
      return error.error?.detail || error.error?.title || fallback;
    }
    return fallback;
  }

  private formatPipelineError(message: string): string {
    if (!this.displayLanguage.startsWith('tr')) {
      return message
        .replace(
          /Sabit genişlikli dosya deseni algılanamadı\.?/gi,
          'Fixed-width pattern could not be detected.'
        )
        .replace(
          /Zorunlu hedef alan ['“]([^'”]+)['”] için eşleşen değer bulunamadı\./gi,
          "Required target field '$1' has no mapped value."
        )
        .replace(
          /Kaynak dosyada ['“]([^'”]+)['”] alanı bulunamadı\./gi,
          "Source field '$1' was not found in the input."
        )
        .replace(
          /['“]([^'”]+)['”] hedef alanı sabit genişlikli çıktı oluşturulurken kesildi\./gi,
          "Target field '$1' was truncated while building fixed-width output."
        )
        .replace(/Kaynak dosya boş\.?/gi, 'Source file is empty.')
        .replace(/Ham veri boş\.?/gi, 'Raw data is empty.')
        .replace(
          /Önce parse adımı çalışmalıdır\.?/gi,
          'The parse step must run first.'
        )
        .replace(
          /Doğrulanacak çıktı bulunamadı\.?/gi,
          'No output was found to validate.'
        )
        .replace(
          /İşlenecek çıktı bulunamadı\.?/gi,
          'No output was found to process.'
        )
        .replace(
          /Eşleştirme tanımındaki hedef alan boş\.?/gi,
          'The target field in the mapping definition is empty.'
        )
        .replace(
          /'([^']+)' hedef alanı için '([^']+)' dönüşüm türü desteklenmiyor\./gi,
          "Transform type '$2' is not supported for target field '$1'."
        )
        .replace(
          /'([^']+)' hedef alanı (\d+) karakter bekliyor ancak (\d+) karakterlik değer geldi\. Değer kesilmedi\./gi,
          "Target field '$1' expects $2 characters but received $3. The value was not truncated."
        )
        .replace(
          /'([^']+)' hedef alanı YYYYMMDD biçimine dönüştürülemedi\./gi,
          "Target field '$1' could not be formatted as YYYYMMDD."
        )
        .replace(
          /'([^']+)' hedef alanı ondalıklı tutar biçimine dönüştürülemedi\./gi,
          "Target field '$1' could not be formatted as a decimal amount."
        )
        .replace(
          /'([^']+)' hedef alanı için kaynak alan boş\.?/gi,
          "The source field for target field '$1' is empty."
        );
    }

    return message
      .replace(
        /Fixed-width pattern could not be detected\.?/gi,
        'Sabit genişlikli dosya deseni algılanamadı.'
      )
      .replace(
        /Required target field '([^']+)' has no mapped value\./gi,
        'Zorunlu hedef alan “$1” için eşleşen değer bulunamadı.'
      )
      .replace(
        /Source field '([^']+)' was not found in input\./gi,
        'Kaynak dosyada “$1” alanı bulunamadı.'
      )
      .replace(
        /Target field '([^']+)' was truncated while building fixed-width output\./gi,
        '“$1” hedef alanı sabit genişlikli çıktı oluşturulurken kesildi.'
      )
      .replace(
        /Input file is empty\.?/gi,
        'Girdi dosyası boş.'
      )
      .replace(
        /Physical line (\d+) is empty\.?/gi,
        'Fiziksel satır $1 boş.'
      )
      .replace(
        /Input does not contain the required file layers\.?/gi,
        'Girdi, zorunlu dosya katmanlarını içermiyor.'
      )
      .replace(
        /Input matches more than one active Library pattern/gi,
        'Girdi birden fazla aktif kütüphane deseniyle eşleşiyor'
      )
      .replace(
        /No active Library pattern matches the input's physical line lengths/gi,
        'Girdinin fiziksel satır uzunluklarıyla eşleşen aktif bir kütüphane deseni bulunamadı'
      )
      .replace(
        /Target field '([^']+)' expects length (\d+) but received value of length (\d+)\. Value was not truncated\./gi,
        '“$1” hedef alanı $2 karakter bekliyor ancak $3 karakterlik değer geldi. Değer kesilmedi.'
      )
      .replace(
        /Target field '([^']+)' could not be formatted as YYYYMMDD\./gi,
        '“$1” hedef alanı YYYYMMDD biçimine dönüştürülemedi.'
      )
      .replace(
        /Target field '([^']+)' could not be formatted as decimal amount\./gi,
        '“$1” hedef alanı ondalıklı tutar biçimine dönüştürülemedi.'
      );
  }

  private readFileContent(output: unknown): string | null {
    if (!output || typeof output !== 'object') {
      return null;
    }
    const value = (output as Record<string, unknown>)['fileContent'];
    return typeof value === 'string' ? value : null;
  }
}

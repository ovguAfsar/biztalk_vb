import { CommonModule } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import { Component, OnDestroy, OnInit, inject } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Subscription, finalize } from 'rxjs';

import {
  PipelineDefinition,
  PipelineDefinitionApiService,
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
      && !!this.selectedFile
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
        this.liveStatuses.set(update.stage, update);
        this.liveStatuses = new Map(this.liveStatuses);
        if (update.sourceField && update.targetField) {
          const connections = [
            ...(this.mappingConnections.get(update.stage) ?? [])
          ];
          if (!connections.some(item =>
            item.sourceField === update.sourceField
            && item.targetField === update.targetField)) {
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
        }
      })
    );
    this.loadDefinitions();
    if (this.isAdmin) {
      this.loadMappingOptions();
    }
  }

  ngOnDestroy(): void {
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
      if (file.name.toLowerCase().endsWith('.xlsx')
        || file.name.toLowerCase().endsWith('.csv')) {
        const excel = await readExcelColumns(file);
        this.selectedFile = new File(
          [JSON.stringify(excel.records)],
          file.name,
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

  protected async run(): Promise<void> {
    if (!this.selected || !this.selectedFile || this.isRunning) {
      return;
    }
    const runId = crypto.randomUUID().replaceAll('-', '');
    this.liveStatuses.clear();
    this.mappingConnections.clear();
    this.mappingConnections = new Map(this.mappingConnections);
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
      this.isAdmin ? 'admin' : 'user'
    ).pipe(finalize(() => {
      this.isRunning = false;
      void this.api.disconnect();
    })).subscribe({
      next: result => {
        this.runResult = result;
      },
      error: error => {
        this.errorMessage = this.readError(error, 'Pipeline çalıştırılamadı.');
      }
    }));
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
    return this.liveStatuses.get(step.id)?.message
      ?? this.runResult?.steps.find(item => item.stepId === step.id)?.message
      ?? '';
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

  private readFileContent(output: unknown): string | null {
    if (!output || typeof output !== 'object') {
      return null;
    }
    const value = (output as Record<string, unknown>)['fileContent'];
    return typeof value === 'string' ? value : null;
  }
}

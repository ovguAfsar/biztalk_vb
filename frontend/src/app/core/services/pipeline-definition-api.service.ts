import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { HubConnection, HubConnectionBuilder } from '@microsoft/signalr';
import { Observable, Subject } from 'rxjs';

export type PipelineStepType =
  | 'source'
  | 'pattern-detection'
  | 'parse'
  | 'validation'
  | 'mapping'
  | 'transform'
  | 'output'
  | 'save'
  | 'notification';

export interface PipelineStep {
  id: string;
  type: PipelineStepType;
  name: string;
  settings: Record<string, string>;
}

export interface PipelineDefinition {
  id: string;
  name: string;
  description?: string | null;
  status: 'draft' | 'active';
  steps: PipelineStep[];
  createdAt: string;
  updatedAt: string;
}

export interface SavePipelineDefinition {
  name: string;
  description?: string;
  status: 'draft' | 'active';
  steps: PipelineStep[];
}

export interface PipelineStatusUpdate {
  runId: string;
  fileName: string;
  stage: string;
  status: 'pending' | 'running' | 'completed' | 'warning' | 'skipped' | 'error';
  message?: string;
  sourceField?: string;
  targetField?: string;
  transformType?: string;
  sequence?: number;
  totalConnections?: number;
}

export interface PipelineRunResult {
  runId: string;
  pipelineId: string;
  fileName: string;
  steps: Array<{
    stepId: string;
    type: PipelineStepType;
    name: string;
    status: string;
    message?: string;
  }>;
  output?: unknown;
}

@Injectable({ providedIn: 'root' })
export class PipelineDefinitionApiService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = '/api/pipeline-definitions';
  private readonly updates = new Subject<PipelineStatusUpdate>();
  private connection?: HubConnection;

  readonly updates$ = this.updates.asObservable();

  getAll(activeOnly = false): Observable<PipelineDefinition[]> {
    return this.http.get<PipelineDefinition[]>(
      `${this.baseUrl}?activeOnly=${activeOnly}`
    );
  }

  create(request: SavePipelineDefinition): Observable<PipelineDefinition> {
    return this.http.post<PipelineDefinition>(this.baseUrl, request);
  }

  update(
    id: string,
    request: SavePipelineDefinition
  ): Observable<PipelineDefinition> {
    return this.http.put<PipelineDefinition>(
      `${this.baseUrl}/${id}`,
      request
    );
  }

  delete(id: string): Observable<void> {
    return this.http.delete<void>(`${this.baseUrl}/${id}`);
  }

  run(
    id: string,
    file: File,
    runId: string,
    actorRole: 'admin' | 'user'
  ): Observable<PipelineRunResult> {
    const body = new FormData();
    body.append('file', file, file.name);
    body.append('runId', runId);
    body.append('actorRole', actorRole);
    return this.http.post<PipelineRunResult>(
      `${this.baseUrl}/${id}/run`,
      body
    );
  }

  async connect(runId: string): Promise<void> {
    await this.disconnect();
    this.connection = new HubConnectionBuilder()
      .withUrl('/hubs/pipeline-status')
      .withAutomaticReconnect()
      .build();
    this.connection.on(
      'PipelineStatusChanged',
      (update: PipelineStatusUpdate) => this.updates.next(update)
    );
    await this.connection.start();
    await this.connection.invoke('SubscribeToRun', runId);
  }

  async disconnect(): Promise<void> {
    if (!this.connection) {
      return;
    }
    await this.connection.stop();
    this.connection = undefined;
  }
}

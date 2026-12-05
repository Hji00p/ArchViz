import { HttpClient, HttpParams } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { firstValueFrom, Observable } from 'rxjs';
import {
  AppNotification,
  AssessmentInput,
  Attachment,
  AuditEntry,
  ChatMessage,
  Created,
  ModelVersion,
  Order,
  OrderActionRequest,
  OrderQueueItem,
  Paged,
  Render,
  Revision,
  Role,
  SavedPrediction,
  Scene,
  SceneAssessment,
  SceneRequirements,
  SceneTimeSummary,
  TimeEntry,
  TimeEntryInput,
  UserDetails,
  UserSummary,
} from './models';

/**
 * One method per API endpoint. Methods return promises, so components can simply
 * `await` them; errors are HttpErrorResponse and can be shown with errorMessage().
 */
@Injectable({ providedIn: 'root' })
export class ApiService {
  private readonly http = inject(HttpClient);

  // ---- Orders (client) ----
  submitOrder(title: string, description: string) {
    return this.send<Created>(this.http.post<Created>('/api/orders', { title, description }));
  }
  myOrders(page = 1) {
    return this.send(this.http.get<Paged<Order>>('/api/orders', { params: { page } }));
  }
  myOrder(id: number) {
    return this.send(this.http.get<Order>(`/api/orders/${id}`));
  }
  requestCancellation(orderId: number, reason: string) {
    return this.send(
      this.http.post<Created>(`/api/orders/${orderId}/cancellation-requests`, { reason }),
    );
  }

  // ---- Orders (manager) ----
  orderQueue(page = 1) {
    return this.send(
      this.http.get<Paged<OrderQueueItem>>('/api/orders/queue', { params: { page } }),
    );
  }
  claimOrder(id: number) {
    return this.send(this.http.post<void>(`/api/orders/${id}/claim`, null));
  }
  managedOrders(page = 1) {
    return this.send(this.http.get<Paged<Order>>('/api/orders/managed', { params: { page } }));
  }
  managedOrder(id: number) {
    return this.send(this.http.get<Order>(`/api/orders/managed/${id}`));
  }
  completeOrder(id: number) {
    return this.send(this.http.post<void>(`/api/orders/${id}/complete`, null));
  }
  requestTransfer(orderId: number, targetManagerId: string, reason: string) {
    return this.send(
      this.http.post<Created>(`/api/orders/${orderId}/transfer-requests`, {
        targetManagerId,
        reason,
      }),
    );
  }
  workflowRequests() {
    return this.send(this.http.get<OrderActionRequest[]>('/api/orders/workflow-requests'));
  }
  decideRequest(requestId: number, accept: boolean) {
    return this.send(
      this.http.post<void>(`/api/orders/workflow-requests/${requestId}/decision`, { accept }),
    );
  }
  usersByRole(role: 'Manager' | 'Visualizer') {
    return this.send(this.http.get<UserSummary[]>('/api/users', { params: { role } }));
  }

  // ---- Scenes (manager; the client may read the list) ----
  orderScenes(orderId: number) {
    return this.send(this.http.get<Scene[]>(`/api/orders/${orderId}/scenes`));
  }
  createScene(orderId: number, name: string) {
    return this.send(this.http.post<Created>(`/api/orders/${orderId}/scenes`, { name }));
  }
  addRequirements(orderId: number, sceneId: number, requirements: string) {
    return this.send(
      this.http.post<{ id: number; versionNumber: number }>(
        `/api/orders/${orderId}/scenes/${sceneId}/requirements`,
        {
          requirements,
        },
      ),
    );
  }
  assignVisualizer(orderId: number, sceneId: number, visualizerId: string) {
    return this.send(
      this.http.post<Created>(`/api/orders/${orderId}/scenes/${sceneId}/assignments`, {
        visualizerId,
      }),
    );
  }
  reassignVisualizer(orderId: number, sceneId: number, visualizerId: string, reason: string) {
    return this.send(
      this.http.post<Created>(`/api/orders/${orderId}/scenes/${sceneId}/reassign`, {
        visualizerId,
        reason,
      }),
    );
  }
  sceneAssessment(orderId: number, sceneId: number) {
    return this.send(
      this.http.get<SceneAssessment>(`/api/orders/${orderId}/scenes/${sceneId}/assessment`),
    );
  }
  savePrediction(orderId: number, sceneId: number) {
    return this.send(
      this.http.post<SavedPrediction>(`/api/orders/${orderId}/scenes/${sceneId}/predictions`, null),
    );
  }
  approvePlan(
    orderId: number,
    sceneId: number,
    predictionId: number,
    approvedHours: number,
    adjustmentReason?: string,
  ) {
    return this.send(
      this.http.post<Created>(`/api/orders/${orderId}/scenes/${sceneId}/plan-approvals`, {
        predictionId,
        approvedHours,
        adjustmentReason: adjustmentReason || null,
      }),
    );
  }
  timeSummary(orderId: number, sceneId: number) {
    return this.send(
      this.http.get<SceneTimeSummary>(`/api/orders/${orderId}/scenes/${sceneId}/time-summary`),
    );
  }
  cancelScene(orderId: number, sceneId: number, reason: string) {
    return this.send(
      this.http.post<void>(`/api/orders/${orderId}/scenes/${sceneId}/cancel`, { reason }),
    );
  }
  closeScene(orderId: number, sceneId: number) {
    return this.send(this.http.post<void>(`/api/orders/${orderId}/scenes/${sceneId}/close`, null));
  }

  // ---- Scenes (visualizer) ----
  myScenes() {
    return this.send(this.http.get<Scene[]>('/api/scenes/mine'));
  }
  mySceneRequirements(sceneId: number) {
    return this.send(this.http.get<SceneRequirements>(`/api/scenes/mine/${sceneId}/requirements`));
  }
  submitAssessment(sceneId: number, input: AssessmentInput) {
    return this.send(this.http.post<Created>(`/api/scenes/mine/${sceneId}/assessments`, input));
  }
  startWork(sceneId: number) {
    return this.send(this.http.post<void>(`/api/scenes/mine/${sceneId}/start`, null));
  }
  myTimeEntries(sceneId: number) {
    return this.send(this.http.get<TimeEntry[]>(`/api/scenes/mine/${sceneId}/time-entries`));
  }
  addTimeEntry(sceneId: number, input: TimeEntryInput) {
    return this.send(this.http.post<TimeEntry>(`/api/scenes/mine/${sceneId}/time-entries`, input));
  }
  editTimeEntry(sceneId: number, entryId: number, input: TimeEntryInput) {
    return this.send(
      this.http.put<TimeEntry>(`/api/scenes/mine/${sceneId}/time-entries/${entryId}`, input),
    );
  }

  // ---- Files, renders, revisions ----
  attachments(orderId: number) {
    return this.send(this.http.get<Attachment[]>(`/api/orders/${orderId}/attachments`));
  }
  uploadAttachment(orderId: number, file: File) {
    return this.send(this.http.post<Created>(`/api/orders/${orderId}/attachments`, formWith(file)));
  }
  attachmentFile(orderId: number, attachmentId: number) {
    return this.blob(`/api/orders/${orderId}/attachments/${attachmentId}/file`);
  }
  renders(orderId: number, sceneId: number) {
    return this.send(this.http.get<Render[]>(`/api/orders/${orderId}/scenes/${sceneId}/renders`));
  }
  uploadRender(orderId: number, sceneId: number, file: File) {
    return this.send(
      this.http.post<Created>(`/api/orders/${orderId}/scenes/${sceneId}/renders`, formWith(file)),
    );
  }
  renderFile(orderId: number, sceneId: number, renderId: number) {
    return this.blob(`/api/orders/${orderId}/scenes/${sceneId}/renders/${renderId}/file`);
  }
  publishRender(orderId: number, sceneId: number, renderId: number) {
    return this.send(
      this.http.post<void>(
        `/api/orders/${orderId}/scenes/${sceneId}/renders/${renderId}/publish`,
        null,
      ),
    );
  }
  requestInternalChanges(orderId: number, sceneId: number, renderId: number, comment: string) {
    return this.send(
      this.http.post<Created>(
        `/api/orders/${orderId}/scenes/${sceneId}/renders/${renderId}/internal-revisions`,
        {
          comment,
        },
      ),
    );
  }
  acceptRender(orderId: number, sceneId: number, renderId: number) {
    return this.send(
      this.http.post<void>(
        `/api/orders/${orderId}/scenes/${sceneId}/renders/${renderId}/accept`,
        null,
      ),
    );
  }
  requestClientChanges(orderId: number, sceneId: number, renderId: number, comment: string) {
    return this.send(
      this.http.post<Created>(
        `/api/orders/${orderId}/scenes/${sceneId}/renders/${renderId}/revisions`,
        { comment },
      ),
    );
  }
  revisions(orderId: number, sceneId: number) {
    return this.send(
      this.http.get<Revision[]>(`/api/orders/${orderId}/scenes/${sceneId}/revisions`),
    );
  }
  classifyRevision(
    orderId: number,
    sceneId: number,
    revisionId: number,
    classification: 'Correction' | 'ScopeChange',
    reason: string,
    requirements?: string,
  ) {
    return this.send(
      this.http.post<void>(
        `/api/orders/${orderId}/scenes/${sceneId}/revisions/${revisionId}/classify`,
        {
          classification,
          reason,
          requirements: requirements || null,
        },
      ),
    );
  }

  // ---- Chat and notifications ----
  messages(orderId: number, sceneId?: number, beforeId?: number) {
    const url = sceneId
      ? `/api/orders/${orderId}/scenes/${sceneId}/messages`
      : `/api/orders/${orderId}/messages`;
    return this.send(this.http.get<ChatMessage[]>(url, { params: optional({ beforeId }) }));
  }
  sendMessage(orderId: number, content: string, sceneId?: number) {
    const url = sceneId
      ? `/api/orders/${orderId}/scenes/${sceneId}/messages`
      : `/api/orders/${orderId}/messages`;
    return this.send(this.http.post<Created>(url, { content }));
  }
  notifications(beforeId?: number) {
    return this.send(
      this.http.get<AppNotification[]>('/api/notifications', { params: optional({ beforeId }) }),
    );
  }
  markNotificationRead(id: number) {
    return this.send(this.http.put<void>(`/api/notifications/${id}/read`, null));
  }

  // ---- Admin ----
  adminUsers(search: string, page = 1) {
    return this.send(
      this.http.get<Paged<UserDetails>>('/api/admin/users', { params: optional({ search, page }) }),
    );
  }
  setUserRoles(userId: string, roles: Role[]) {
    return this.send(this.http.put<void>(`/api/admin/users/${userId}/roles`, { roles }));
  }
  setUserLockout(userId: string, until: string | null) {
    return this.send(this.http.put<void>(`/api/admin/users/${userId}/lockout`, { until }));
  }
  modelVersions() {
    return this.send(this.http.get<ModelVersion[]>('/api/admin/ml-models'));
  }
  registerModel(input: {
    version: string;
    trainedAt: string;
    mae: number;
    rmse: number;
    modelPath: string;
  }) {
    return this.send(this.http.post<Created>('/api/admin/ml-models', input));
  }
  activateModel(id: number) {
    return this.send(this.http.post<void>(`/api/admin/ml-models/${id}/activate`, null));
  }
  auditLog(entityType: string, entityId: string, page = 1) {
    return this.send(
      this.http.get<Paged<AuditEntry>>('/api/admin/audit', {
        params: optional({ entityType, entityId, page }),
      }),
    );
  }

  private send<T>(request: Observable<T>): Promise<T> {
    return firstValueFrom(request);
  }

  private blob(url: string): Promise<Blob> {
    return firstValueFrom(this.http.get(url, { responseType: 'blob' }));
  }
}

function formWith(file: File): FormData {
  const form = new FormData();
  form.append('file', file, file.name);
  return form;
}

/** Query parameters without empty values. */
function optional(values: Record<string, string | number | undefined | null>): HttpParams {
  let params = new HttpParams();
  for (const [key, value] of Object.entries(values)) {
    if (value !== undefined && value !== null && value !== '') {
      params = params.set(key, value);
    }
  }
  return params;
}

/** Saves a downloaded file with its name. */
export function saveBlob(blob: Blob, fileName: string): void {
  const url = URL.createObjectURL(blob);
  const link = document.createElement('a');
  link.href = url;
  link.download = fileName;
  link.click();
  setTimeout(() => URL.revokeObjectURL(url), 1000);
}

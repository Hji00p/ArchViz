// Shapes of the ArchViz API responses and requests. Property names follow the API JSON (camelCase).

export type Role = 'Admin' | 'Manager' | 'Visualizer' | 'Client';

export interface AuthTokens {
  accessToken: string;
  accessTokenExpiresAt: string;
  refreshToken: string;
  refreshTokenExpiresAt: string;
}

export interface CurrentUser {
  userId: string;
  email: string;
  roles: Role[];
}

export interface Paged<T> {
  items: T[];
  page: number;
  pageSize: number;
  totalCount: number;
  totalPages: number;
}

export type OrderStatus = 'Submitted' | 'InPlanning' | 'InProgress' | 'Completed' | 'Cancelled';

export interface Order {
  id: number;
  title: string;
  description: string;
  status: OrderStatus;
  managerId: string | null;
  completedAt: string | null;
}

export interface OrderQueueItem {
  id: number;
  title: string;
  descriptionPreview: string;
}

export type SceneStatus =
  | 'AwaitingAssessment'
  | 'AwaitingPlanApproval'
  | 'Ready'
  | 'InProgress'
  | 'InternalReview'
  | 'ClientReview'
  | 'ClientAccepted'
  | 'Closed'
  | 'Cancelled';

export interface Scene {
  id: number;
  orderId: number;
  name: string;
  status: SceneStatus;
}

export interface SceneRequirements {
  id: number;
  sceneId: number;
  versionNumber: number;
  requirements: string;
}

export interface SavedPrediction {
  id: number;
  predictedHours: number;
  modelVersion: string;
  createdAt: string;
}

export interface SceneAssessment {
  id: number;
  sceneId: number;
  requirementsRevisionId: number;
  versionNumber: number;
  viewsCount: number;
  modelingComplexity: number;
  customModelingRatio: number;
  materialsComplexity: number;
  lightingComplexity: number;
  postProcessingComplexity: number;
  prediction: SavedPrediction | null;
}

export interface AssessmentInput {
  requirementsRevisionId: number;
  viewsCount: number;
  modelingComplexity: number;
  customModelingRatio: number;
  materialsComplexity: number;
  lightingComplexity: number;
  postProcessingComplexity: number;
}

export interface TimeEntry {
  id: number;
  userId: string;
  workDate: string;
  hours: number;
  description: string;
}

export interface TimeEntryInput {
  workDate: string;
  hours: number;
  description: string;
}

export interface SceneTimeSummary {
  approvedHours: number | null;
  actualHours: number;
  isOverPlan: boolean;
  entries: TimeEntry[];
}

export interface Attachment {
  id: number;
  fileName: string;
  contentType: string;
  sizeBytes: number;
  uploadedAt: string;
}

export type RenderStatus =
  | 'InternalReview'
  | 'InternalChangesRequested'
  | 'Published'
  | 'ClientChangesRequested'
  | 'Accepted';

export interface Render {
  id: number;
  versionNumber: number;
  fileName: string;
  contentType: string;
  sizeBytes: number;
  status: RenderStatus;
  uploadedAt: string;
  publishedAt: string | null;
}

export interface Revision {
  id: number;
  renderVersionId: number;
  comment: string;
  isInternal: boolean;
  classification: 'Correction' | 'ScopeChange' | null;
  classificationReason: string | null;
  resolvedByRenderVersionId: number | null;
  createdAt: string;
}

export interface ChatMessage {
  id: number;
  senderId: string;
  content: string;
  sentAt: string;
}

export interface AppNotification {
  id: number;
  title: string;
  orderId: number;
  sceneId: number | null;
  createdAt: string;
  readAt: string | null;
}

export interface OrderActionRequest {
  id: number;
  orderId: number;
  kind: 'Transfer' | 'Cancellation';
  status: 'Pending' | 'Accepted' | 'Rejected';
  requestedById: string;
  targetManagerId: string | null;
  reason: string;
  requestedAt: string;
  decidedAt: string | null;
}

export interface UserSummary {
  id: string;
  email: string;
}

export interface UserDetails {
  id: string;
  email: string;
  emailConfirmed: boolean;
  isLockedOut: boolean;
  roles: Role[];
}

export interface ModelVersion {
  id: number;
  version: string;
  trainedAt: string;
  mae: number;
  rmse: number;
  modelPath: string;
  isActive: boolean;
}

export interface AuditEntry {
  id: number;
  entityType: string;
  entityId: string;
  action: string;
  changes: string;
  userId: string | null;
  occurredAt: string;
}

export interface Created {
  id: number;
}

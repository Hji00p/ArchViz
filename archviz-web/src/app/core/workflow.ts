import { OrderStatus, SceneStatus } from './models';

/*
 * The order and scene workflow in the words the UI uses: stages for the steppers, progress for the
 * bars in lists, and what a scene waits for. The statuses themselves come from the API.
 */

/** The stages an order goes through, as the client sees them. */
export const ORDER_STEPS = ['Submitted', 'Planning', 'Production', 'Completed'];

/** The stages of one scene: brief, estimate, work, review, done. */
export const SCENE_STEPS = ['Brief', 'Estimate', 'Production', 'Review', 'Done'];

const ORDER_STEP: Record<OrderStatus, number> = {
  Submitted: 0,
  InPlanning: 1,
  InProgress: 2,
  Completed: 3,
  Cancelled: 0,
};

const SCENE_STEP: Record<SceneStatus, number> = {
  AwaitingAssessment: 1,
  AwaitingPlanApproval: 1,
  Ready: 2,
  InProgress: 2,
  InternalReview: 3,
  ClientReview: 3,
  ClientAccepted: 4,
  Closed: 4,
  Cancelled: 0,
};

/** What a scene waits for, from the manager's point of view. */
const SCENE_STAGE_FOR_MANAGER: Record<SceneStatus, string> = {
  AwaitingAssessment: 'Waiting for the visualizer to assess',
  AwaitingPlanApproval: 'Approve the plan',
  Ready: 'Plan approved, the visualizer can start',
  InProgress: 'The visualizer is working',
  InternalReview: 'Review the new render',
  ClientReview: 'The client is reviewing',
  ClientAccepted: 'Accepted by the client, close the scene',
  Closed: 'Done',
  Cancelled: 'Cancelled',
};

/** Scene statuses where the manager has to act next. */
const MANAGER_TURN: SceneStatus[] = ['AwaitingPlanApproval', 'InternalReview', 'ClientAccepted'];

export const ACTIVE_ORDER_STATUSES: OrderStatus[] = ['Submitted', 'InPlanning', 'InProgress'];

export function orderStep(status: OrderStatus): number {
  return ORDER_STEP[status];
}

export function sceneStep(status: SceneStatus): number {
  return SCENE_STEP[status];
}

/** How far an order is, 0 to 100, for the small progress bar in lists. */
export function orderProgress(status: OrderStatus): number {
  if (status === 'Cancelled') return 0;
  if (status === 'Submitted') return 8;
  return (ORDER_STEP[status] / (ORDER_STEPS.length - 1)) * 100;
}

/** How far a scene is, 0 to 100; a scene that has started never shows an empty bar. */
export function sceneProgress(status: SceneStatus): number {
  if (status === 'Closed') return 100;
  return Math.max(6, (SCENE_STEP[status] / (SCENE_STEPS.length - 1)) * 100);
}

export function isOrderOpen(status: OrderStatus): boolean {
  return ACTIVE_ORDER_STATUSES.includes(status);
}

export function isManagersTurn(status: SceneStatus): boolean {
  return MANAGER_TURN.includes(status);
}

export function sceneStageForManager(status: SceneStatus): string {
  return SCENE_STAGE_FOR_MANAGER[status];
}

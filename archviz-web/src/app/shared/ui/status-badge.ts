import { Component, computed, input } from '@angular/core';

type Tone = 'neutral' | 'info' | 'success' | 'warning' | 'danger';

/** Human labels and colours for order, scene, render, and request statuses. */
const STATUSES: Record<string, [label: string, tone: Tone]> = {
  // Orders
  Submitted: ['Submitted', 'neutral'],
  InPlanning: ['Planning', 'info'],
  Completed: ['Completed', 'success'],
  Cancelled: ['Cancelled', 'danger'],
  // Scenes
  AwaitingAssessment: ['Awaiting assessment', 'warning'],
  AwaitingPlanApproval: ['Awaiting plan approval', 'warning'],
  Ready: ['Ready to start', 'info'],
  InProgress: ['In progress', 'info'],
  InternalReview: ['Internal review', 'warning'],
  ClientReview: ['Client review', 'warning'],
  ClientAccepted: ['Accepted by client', 'success'],
  Closed: ['Closed', 'success'],
  // Renders
  InternalChangesRequested: ['Internal changes requested', 'danger'],
  Published: ['Published', 'info'],
  ClientChangesRequested: ['Client asked for changes', 'danger'],
  Accepted: ['Accepted', 'success'],
  // Workflow requests
  Pending: ['Pending', 'warning'],
  Rejected: ['Rejected', 'danger'],
};

@Component({
  selector: 'app-status',
  template: `<span [class]="'badge ' + tone()" [class.attention]="attention()">{{
    label()
  }}</span>`,
})
export class StatusBadge {
  readonly status = input.required<string>();
  /** The status waits for the person looking at it: the dot pulses. */
  readonly attention = input(false);

  protected readonly label = computed(() => STATUSES[this.status()]?.[0] ?? this.status());
  protected readonly tone = computed(() => STATUSES[this.status()]?.[1] ?? 'neutral');
}

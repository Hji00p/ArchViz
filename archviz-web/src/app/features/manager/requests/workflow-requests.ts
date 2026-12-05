import { DatePipe } from '@angular/common';
import { Component, computed, inject, OnInit, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { ApiService } from '../../../core/api.service';
import { AuthService } from '../../../core/auth.service';
import { errorMessage } from '../../../core/errors';
import { ago } from '../../../core/format';
import { Order, OrderActionRequest } from '../../../core/models';
import { EmptyState } from '../../../shared/ui/empty-state';
import { SkeletonRows } from '../../../shared/ui/skeleton-rows';
import { StatusBadge } from '../../../shared/ui/status-badge';

/** Transfer and cancellation requests that involve the current manager. */
@Component({
  selector: 'app-workflow-requests',
  imports: [DatePipe, RouterLink, StatusBadge, EmptyState, SkeletonRows],
  templateUrl: './workflow-requests.html',
  styleUrl: './workflow-requests.css',
})
export class WorkflowRequestsPage implements OnInit {
  private readonly api = inject(ApiService);
  private readonly auth = inject(AuthService);

  protected readonly requests = signal<OrderActionRequest[]>([]);
  protected readonly loaded = signal(false);
  protected readonly error = signal('');
  protected readonly busy = signal(false);
  protected readonly waiting = computed(
    () => this.requests().filter((request) => this.canDecide(request)).length,
  );
  protected readonly when = ago;

  ngOnInit(): void {
    void this.load();
  }

  async load(): Promise<void> {
    try {
      // Requests waiting for this manager come first.
      const requests = await this.api.workflowRequests();
      this.requests.set(
        [...requests].sort((a, b) => Number(this.canDecide(b)) - Number(this.canDecide(a))),
      );
    } catch (error) {
      this.error.set(errorMessage(error));
    } finally {
      this.loaded.set(true);
    }
  }

  /** A transfer is decided by the receiving manager; a cancellation by the order manager. */
  protected canDecide(request: OrderActionRequest): boolean {
    if (request.status !== 'Pending') return false;
    const me = this.auth.user()?.userId;
    return request.kind === 'Transfer'
      ? request.targetManagerId === me
      : request.requestedById !== me;
  }

  async decide(request: OrderActionRequest, accept: boolean): Promise<void> {
    this.busy.set(true);
    this.error.set('');
    try {
      await this.api.decideRequest(request.id, accept);
      await this.load();
    } catch (error) {
      this.error.set(errorMessage(error));
    } finally {
      this.busy.set(false);
    }
  }
}

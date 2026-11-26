import { DatePipe } from '@angular/common';
import { Component, inject, OnInit, signal } from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import { ApiService } from '../../core/api.service';
import { AuthService } from '../../core/auth.service';
import { errorMessage } from '../../core/errors';
import { Order, OrderActionRequest, OrderQueueItem, Paged } from '../../core/models';
import { StatusBadge } from '../../shared/status-badge';

/** Free submitted orders that any manager can take. */
@Component({
  selector: 'app-order-queue',
  imports: [],
  template: `
    <div class="page stack">
      <div class="page-header">
        <h1>Order queue</h1>
        <button class="secondary" (click)="load()">Refresh</button>
      </div>
      @if (error()) { <div class="alert error">{{ error() }}</div> }
      <div class="card">
        <table>
          <thead><tr><th>Order</th><th>Description</th><th></th></tr></thead>
          <tbody>
            @for (order of queue()?.items; track order.id) {
              <tr>
                <td><strong>{{ order.title }}</strong></td>
                <td class="muted">{{ order.descriptionPreview }}</td>
                <td class="num"><button (click)="claim(order)" [disabled]="busy()">Take</button></td>
              </tr>
            } @empty {
              <tr><td colspan="3" class="empty">The queue is empty.</td></tr>
            }
          </tbody>
        </table>
      </div>
    </div>
  `,
})
export class OrderQueuePage implements OnInit {
  private readonly api = inject(ApiService);
  private readonly router = inject(Router);

  protected readonly queue = signal<Paged<OrderQueueItem> | null>(null);
  protected readonly error = signal('');
  protected readonly busy = signal(false);

  ngOnInit(): void {
    void this.load();
  }

  async load(): Promise<void> {
    try {
      this.queue.set(await this.api.orderQueue());
    } catch (error) {
      this.error.set(errorMessage(error));
    }
  }

  async claim(order: OrderQueueItem): Promise<void> {
    this.busy.set(true);
    try {
      await this.api.claimOrder(order.id);
      await this.router.navigate(['/manager/orders', order.id]);
    } catch (error) {
      // Another manager may have taken it a moment earlier.
      this.error.set(errorMessage(error));
      await this.load();
    } finally {
      this.busy.set(false);
    }
  }
}

/** Orders the current manager is responsible for. */
@Component({
  selector: 'app-managed-orders',
  imports: [RouterLink, StatusBadge],
  template: `
    <div class="page stack">
      <div class="page-header">
        <h1>Managed orders</h1>
        <a routerLink="/manager/queue">Take a new order →</a>
      </div>
      @if (error()) { <div class="alert error">{{ error() }}</div> }
      <div class="card">
        <table>
          <thead><tr><th>Order</th><th>Status</th></tr></thead>
          <tbody>
            @for (order of orders()?.items; track order.id) {
              <tr>
                <td><a [routerLink]="['/manager/orders', order.id]">{{ order.title }}</a></td>
                <td><app-status [status]="order.status" /></td>
              </tr>
            } @empty {
              <tr><td colspan="2" class="empty">You have no orders yet.</td></tr>
            }
          </tbody>
        </table>
        @if ((orders()?.totalPages ?? 1) > 1) {
          <div class="row" style="margin-top: .75rem">
            <button class="secondary" [disabled]="page() <= 1" (click)="load(page() - 1)">Previous</button>
            <span class="muted small">Page {{ page() }} of {{ orders()?.totalPages }}</span>
            <button class="secondary" [disabled]="page() >= (orders()?.totalPages ?? 1)" (click)="load(page() + 1)">Next</button>
          </div>
        }
      </div>
    </div>
  `,
})
export class ManagedOrdersPage implements OnInit {
  private readonly api = inject(ApiService);

  protected readonly orders = signal<Paged<Order> | null>(null);
  protected readonly page = signal(1);
  protected readonly error = signal('');

  ngOnInit(): void {
    void this.load(1);
  }

  async load(page: number): Promise<void> {
    try {
      this.orders.set(await this.api.managedOrders(page));
      this.page.set(page);
    } catch (error) {
      this.error.set(errorMessage(error));
    }
  }
}

/** Transfer and cancellation requests that involve the current manager. */
@Component({
  selector: 'app-workflow-requests',
  imports: [DatePipe, RouterLink, StatusBadge],
  template: `
    <div class="page stack">
      <h1>Transfer and cancellation requests</h1>
      @if (error()) { <div class="alert error">{{ error() }}</div> }
      <div class="card">
        <table>
          <thead><tr><th>Order</th><th>Kind</th><th>Reason</th><th>Status</th><th></th></tr></thead>
          <tbody>
            @for (request of requests(); track request.id) {
              <tr>
                <td><a [routerLink]="['/manager/orders', request.orderId]">#{{ request.orderId }}</a></td>
                <td>{{ request.kind }}<div class="muted small">{{ request.requestedAt | date: 'short' }}</div></td>
                <td class="pre">{{ request.reason }}</td>
                <td><app-status [status]="request.status" /></td>
                <td class="num">
                  @if (canDecide(request)) {
                    <div class="row">
                      <button (click)="decide(request, true)" [disabled]="busy()">Accept</button>
                      <button class="secondary" (click)="decide(request, false)" [disabled]="busy()">Reject</button>
                    </div>
                  }
                </td>
              </tr>
            } @empty {
              <tr><td colspan="5" class="empty">No requests.</td></tr>
            }
          </tbody>
        </table>
      </div>
    </div>
  `,
})
export class WorkflowRequestsPage implements OnInit {
  private readonly api = inject(ApiService);
  private readonly auth = inject(AuthService);

  protected readonly requests = signal<OrderActionRequest[]>([]);
  protected readonly error = signal('');
  protected readonly busy = signal(false);

  ngOnInit(): void {
    void this.load();
  }

  async load(): Promise<void> {
    try {
      this.requests.set(await this.api.workflowRequests());
    } catch (error) {
      this.error.set(errorMessage(error));
    }
  }

  /** A transfer is decided by the receiving manager; a cancellation by the order manager. */
  protected canDecide(request: OrderActionRequest): boolean {
    if (request.status !== 'Pending') return false;
    const me = this.auth.user()?.userId;
    return request.kind === 'Transfer' ? request.targetManagerId === me : request.requestedById !== me;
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

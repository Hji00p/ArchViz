import { Component, inject, OnInit, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { ApiService } from '../../core/api.service';
import { errorMessage } from '../../core/errors';
import { Order, Paged } from '../../core/models';
import { StatusBadge } from '../../shared/status-badge';

/** The client's orders and the form for a new one. */
@Component({
  selector: 'app-client-orders',
  imports: [FormsModule, RouterLink, StatusBadge],
  template: `
    <div class="page stack">
      <div class="page-header">
        <h1>My orders</h1>
        <button (click)="showForm.set(!showForm())">{{ showForm() ? 'Close' : 'New order' }}</button>
      </div>

      @if (showForm()) {
        <form class="card form" (ngSubmit)="submit()">
          <h2>New order</h2>
          <label>Title <input name="title" [(ngModel)]="title" maxlength="200" required /></label>
          <label>
            Description
            <textarea name="description" [(ngModel)]="description" rows="5" required
              placeholder="What should be visualised: rooms, style, views, deadlines…"></textarea>
          </label>
          <p class="muted small">You can add drawings and references on the order page after it is created.</p>
          @if (formError()) { <div class="alert error">{{ formError() }}</div> }
          <div><button type="submit" [disabled]="busy() || !title.trim() || !description.trim()">Submit order</button></div>
        </form>
      }

      @if (error()) { <div class="alert error">{{ error() }}</div> }

      <div class="card">
        <table>
          <thead><tr><th>Order</th><th>Status</th></tr></thead>
          <tbody>
            @for (order of orders()?.items; track order.id) {
              <tr>
                <td><a [routerLink]="['/client/orders', order.id]">{{ order.title }}</a></td>
                <td><app-status [status]="order.status" /></td>
              </tr>
            } @empty {
              <tr><td colspan="2" class="empty">No orders yet. Create the first one.</td></tr>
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
export class ClientOrdersPage implements OnInit {
  private readonly api = inject(ApiService);
  private readonly router = inject(Router);

  protected readonly orders = signal<Paged<Order> | null>(null);
  protected readonly page = signal(1);
  protected readonly error = signal('');
  protected readonly formError = signal('');
  protected readonly showForm = signal(false);
  protected readonly busy = signal(false);
  protected title = '';
  protected description = '';

  ngOnInit(): void {
    void this.load(1);
  }

  async load(page: number): Promise<void> {
    try {
      this.orders.set(await this.api.myOrders(page));
      this.page.set(page);
    } catch (error) {
      this.error.set(errorMessage(error));
    }
  }

  async submit(): Promise<void> {
    this.busy.set(true);
    this.formError.set('');
    try {
      const created = await this.api.submitOrder(this.title.trim(), this.description.trim());
      await this.router.navigate(['/client/orders', created.id]);
    } catch (error) {
      this.formError.set(errorMessage(error));
    } finally {
      this.busy.set(false);
    }
  }
}

import { Component, inject, OnInit, signal } from '@angular/core';
import { Router } from '@angular/router';
import { ApiService } from '../../../core/api.service';
import { errorMessage } from '../../../core/errors';
import { OrderQueueItem, Paged } from '../../../core/models';
import { EmptyState } from '../../../shared/ui/empty-state';
import { Icon } from '../../../shared/ui/icon';
import { SkeletonRows } from '../../../shared/ui/skeleton-rows';

/** Free submitted orders that any manager can take. */
@Component({
  selector: 'app-order-queue',
  imports: [EmptyState, Icon, SkeletonRows],
  templateUrl: './order-queue.html',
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

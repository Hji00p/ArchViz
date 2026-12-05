import { Component, computed, inject, OnInit, signal } from '@angular/core';
import { ApiService } from '../../../core/api.service';
import { errorMessage } from '../../../core/errors';
import { Order, OrderStatus, Paged } from '../../../core/models';
import { isOrderOpen } from '../../../core/workflow';
import { EmptyState } from '../../../shared/ui/empty-state';
import { Icon } from '../../../shared/ui/icon';
import { OrderRow } from '../../../shared/ui/order-row';
import { Pager } from '../../../shared/ui/pager';
import { SkeletonRows } from '../../../shared/ui/skeleton-rows';
import { NewOrderSheet } from '../new-order-sheet/new-order-sheet';

type Filter = 'all' | 'active' | 'done' | 'cancelled';

const FILTERS: { id: Filter; label: string; match: (status: OrderStatus) => boolean }[] = [
  { id: 'all', label: 'All', match: () => true },
  { id: 'active', label: 'Active', match: isOrderOpen },
  { id: 'done', label: 'Completed', match: (status) => status === 'Completed' },
  { id: 'cancelled', label: 'Cancelled', match: (status) => status === 'Cancelled' },
];

/** The client's orders, filtered by stage, and the side panel for a new order. */
@Component({
  selector: 'app-client-orders',
  imports: [EmptyState, Icon, NewOrderSheet, OrderRow, Pager, SkeletonRows],
  templateUrl: './client-orders.html',
})
export class ClientOrdersPage implements OnInit {
  private readonly api = inject(ApiService);

  protected readonly filters = FILTERS;
  protected readonly orders = signal<Paged<Order> | null>(null);
  protected readonly filter = signal<Filter>('all');
  protected readonly error = signal('');
  protected readonly showForm = signal(false);

  /** How many orders of the current page each filter keeps. */
  protected readonly counts = computed(() => {
    const items = this.orders()?.items ?? [];
    const entries = FILTERS.map((f) => [
      f.id,
      items.filter((order) => f.match(order.status)).length,
    ]);
    return Object.fromEntries(entries) as Record<Filter, number>;
  });

  protected readonly visible = computed(() => {
    const filter = FILTERS.find((f) => f.id === this.filter())!;
    return (this.orders()?.items ?? []).filter((order) => filter.match(order.status));
  });

  ngOnInit(): void {
    void this.load(1);
  }

  protected async load(page: number): Promise<void> {
    try {
      this.orders.set(await this.api.myOrders(page));
    } catch (error) {
      this.error.set(errorMessage(error));
      this.orders.set({ items: [], page, pageSize: 0, totalCount: 0, totalPages: 0 });
    }
  }
}

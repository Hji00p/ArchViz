import { Component, computed, inject, OnInit, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { ApiService } from '../../../core/api.service';
import { errorMessage } from '../../../core/errors';
import { Order, OrderStatus, Paged } from '../../../core/models';
import { isOrderOpen } from '../../../core/workflow';
import { EmptyState } from '../../../shared/ui/empty-state';
import { OrderRow } from '../../../shared/ui/order-row';
import { Pager } from '../../../shared/ui/pager';
import { SkeletonRows } from '../../../shared/ui/skeleton-rows';

type Filter = 'active' | 'done' | 'all';

const FILTERS: { id: Filter; label: string; match: (status: OrderStatus) => boolean }[] = [
  { id: 'active', label: 'Active', match: isOrderOpen },
  { id: 'done', label: 'Finished', match: (status) => !isOrderOpen(status) },
  { id: 'all', label: 'All', match: () => true },
];

/** Orders the current manager is responsible for, the active ones first. */
@Component({
  selector: 'app-managed-orders',
  imports: [RouterLink, EmptyState, OrderRow, Pager, SkeletonRows],
  templateUrl: './managed-orders.html',
})
export class ManagedOrdersPage implements OnInit {
  private readonly api = inject(ApiService);

  protected readonly filters = FILTERS;
  protected readonly orders = signal<Paged<Order> | null>(null);
  protected readonly filter = signal<Filter>('active');
  protected readonly error = signal('');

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
      this.orders.set(await this.api.managedOrders(page));
    } catch (error) {
      this.error.set(errorMessage(error));
    }
  }
}

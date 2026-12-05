import { DatePipe } from '@angular/common';
import { Component, computed, inject, OnInit, signal } from '@angular/core';
import { Router } from '@angular/router';
import { AuthService } from '../../core/auth.service';
import { ago } from '../../core/format';
import { AppNotification } from '../../core/models';
import { NotificationsService } from '../../core/notifications.service';
import { EmptyState } from '../../shared/ui/empty-state';
import { Icon } from '../../shared/ui/icon';

/** All notifications, grouped by day like an inbox; opening one marks it as read and goes to its order or scene. */
@Component({
  selector: 'app-notifications',
  imports: [DatePipe, EmptyState, Icon],
  templateUrl: './notifications.html',
  styleUrl: './notifications.css',
})
export class NotificationsPage implements OnInit {
  protected readonly notifications = inject(NotificationsService);
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);

  protected readonly unreadOnly = signal(false);
  protected readonly busy = signal(false);
  protected readonly when = ago;

  /** Today, Yesterday, This week, Earlier. */
  protected readonly groups = computed(() => {
    const items = this.notifications.items().filter((item) => !this.unreadOnly() || !item.readAt);
    const startOfToday = new Date().setHours(0, 0, 0, 0);
    const day = 86_400_000;
    const buckets: { label: string; from: number; items: AppNotification[] }[] = [
      { label: 'Today', from: startOfToday, items: [] },
      { label: 'Yesterday', from: startOfToday - day, items: [] },
      { label: 'This week', from: startOfToday - 6 * day, items: [] },
      { label: 'Earlier', from: -Infinity, items: [] },
    ];
    for (const item of items) {
      const time = new Date(item.createdAt).getTime();
      buckets.find((bucket) => time >= bucket.from)!.items.push(item);
    }
    return buckets.filter((bucket) => bucket.items.length > 0);
  });

  ngOnInit(): void {
    void this.notifications.reload();
  }

  protected async markAll(): Promise<void> {
    this.busy.set(true);
    try {
      const unread = this.notifications.items().filter((item) => !item.readAt);
      await Promise.all(
        unread.map((item) => this.notifications.markRead(item).catch(() => undefined)),
      );
    } finally {
      this.busy.set(false);
    }
  }

  protected async open(item: AppNotification): Promise<void> {
    await this.notifications.markRead(item).catch(() => undefined);
    await this.router.navigate(this.linkFor(item));
  }

  /** The same notification leads to a different page depending on the user's role. */
  private linkFor(item: AppNotification): unknown[] {
    if (this.auth.hasRole('Manager')) {
      return item.sceneId
        ? ['/manager/orders', item.orderId, 'scenes', item.sceneId]
        : ['/manager/orders', item.orderId];
    }
    if (this.auth.hasRole('Visualizer') && item.sceneId) {
      return ['/visualizer/scenes', item.sceneId];
    }
    return ['/client/orders', item.orderId];
  }
}

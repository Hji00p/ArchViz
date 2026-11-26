import { DatePipe } from '@angular/common';
import { Component, inject, OnInit } from '@angular/core';
import { Router } from '@angular/router';
import { AuthService } from '../core/auth.service';
import { AppNotification } from '../core/models';
import { NotificationsService } from '../core/notifications.service';

/** All notifications; opening one marks it as read and goes to the related order or scene. */
@Component({
  selector: 'app-notifications',
  imports: [DatePipe],
  template: `
    <div class="page stack">
      <div class="page-header">
        <h1>Notifications</h1>
        <span class="muted small">{{ notifications.live() ? 'Live updates on' : 'Live updates off: refresh to see new ones' }}</span>
      </div>
      <div class="card">
        <ul class="list">
          @for (item of notifications.items(); track item.id) {
            <li [class.unread]="!item.readAt">
              <button class="link" (click)="open(item)">{{ item.title }}</button>
              <span class="muted small">{{ item.createdAt | date: 'short' }}</span>
            </li>
          } @empty {
            <li class="empty">No notifications.</li>
          }
        </ul>
      </div>
    </div>
  `,
  styles: `
    li { padding: .35rem 0; border-bottom: 1px solid var(--border); }
    li:last-child { border-bottom: none; }
    li.unread button { font-weight: 700; }
  `,
})
export class NotificationsPage implements OnInit {
  protected readonly notifications = inject(NotificationsService);
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);

  ngOnInit(): void {
    void this.notifications.reload();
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

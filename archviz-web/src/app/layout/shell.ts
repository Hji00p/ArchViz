import { Component, effect, inject, signal } from '@angular/core';
import { RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { AuthService } from '../core/auth.service';
import { NotificationsService } from '../core/notifications.service';

/** Layout of signed-in pages: navigation for each role the user has, notifications, sign-out. */
@Component({
  selector: 'app-shell',
  imports: [RouterOutlet, RouterLink, RouterLinkActive],
  template: `
    <header>
      <nav class="bar" aria-label="Main">
        <a class="brand" [routerLink]="auth.homePath()">ArchViz</a>

        @if (auth.hasRole('Client')) {
          <a routerLink="/client/orders" routerLinkActive="active">My orders</a>
        }
        @if (auth.hasRole('Manager')) {
          <a routerLink="/manager/queue" routerLinkActive="active">Queue</a>
          <a routerLink="/manager/orders" routerLinkActive="active">Managed orders</a>
          <a routerLink="/manager/requests" routerLinkActive="active">Requests</a>
        }
        @if (auth.hasRole('Visualizer')) {
          <a routerLink="/visualizer/scenes" routerLinkActive="active">My scenes</a>
        }
        @if (auth.hasRole('Admin')) {
          <a routerLink="/admin/users" routerLinkActive="active">Users</a>
          <a routerLink="/admin/models" routerLinkActive="active">ML models</a>
          <a routerLink="/admin/audit" routerLinkActive="active">Audit</a>
        }

        <span class="spacer"></span>

        <a routerLink="/notifications" routerLinkActive="active" class="bell"
           [attr.aria-label]="'Notifications, ' + notifications.unread() + ' unread'">
          Notifications
          @if (notifications.unread() > 0) { <span class="count">{{ notifications.unread() }}</span> }
        </a>
        <span class="muted small email">{{ auth.user()?.email }}</span>
        <button class="secondary" (click)="auth.logout()">Sign out</button>
      </nav>
    </header>

    <main>
      <router-outlet />
    </main>

    @if (toast(); as item) {
      <div class="toast card" role="status">
        <strong>{{ item.title }}</strong>
        <button class="link small" (click)="toast.set(null)">Dismiss</button>
      </div>
    }
  `,
  styles: `
    header { background: var(--surface); border-bottom: 1px solid var(--border); position: sticky; top: 0; z-index: 10; }
    .bar { max-width: 1120px; margin: 0 auto; padding: .6rem 1rem; display: flex; align-items: center; gap: 1rem; flex-wrap: wrap; }
    .bar a { color: var(--text-muted); font-weight: 500; }
    .bar a.active { color: var(--text); }
    .brand { color: var(--text) !important; font-weight: 700; font-size: 1.05rem; margin-right: .5rem; }
    .bell { display: inline-flex; align-items: center; gap: .35rem; }
    .count { background: var(--danger); color: #fff; border-radius: 999px; font-size: .72rem; padding: 0 .4rem; }
    .toast { position: fixed; right: 1rem; bottom: 1rem; display: grid; gap: .25rem; max-width: 320px; z-index: 20; }
    @media (max-width: 640px) { .email { display: none; } }
  `,
})
export class Shell {
  protected readonly auth = inject(AuthService);
  protected readonly notifications = inject(NotificationsService);
  protected readonly toast = this.notifications.latest;

  constructor() {
    // A real-time notification shows for a few seconds.
    let timer: ReturnType<typeof setTimeout> | undefined;
    effect(() => {
      if (this.toast()) {
        clearTimeout(timer);
        timer = setTimeout(() => this.toast.set(null), 6000);
      }
    });

    // Roles may have changed since the last visit (for example, set by an admin).
    void this.auth.loadUser().catch(() => undefined);
  }
}

import { computed, effect, inject, Injectable, signal } from '@angular/core';
import {
  HubConnection,
  HubConnectionBuilder,
  HubConnectionState,
  LogLevel,
} from '@microsoft/signalr';
import { ApiService } from './api.service';
import { AuthService } from './auth.service';
import { AppNotification } from './models';

/**
 * Notifications of the signed-in user. The list is loaded over HTTP once, then new
 * notifications arrive in real time through the SignalR hub /hubs/notifications.
 * If the hub is not reachable, the list still works; it refreshes when the page opens.
 */
@Injectable({ providedIn: 'root' })
export class NotificationsService {
  private readonly api = inject(ApiService);
  private readonly auth = inject(AuthService);
  private connection: HubConnection | null = null;

  readonly items = signal<AppNotification[]>([]);
  readonly unread = computed(() => this.items().filter((item) => !item.readAt).length);
  readonly live = signal(false);

  /** The last notification that arrived in real time, for a short toast. */
  readonly latest = signal<AppNotification | null>(null);

  constructor() {
    // Connect when a user signs in and disconnect when they sign out.
    effect(() => {
      if (this.auth.isSignedIn()) {
        void this.start();
      } else {
        void this.stop();
      }
    });
  }

  async reload(): Promise<void> {
    try {
      this.items.set(await this.api.notifications());
    } catch {
      // The bell stays empty; the notifications page shows the error.
    }
  }

  async markRead(item: AppNotification): Promise<void> {
    if (item.readAt) return;
    await this.api.markNotificationRead(item.id);
    this.items.update((items) =>
      items.map((current) =>
        current.id === item.id ? { ...current, readAt: new Date().toISOString() } : current,
      ),
    );
  }

  private async start(): Promise<void> {
    await this.reload();
    if (this.connection) return;

    this.connection = new HubConnectionBuilder()
      .withUrl('/hubs/notifications', { accessTokenFactory: () => this.auth.freshAccessToken() })
      .withAutomaticReconnect()
      .configureLogging(LogLevel.Warning)
      .build();

    this.connection.on('notification', (item: AppNotification) => {
      this.items.update((items) => [item, ...items.filter((current) => current.id !== item.id)]);
      this.latest.set(item);
    });
    this.connection.onreconnected(() => this.live.set(true));
    this.connection.onreconnecting(() => this.live.set(false));
    this.connection.onclose(() => this.live.set(false));

    try {
      await this.connection.start();
      this.live.set(this.connection.state === HubConnectionState.Connected);
    } catch {
      this.live.set(false);
    }
  }

  private async stop(): Promise<void> {
    this.items.set([]);
    this.live.set(false);
    const connection = this.connection;
    this.connection = null;
    await connection?.stop();
  }
}

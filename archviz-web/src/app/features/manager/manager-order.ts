import { Component, computed, effect, inject, input, numberAttribute, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { ApiService } from '../../core/api.service';
import { AuthService } from '../../core/auth.service';
import { errorMessage } from '../../core/errors';
import { Order, Scene, UserSummary } from '../../core/models';
import { Attachments } from '../../shared/attachments';
import { Chat } from '../../shared/chat';
import { StatusBadge } from '../../shared/status-badge';

/** Order page for its manager: scenes, materials, client chat, completion, and transfer. */
@Component({
  selector: 'app-manager-order',
  imports: [FormsModule, RouterLink, Attachments, Chat, StatusBadge],
  template: `
    <div class="page stack">
      <a routerLink="/manager/orders" class="small">← Managed orders</a>
      @if (error()) { <div class="alert error">{{ error() }}</div> }
      @if (message()) { <div class="alert success">{{ message() }}</div> }

      @if (order(); as order) {
        <div class="page-header">
          <div>
            <h1>{{ order.title }}</h1>
            <app-status [status]="order.status" />
          </div>
          @if (isActive()) {
            <button (click)="complete()" [disabled]="busy() || !canComplete()"
              [title]="canComplete() ? '' : 'Every scene must be closed or cancelled, and at least one closed.'">
              Complete order
            </button>
          }
        </div>

        <div class="card">
          <h2>Client description</h2>
          <p class="pre">{{ order.description }}</p>
        </div>

        <div class="card stack">
          <h2>Scenes</h2>
          <table>
            <thead><tr><th>Scene</th><th>Status</th></tr></thead>
            <tbody>
              @for (scene of scenes(); track scene.id) {
                <tr>
                  <td><a [routerLink]="['/manager/orders', order.id, 'scenes', scene.id]">{{ scene.name }}</a></td>
                  <td><app-status [status]="scene.status" /></td>
                </tr>
              } @empty {
                <tr><td colspan="2" class="empty">Split the order into scenes, for example Kitchen and Living room.</td></tr>
              }
            </tbody>
          </table>
          @if (isActive()) {
            <form class="form-inline" (ngSubmit)="createScene()">
              <label>New scene <input name="sceneName" [(ngModel)]="sceneName" maxlength="200" placeholder="Kitchen" /></label>
              <button type="submit" [disabled]="busy() || !sceneName.trim()">Add scene</button>
            </form>
          }
        </div>

        <div class="grid-2">
          <app-attachments [orderId]="order.id" />
          <app-chat [orderId]="order.id" title="Chat with the client" [readOnly]="!isActive()" />
        </div>

        @if (isActive()) {
          <div class="card stack">
            <h2>Transfer to another manager</h2>
            <p class="muted small">The order moves only after the other manager accepts.</p>
            <div class="form-inline">
              <label>
                Manager
                <select [(ngModel)]="transferTo">
                  <option value="">Choose…</option>
                  @for (manager of managers(); track manager.id) {
                    <option [value]="manager.id">{{ manager.email }}</option>
                  }
                </select>
              </label>
              <label>Reason <input [(ngModel)]="transferReason" maxlength="2000" /></label>
              <button class="secondary" (click)="transfer()" [disabled]="busy() || !transferTo || !transferReason.trim()">Send request</button>
            </div>
          </div>
        }
      }
    </div>
  `,
})
export class ManagerOrderPage {
  private readonly api = inject(ApiService);
  private readonly auth = inject(AuthService);

  readonly orderId = input.required({ transform: numberAttribute });

  protected readonly order = signal<Order | null>(null);
  protected readonly scenes = signal<Scene[]>([]);
  protected readonly managers = signal<UserSummary[]>([]);
  protected readonly error = signal('');
  protected readonly message = signal('');
  protected readonly busy = signal(false);
  protected sceneName = '';
  protected transferTo = '';
  protected transferReason = '';

  protected readonly isActive = computed(() => ['InPlanning', 'InProgress'].includes(this.order()?.status ?? ''));
  protected readonly canComplete = computed(() => {
    const scenes = this.scenes();
    return (
      scenes.length > 0 &&
      scenes.every((scene) => scene.status === 'Closed' || scene.status === 'Cancelled') &&
      scenes.some((scene) => scene.status === 'Closed')
    );
  });

  constructor() {
    effect(() => void this.load(this.orderId()));
  }

  private async load(orderId: number): Promise<void> {
    try {
      this.order.set(await this.api.managedOrder(orderId));
      this.scenes.set(await this.api.orderScenes(orderId));
      if (this.managers().length === 0 && this.isActive()) {
        const me = this.auth.user()?.userId;
        this.managers.set((await this.api.usersByRole('Manager')).filter((manager) => manager.id !== me));
      }
    } catch (error) {
      this.error.set(errorMessage(error));
    }
  }

  protected createScene(): Promise<void> {
    return this.run(async () => {
      await this.api.createScene(this.orderId(), this.sceneName.trim());
      this.sceneName = '';
    });
  }

  protected complete(): Promise<void> {
    return this.run(async () => {
      await this.api.completeOrder(this.orderId());
      this.message.set('The order is completed.');
    });
  }

  protected transfer(): Promise<void> {
    return this.run(async () => {
      await this.api.requestTransfer(this.orderId(), this.transferTo, this.transferReason.trim());
      this.transferReason = '';
      this.message.set('The transfer request was sent.');
    });
  }

  private async run(action: () => Promise<void>): Promise<void> {
    this.busy.set(true);
    this.error.set('');
    this.message.set('');
    try {
      await action();
      await this.load(this.orderId());
    } catch (error) {
      this.error.set(errorMessage(error));
    } finally {
      this.busy.set(false);
    }
  }
}

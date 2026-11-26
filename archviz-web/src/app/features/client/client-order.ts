import { Component, computed, effect, inject, input, numberAttribute, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { ApiService } from '../../core/api.service';
import { errorMessage } from '../../core/errors';
import { Order, Render, Scene } from '../../core/models';
import { Attachments } from '../../shared/attachments';
import { Chat } from '../../shared/chat';
import { RenderGallery } from '../../shared/render-gallery';
import { StatusBadge } from '../../shared/status-badge';

/**
 * Order page for the client: details, materials, scenes with published renders,
 * feedback on renders, chat with the manager, and the cancellation request.
 */
@Component({
  selector: 'app-client-order',
  imports: [FormsModule, RouterLink, Attachments, Chat, RenderGallery, StatusBadge],
  template: `
    <div class="page stack">
      <a routerLink="/client/orders" class="small">← My orders</a>
      @if (error()) { <div class="alert error">{{ error() }}</div> }

      @if (order(); as order) {
        <div class="page-header">
          <div>
            <h1>{{ order.title }}</h1>
            <app-status [status]="order.status" />
          </div>
        </div>

        <div class="card">
          <h2>Description</h2>
          <p class="pre">{{ order.description }}</p>
          @if (order.status === 'Submitted') {
            <p class="muted small">Waiting for a manager to take the order.</p>
          }
        </div>

        <div class="grid-2">
          <app-attachments [orderId]="order.id" [canUpload]="isOpen()" />

          <div class="card stack">
            <h2>Scenes</h2>
            <ul class="list">
              @for (scene of scenes(); track scene.id) {
                <li>
                  <button class="link" (click)="openScene(scene)">{{ scene.name }}</button>
                  <app-status [status]="scene.status" />
                </li>
              } @empty {
                <li class="empty">The manager has not planned scenes yet.</li>
              }
            </ul>
          </div>
        </div>

        @if (scene(); as scene) {
          <div class="card stack">
            <div class="row">
              <h2>{{ scene.name }}: renders</h2>
              <span class="spacer"></span>
              <app-status [status]="scene.status" />
            </div>
            <p class="muted small">You see the versions the manager has published.</p>
            <app-render-gallery [orderId]="order.id" [sceneId]="scene.id" [renders]="renders()"
              [selectedId]="selected()?.id ?? null" (select)="selected.set($event)" />

            @if (canReview()) {
              <div class="card stack">
                <h3>Feedback on v{{ selected()!.versionNumber }}</h3>
                <div class="row">
                  <button (click)="accept()" [disabled]="busy()">Accept this render</button>
                </div>
                <label>
                  Or describe what to change
                  <textarea [(ngModel)]="changes" maxlength="2000" rows="3"></textarea>
                </label>
                <div><button class="secondary" (click)="requestChanges()" [disabled]="busy() || !changes.trim()">Request changes</button></div>
              </div>
            }
            @if (message()) { <div class="alert success">{{ message() }}</div> }
          </div>
        }

        <app-chat [orderId]="order.id" title="Chat with your manager" [readOnly]="!isOpen() || !order.managerId" />

        @if (isOpen()) {
          <div class="card stack">
            <h2>Cancel the order</h2>
            <p class="muted small">
              {{ order.managerId ? 'The manager confirms the cancellation.' : 'The order is not taken yet, so it is cancelled at once.' }}
            </p>
            <label>Reason <input [(ngModel)]="cancelReason" maxlength="2000" /></label>
            <div><button class="danger" (click)="cancel()" [disabled]="busy() || !cancelReason.trim()">Request cancellation</button></div>
          </div>
        }
      }
    </div>
  `,
})
export class ClientOrderPage {
  private readonly api = inject(ApiService);

  readonly orderId = input.required({ transform: numberAttribute });

  protected readonly order = signal<Order | null>(null);
  protected readonly scenes = signal<Scene[]>([]);
  protected readonly scene = signal<Scene | null>(null);
  protected readonly renders = signal<Render[]>([]);
  protected readonly selected = signal<Render | null>(null);
  protected readonly error = signal('');
  protected readonly message = signal('');
  protected readonly busy = signal(false);
  protected changes = '';
  protected cancelReason = '';

  protected readonly isOpen = computed(() => {
    const status = this.order()?.status;
    return status !== undefined && status !== 'Completed' && status !== 'Cancelled';
  });

  protected readonly canReview = computed(
    () => this.scene()?.status === 'ClientReview' && this.selected()?.status === 'Published',
  );

  constructor() {
    effect(() => void this.load(this.orderId()));
  }

  private async load(orderId: number): Promise<void> {
    try {
      this.order.set(await this.api.myOrder(orderId));
      this.scenes.set(await this.api.orderScenes(orderId));
      const current = this.scene();
      if (current) {
        await this.showScene(this.scenes().find((scene) => scene.id === current.id) ?? current);
      }
    } catch (error) {
      this.error.set(errorMessage(error));
    }
  }

  /** The client picks another scene: the previous feedback message no longer applies. */
  protected openScene(scene: Scene): Promise<void> {
    this.message.set('');
    return this.showScene(scene);
  }

  private async showScene(scene: Scene): Promise<void> {
    this.scene.set(scene);
    try {
      const renders = await this.api.renders(this.orderId(), scene.id);
      this.renders.set(renders);
      this.selected.set(renders.at(-1) ?? null);
    } catch (error) {
      this.error.set(errorMessage(error));
    }
  }

  protected async accept(): Promise<void> {
    await this.act(async (scene, render) => {
      await this.api.acceptRender(this.orderId(), scene.id, render.id);
      this.message.set('Thank you! The manager will close the scene.');
    });
  }

  protected async requestChanges(): Promise<void> {
    await this.act(async (scene, render) => {
      await this.api.requestClientChanges(this.orderId(), scene.id, render.id, this.changes.trim());
      this.changes = '';
      this.message.set('Your request was sent to the manager.');
    });
  }

  protected async cancel(): Promise<void> {
    this.busy.set(true);
    try {
      await this.api.requestCancellation(this.orderId(), this.cancelReason.trim());
      this.cancelReason = '';
      await this.load(this.orderId());
    } catch (error) {
      this.error.set(errorMessage(error));
    } finally {
      this.busy.set(false);
    }
  }

  private async act(action: (scene: Scene, render: Render) => Promise<void>): Promise<void> {
    const scene = this.scene();
    const render = this.selected();
    if (!scene || !render) return;

    this.busy.set(true);
    this.error.set('');
    try {
      await action(scene, render);
      await this.load(this.orderId());
    } catch (error) {
      this.error.set(errorMessage(error));
    } finally {
      this.busy.set(false);
    }
  }
}

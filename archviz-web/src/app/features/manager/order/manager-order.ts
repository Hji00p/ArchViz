import { Component, computed, effect, inject, input, numberAttribute, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { ApiService } from '../../../core/api.service';
import { AuthService } from '../../../core/auth.service';
import { Order, Scene, UserSummary } from '../../../core/models';
import { PageActions } from '../../../core/page-actions';
import {
  isManagersTurn,
  ORDER_STEPS,
  orderStep,
  sceneProgress,
  sceneStageForManager,
} from '../../../core/workflow';
import { Attachments } from '../../../shared/attachments/attachments';
import { Chat } from '../../../shared/chat/chat';
import { Callout } from '../../../shared/ui/callout';
import { EmptyState } from '../../../shared/ui/empty-state';
import { Icon } from '../../../shared/ui/icon';
import { SkeletonRows } from '../../../shared/ui/skeleton-rows';
import { StatusBadge } from '../../../shared/ui/status-badge';
import { Steps } from '../../../shared/ui/steps';

/** Order page for its manager: progress, scenes, materials, client chat, completion, and transfer. */
@Component({
  selector: 'app-manager-order',
  imports: [
    FormsModule,
    RouterLink,
    Attachments,
    Callout,
    Chat,
    EmptyState,
    Icon,
    SkeletonRows,
    StatusBadge,
    Steps,
  ],
  templateUrl: './manager-order.html',
  styleUrl: './manager-order.css',
})
export class ManagerOrderPage {
  private readonly api = inject(ApiService);
  private readonly auth = inject(AuthService);

  readonly orderId = input.required({ transform: numberAttribute });

  protected readonly steps = ORDER_STEPS;
  protected readonly isManagersTurn = isManagersTurn;
  protected readonly sceneProgress = sceneProgress;
  protected readonly sceneStage = sceneStageForManager;
  protected readonly actions = new PageActions(() => this.load(this.orderId()));
  protected readonly order = signal<Order | null>(null);
  protected readonly scenes = signal<Scene[]>([]);
  protected readonly managers = signal<UserSummary[]>([]);
  protected sceneName = '';
  protected transferTo = '';
  protected transferReason = '';

  protected readonly step = computed(() => orderStep(this.order()?.status ?? 'Submitted'));
  protected readonly isActive = computed(() =>
    ['InPlanning', 'InProgress'].includes(this.order()?.status ?? ''),
  );
  protected readonly closedScenes = computed(
    () => this.scenes().filter((scene) => scene.status === 'Closed').length,
  );
  protected readonly yourTurn = computed(() =>
    this.scenes().filter((scene) => isManagersTurn(scene.status)),
  );
  protected readonly yourTurnNames = computed(() =>
    this.yourTurn()
      .map((scene) => `${scene.name}: ${sceneStageForManager(scene.status)}`)
      .join(' · '),
  );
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
      const [order, scenes] = await Promise.all([
        this.api.managedOrder(orderId),
        this.api.orderScenes(orderId),
      ]);
      this.order.set(order);
      this.scenes.set(scenes);
      if (this.managers().length === 0 && this.isActive()) {
        const me = this.auth.user()?.userId;
        this.managers.set(
          (await this.api.usersByRole('Manager')).filter((manager) => manager.id !== me),
        );
      }
    } catch (error) {
      this.actions.fail(error);
    }
  }

  protected async createScene(): Promise<void> {
    const done = await this.actions.run(() =>
      this.api.createScene(this.orderId(), this.sceneName.trim()),
    );
    if (done) this.sceneName = '';
  }

  protected complete(): void {
    void this.actions.run(() => this.api.completeOrder(this.orderId()), 'The order is completed.');
  }

  protected async transfer(): Promise<void> {
    const done = await this.actions.run(
      () => this.api.requestTransfer(this.orderId(), this.transferTo, this.transferReason.trim()),
      'The transfer request was sent.',
    );
    if (done) this.transferReason = '';
  }
}

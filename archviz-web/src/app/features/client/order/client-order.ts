import { DatePipe } from '@angular/common';
import { Component, computed, effect, inject, input, numberAttribute, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { ApiService } from '../../../core/api.service';
import { Order, Render, Scene } from '../../../core/models';
import { PageActions } from '../../../core/page-actions';
import { isOrderOpen, ORDER_STEPS, orderStep } from '../../../core/workflow';
import { Attachments } from '../../../shared/attachments/attachments';
import { Chat } from '../../../shared/chat/chat';
import { RenderGallery } from '../../../shared/render-gallery/render-gallery';
import { Callout, CalloutTone } from '../../../shared/ui/callout';
import { Decision } from '../../../shared/ui/decision';
import { EmptyState } from '../../../shared/ui/empty-state';
import { SkeletonRows } from '../../../shared/ui/skeleton-rows';
import { StatusBadge } from '../../../shared/ui/status-badge';
import { Steps } from '../../../shared/ui/steps';

interface NextStep {
  tone: CalloutTone;
  title: string;
  text: string;
  reviewScene?: Scene;
}

/**
 * Order page for the client, laid out like a client portal: where the order stands and what happens
 * next on top; the brief, scenes and render review on the left; details, materials and chat on the right.
 */
@Component({
  selector: 'app-client-order',
  imports: [
    DatePipe,
    FormsModule,
    RouterLink,
    Attachments,
    Callout,
    Chat,
    Decision,
    EmptyState,
    RenderGallery,
    SkeletonRows,
    StatusBadge,
    Steps,
  ],
  templateUrl: './client-order.html',
  styleUrl: './client-order.css',
})
export class ClientOrderPage {
  private readonly api = inject(ApiService);

  readonly orderId = input.required({ transform: numberAttribute });

  protected readonly steps = ORDER_STEPS;
  protected readonly actions = new PageActions(() => this.load(this.orderId()));
  protected readonly order = signal<Order | null>(null);
  protected readonly scenes = signal<Scene[]>([]);
  protected readonly scene = signal<Scene | null>(null);
  protected readonly renders = signal<Render[]>([]);
  protected readonly selected = signal<Render | null>(null);
  protected cancelReason = '';

  protected readonly isOpen = computed(() => {
    const order = this.order();
    return order !== null && isOrderOpen(order.status);
  });
  protected readonly step = computed(() => orderStep(this.order()?.status ?? 'Submitted'));
  protected readonly closedScenes = computed(
    () => this.scenes().filter((scene) => scene.status === 'Closed').length,
  );
  protected readonly canReview = computed(
    () => this.scene()?.status === 'ClientReview' && this.selected()?.status === 'Published',
  );

  /** The one thing the client should know or do now. */
  protected readonly next = computed<NextStep | null>(() => {
    const order = this.order();
    if (!order) return null;
    const waiting = this.scenes().find((scene) => scene.status === 'ClientReview');

    if (order.status === 'Cancelled') {
      return {
        tone: 'danger',
        title: 'This order was cancelled',
        text: 'Its history, files and chat stay here.',
      };
    }
    if (order.status === 'Completed') {
      return {
        tone: 'success',
        title: 'All done',
        text: 'Every scene is finished. The renders stay here to view and download.',
      };
    }
    if (waiting) {
      return {
        tone: 'info',
        title: `${waiting.name} is waiting for your review`,
        text: 'Accept the render or tell the manager what to change.',
        reviewScene: waiting,
      };
    }
    if (order.status === 'Submitted') {
      return {
        tone: 'info',
        title: 'Waiting for a manager',
        text: 'Usually within one working day. Meanwhile, add drawings and references under Materials.',
      };
    }
    if (order.status === 'InPlanning') {
      return {
        tone: 'info',
        title: 'Your manager is planning the scenes',
        text: 'They split the order into scenes and agree the hours with a visualizer.',
      };
    }
    return {
      tone: 'info',
      title: 'Renders are in production',
      text: 'You get a notification as soon as a version is ready for your review.',
    };
  });

  constructor() {
    effect(() => void this.load(this.orderId()));
  }

  /** Loads the order and its scenes, and keeps the open scene (or opens the one waiting for review). */
  private async load(orderId: number): Promise<void> {
    try {
      const [order, scenes] = await Promise.all([
        this.api.myOrder(orderId),
        this.api.orderScenes(orderId),
      ]);
      this.order.set(order);
      this.scenes.set(scenes);
      const current = this.scene();
      const target =
        scenes.find((scene) => scene.id === current?.id) ??
        scenes.find((scene) => scene.status === 'ClientReview') ??
        scenes[0];
      if (target) await this.showScene(target);
    } catch (error) {
      this.actions.fail(error);
    }
  }

  /** The client picks another scene: the previous feedback message no longer applies. */
  protected openScene(scene: Scene): Promise<void> {
    this.actions.message.set('');
    return this.showScene(scene);
  }

  protected async goReview(scene: Scene): Promise<void> {
    await this.openScene(scene);
    document.getElementById('renders')?.scrollIntoView({ behavior: 'smooth', block: 'start' });
  }

  private async showScene(scene: Scene): Promise<void> {
    this.scene.set(scene);
    try {
      const renders = await this.api.renders(this.orderId(), scene.id);
      this.renders.set(renders);
      this.selected.set(renders.at(-1) ?? null);
    } catch (error) {
      this.actions.fail(error);
    }
  }

  protected accept(): void {
    const { scene, render } = this.reviewed();
    void this.actions.run(
      () => this.api.acceptRender(this.orderId(), scene.id, render.id),
      'Thank you! The manager will close the scene.',
    );
  }

  protected requestChanges(text: string): void {
    const { scene, render } = this.reviewed();
    void this.actions.run(
      () => this.api.requestClientChanges(this.orderId(), scene.id, render.id, text),
      'Your request was sent to the manager.',
    );
  }

  protected async cancel(): Promise<void> {
    const done = await this.actions.run(() =>
      this.api.requestCancellation(this.orderId(), this.cancelReason.trim()),
    );
    if (done) this.cancelReason = '';
  }

  /** The scene and render under review; the decision bar is shown only when both exist. */
  private reviewed(): { scene: Scene; render: Render } {
    return { scene: this.scene()!, render: this.selected()! };
  }
}

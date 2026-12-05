import { DatePipe, DecimalPipe } from '@angular/common';
import { Component, computed, effect, inject, input, numberAttribute, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { ApiService } from '../../../core/api.service';
import { notFoundAsNull } from '../../../core/errors';
import {
  Render,
  Revision,
  SavedPrediction,
  Scene,
  SceneAssessment,
  SceneTimeSummary,
  UserSummary,
} from '../../../core/models';
import { PageActions } from '../../../core/page-actions';
import { SCENE_STEPS, sceneStep } from '../../../core/workflow';
import { Chat } from '../../../shared/chat/chat';
import { RenderGallery } from '../../../shared/render-gallery/render-gallery';
import { RevisionList } from '../../../shared/revision-list/revision-list';
import { Decision } from '../../../shared/ui/decision';
import { EmptyState } from '../../../shared/ui/empty-state';
import { SkeletonRows } from '../../../shared/ui/skeleton-rows';
import { StatusBadge } from '../../../shared/ui/status-badge';
import { Steps } from '../../../shared/ui/steps';

/**
 * The manager's work card of one scene, top to bottom in the order of the workflow:
 * requirements and visualizer → estimate and plan → time → renders and review → revisions → closing.
 */
@Component({
  selector: 'app-manager-scene',
  imports: [
    FormsModule,
    RouterLink,
    DatePipe,
    DecimalPipe,
    Chat,
    Decision,
    EmptyState,
    RenderGallery,
    RevisionList,
    SkeletonRows,
    StatusBadge,
    Steps,
  ],
  templateUrl: './manager-scene.html',
  styleUrl: './manager-scene.css',
})
export class ManagerScenePage {
  private readonly api = inject(ApiService);

  readonly orderId = input.required({ transform: numberAttribute });
  readonly sceneId = input.required({ transform: numberAttribute });

  protected readonly scene = signal<Scene | null>(null);
  protected readonly assessment = signal<SceneAssessment | null>(null);
  protected readonly savedPrediction = signal<SavedPrediction | null>(null);
  protected readonly time = signal<SceneTimeSummary | null>(null);
  protected readonly renders = signal<Render[]>([]);
  protected readonly selected = signal<Render | null>(null);
  protected readonly revisions = signal<Revision[]>([]);
  protected readonly visualizers = signal<UserSummary[]>([]);
  protected readonly classifying = signal<Revision | null>(null);
  protected readonly actions = new PageActions(() => this.load(this.orderId(), this.sceneId()));

  protected requirements = '';
  protected visualizerId = '';
  protected reassignReason = '';
  protected approvedHours = 0;
  protected adjustmentReason = '';
  protected classification: 'Correction' | 'ScopeChange' = 'Correction';
  protected classificationReason = '';
  protected scopeRequirements = '';
  protected cancelReason = '';

  protected readonly steps = SCENE_STEPS;
  protected readonly five = [1, 2, 3, 4, 5];
  protected readonly step = computed(() => sceneStep(this.scene()?.status ?? 'AwaitingAssessment'));
  protected readonly timePercent = computed(() => {
    const t = this.time();
    if (!t?.approvedHours) return t?.actualHours ? 100 : 0;
    return Math.min(100, (t.actualHours / t.approvedHours) * 100);
  });
  protected readonly complexity = computed(() => {
    const a = this.assessment();
    if (!a) return [];
    return [
      { label: 'Modeling', value: a.modelingComplexity },
      { label: 'Materials', value: a.materialsComplexity },
      { label: 'Lighting', value: a.lightingComplexity },
      { label: 'Post-processing', value: a.postProcessingComplexity },
    ];
  });

  protected readonly prediction = computed(
    () => this.savedPrediction() ?? this.assessment()?.prediction ?? null,
  );
  protected readonly finished = computed(() =>
    ['Closed', 'Cancelled'].includes(this.scene()?.status ?? ''),
  );

  constructor() {
    effect(() => void this.load(this.orderId(), this.sceneId()));
  }

  private async load(orderId: number, sceneId: number): Promise<void> {
    try {
      const scenes = await this.api.orderScenes(orderId);
      this.scene.set(scenes.find((scene) => scene.id === sceneId) ?? null);
      if (!this.scene()) {
        this.actions.error.set('Scene not found.');
        return;
      }

      const [assessment, time, renders, revisions] = await Promise.all([
        this.api.sceneAssessment(orderId, sceneId).catch(notFoundAsNull),
        this.api.timeSummary(orderId, sceneId).catch(notFoundAsNull),
        this.api.renders(orderId, sceneId),
        this.api.revisions(orderId, sceneId),
      ]);

      this.assessment.set(assessment);
      this.savedPrediction.set(null);
      this.time.set(time);
      this.renders.set(renders);
      this.selected.set(renders.at(-1) ?? null);
      this.revisions.set(revisions);
      this.approvedHours = assessment?.prediction?.predictedHours ?? this.approvedHours;

      if (this.visualizers().length === 0) {
        this.visualizers.set(await this.api.usersByRole('Visualizer'));
      }
    } catch (error) {
      this.actions.fail(error);
    }
  }

  protected saveRequirements = () =>
    this.run('A new requirements version was saved.', async () => {
      await this.api.addRequirements(this.orderId(), this.sceneId(), this.requirements.trim());
      this.requirements = '';
    });

  protected assign = () =>
    this.run('The visualizer was assigned.', () =>
      this.api.assignVisualizer(this.orderId(), this.sceneId(), this.visualizerId),
    );

  protected reassign = () =>
    this.run('The visualizer was replaced.', async () => {
      await this.api.reassignVisualizer(
        this.orderId(),
        this.sceneId(),
        this.visualizerId,
        this.reassignReason.trim(),
      );
      this.reassignReason = '';
    });

  /** Asks the ML model for hours; this does not change the scene, so nothing is reloaded. */
  protected predict(): void {
    void this.actions.run(async () => {
      const prediction = await this.api.savePrediction(this.orderId(), this.sceneId());
      this.savedPrediction.set(prediction);
      this.approvedHours = prediction.predictedHours;
    });
  }

  protected approve = () =>
    this.run('The plan was approved. The visualizer can start.', async () => {
      await this.api.approvePlan(
        this.orderId(),
        this.sceneId(),
        this.prediction()!.id,
        this.approvedHours,
        this.adjustmentReason.trim(),
      );
      this.adjustmentReason = '';
    });

  protected publish = () =>
    this.run('The render was published to the client.', () =>
      this.api.publishRender(this.orderId(), this.sceneId(), this.selected()!.id),
    );

  protected returnToVisualizer = (comment: string) =>
    this.run('The render was returned to the visualizer.', () =>
      this.api.requestInternalChanges(this.orderId(), this.sceneId(), this.selected()!.id, comment),
    );

  protected classify = (revision: Revision) =>
    this.run('The request was classified.', async () => {
      await this.api.classifyRevision(
        this.orderId(),
        this.sceneId(),
        revision.id,
        this.classification,
        this.classificationReason.trim(),
        this.classification === 'ScopeChange' ? this.scopeRequirements.trim() : undefined,
      );
      this.classifying.set(null);
      this.classificationReason = '';
      this.scopeRequirements = '';
    });

  protected closeScene = () =>
    this.run('The scene is closed.', () => this.api.closeScene(this.orderId(), this.sceneId()));

  protected cancelScene = () =>
    this.run('The scene was cancelled.', async () => {
      await this.api.cancelScene(this.orderId(), this.sceneId(), this.cancelReason.trim());
      this.cancelReason = '';
    });

  private run(success: string, action: () => Promise<unknown>): Promise<boolean> {
    return this.actions.run(action, success);
  }
}

import { DatePipe, DecimalPipe } from '@angular/common';
import { Component, computed, effect, inject, input, numberAttribute, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { ApiService } from '../../../core/api.service';
import { notFoundAsNull } from '../../../core/errors';
import { Render, Revision, Scene, SceneRequirements, TimeEntry } from '../../../core/models';
import { PageActions } from '../../../core/page-actions';
import { SCENE_STEPS, sceneStep } from '../../../core/workflow';
import { Attachments } from '../../../shared/attachments/attachments';
import { Chat } from '../../../shared/chat/chat';
import { FileDrop } from '../../../shared/file-drop/file-drop';
import { RenderGallery } from '../../../shared/render-gallery/render-gallery';
import { RevisionList } from '../../../shared/revision-list/revision-list';
import { Callout } from '../../../shared/ui/callout';
import { SkeletonRows } from '../../../shared/ui/skeleton-rows';
import { StatusBadge } from '../../../shared/ui/status-badge';
import { Steps } from '../../../shared/ui/steps';

/** The visualizer's work card: requirements, assessment, start, time, renders, revisions, chat. */
@Component({
  selector: 'app-my-scene',
  imports: [
    FormsModule,
    RouterLink,
    DatePipe,
    DecimalPipe,
    Attachments,
    Callout,
    Chat,
    FileDrop,
    RenderGallery,
    RevisionList,
    SkeletonRows,
    StatusBadge,
    Steps,
  ],
  templateUrl: './my-scene.html',
  styleUrl: './my-scene.css',
})
export class MyScenePage {
  private readonly api = inject(ApiService);

  readonly sceneId = input.required({ transform: numberAttribute });

  protected readonly scene = signal<Scene | null>(null);
  protected readonly requirements = signal<SceneRequirements | null>(null);
  protected readonly entries = signal<TimeEntry[]>([]);
  protected readonly renders = signal<Render[]>([]);
  protected readonly revisions = signal<Revision[]>([]);
  protected readonly editingId = signal<number | null>(null);
  protected readonly actions = new PageActions(() => this.load(this.sceneId()));

  protected assessment = {
    viewsCount: 1,
    modelingComplexity: 3,
    materialsComplexity: 3,
    lightingComplexity: 3,
    postProcessingComplexity: 3,
  };
  protected customPercent = 0;
  protected timeDraft = { workDate: today(), hours: 1, description: '' };

  protected readonly steps = SCENE_STEPS;
  protected readonly five = [1, 2, 3, 4, 5] as const;
  protected readonly ratings = [
    { key: 'modelingComplexity', label: 'Modeling', hint: 'Geometry and furniture' },
    { key: 'materialsComplexity', label: 'Materials', hint: 'Textures and shaders' },
    { key: 'lightingComplexity', label: 'Lighting', hint: 'Light setup and mood' },
    { key: 'postProcessingComplexity', label: 'Post-processing', hint: 'Retouching and grading' },
  ] as const;
  protected readonly step = computed(() => sceneStep(this.scene()?.status ?? 'AwaitingAssessment'));
  protected readonly loggedHours = computed(() =>
    this.entries().reduce((sum, entry) => sum + entry.hours, 0),
  );
  /** Change requests the visualizer has to work on: the manager's own, and classified client ones. */
  protected readonly openRevisions = computed(
    () =>
      this.revisions().filter(
        (r) => !r.resolvedByRenderVersionId && (r.isInternal || r.classification),
      ).length,
  );

  protected readonly canLogTime = computed(() =>
    ['InProgress', 'InternalReview', 'ClientReview', 'ClientAccepted'].includes(
      this.scene()?.status ?? '',
    ),
  );

  constructor() {
    effect(() => void this.load(this.sceneId()));
  }

  private async load(sceneId: number): Promise<void> {
    try {
      const scene = (await this.api.myScenes()).find((item) => item.id === sceneId) ?? null;
      this.scene.set(scene);
      if (!scene) {
        this.actions.error.set('This scene is not assigned to you.');
        return;
      }

      const [requirements, entries, renders, revisions] = await Promise.all([
        this.api.mySceneRequirements(sceneId).catch(notFoundAsNull),
        this.api.myTimeEntries(sceneId).catch(() => []),
        this.api.renders(scene.orderId, sceneId),
        this.api.revisions(scene.orderId, sceneId).catch(() => []),
      ]);
      this.requirements.set(requirements);
      this.entries.set(entries);
      this.renders.set(renders);
      this.revisions.set(revisions);
    } catch (error) {
      this.actions.fail(error);
    }
  }

  protected assess = () =>
    this.run('The assessment was sent to the manager.', () =>
      this.api.submitAssessment(this.sceneId(), {
        ...this.assessment,
        requirementsRevisionId: this.requirements()!.id,
        customModelingRatio: Math.min(Math.max(this.customPercent, 0), 100) / 100,
      }),
    );

  protected start = () =>
    this.run('Work started. Good luck!', () => this.api.startWork(this.sceneId()));

  protected edit(entry: TimeEntry): void {
    this.editingId.set(entry.id);
    this.timeDraft = {
      workDate: entry.workDate,
      hours: entry.hours,
      description: entry.description,
    };
  }

  protected resetTime(): void {
    this.editingId.set(null);
    this.timeDraft = { workDate: today(), hours: 1, description: '' };
  }

  protected saveTime = () =>
    this.run('Time saved.', async () => {
      const input = { ...this.timeDraft, description: this.timeDraft.description.trim() };
      const id = this.editingId();
      await (id
        ? this.api.editTimeEntry(this.sceneId(), id, input)
        : this.api.addTimeEntry(this.sceneId(), input));
      this.resetTime();
    });

  protected async upload(file: File): Promise<void> {
    const scene = this.scene();
    if (!scene) return;

    await this.run('The render was sent for internal review.', () =>
      this.api.uploadRender(scene.orderId, scene.id, file),
    );
  }

  private async run(success: string, action: () => Promise<unknown>): Promise<void> {
    await this.actions.run(action, success);
  }
}

function today(): string {
  return new Date().toISOString().slice(0, 10);
}

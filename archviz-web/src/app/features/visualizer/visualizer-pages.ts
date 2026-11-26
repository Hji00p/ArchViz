import { DatePipe } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import { Component, computed, effect, inject, input, numberAttribute, OnInit, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { ApiService } from '../../core/api.service';
import { errorMessage } from '../../core/errors';
import { Render, Revision, Scene, SceneRequirements, TimeEntry } from '../../core/models';
import { Attachments } from '../../shared/attachments';
import { Chat } from '../../shared/chat';
import { RenderGallery } from '../../shared/render-gallery';
import { StatusBadge } from '../../shared/status-badge';

/** Scenes where the current user is the active visualizer. */
@Component({
  selector: 'app-my-scenes',
  imports: [RouterLink, StatusBadge],
  template: `
    <div class="page stack">
      <div class="page-header">
        <h1>My scenes</h1>
        <button class="secondary" (click)="load()">Refresh</button>
      </div>
      @if (error()) { <div class="alert error">{{ error() }}</div> }
      <div class="card">
        <table>
          <thead><tr><th>Scene</th><th>Order</th><th>Status</th></tr></thead>
          <tbody>
            @for (scene of scenes(); track scene.id) {
              <tr>
                <td><a [routerLink]="['/visualizer/scenes', scene.id]">{{ scene.name }}</a></td>
                <td class="muted">#{{ scene.orderId }}</td>
                <td><app-status [status]="scene.status" /></td>
              </tr>
            } @empty {
              <tr><td colspan="3" class="empty">No assigned scenes.</td></tr>
            }
          </tbody>
        </table>
      </div>
    </div>
  `,
})
export class MyScenesPage implements OnInit {
  private readonly api = inject(ApiService);

  protected readonly scenes = signal<Scene[]>([]);
  protected readonly error = signal('');

  ngOnInit(): void {
    void this.load();
  }

  async load(): Promise<void> {
    try {
      this.scenes.set(await this.api.myScenes());
    } catch (error) {
      this.error.set(errorMessage(error));
    }
  }
}

/** The visualizer's work card: requirements, assessment, start, time, renders, revisions, chat. */
@Component({
  selector: 'app-my-scene',
  imports: [FormsModule, RouterLink, DatePipe, Attachments, Chat, RenderGallery, StatusBadge],
  template: `
    <div class="page stack">
      <a routerLink="/visualizer/scenes" class="small">← My scenes</a>
      @if (error()) { <div class="alert error" role="alert">{{ error() }}</div> }
      @if (message()) { <div class="alert success">{{ message() }}</div> }

      @if (scene(); as scene) {
        <div class="page-header">
          <div>
            <h1>{{ scene.name }}</h1>
            <app-status [status]="scene.status" />
          </div>
          @if (scene.status === 'Ready') {
            <button (click)="start()" [disabled]="busy()">Start work</button>
          }
        </div>

        <div class="card stack">
          <h2>Requirements @if (requirements(); as r) { <span class="muted small">v{{ r.versionNumber }}</span> }</h2>
          @if (requirements(); as r) {
            <p class="pre">{{ r.requirements }}</p>
          } @else {
            <p class="empty">The manager has not written requirements yet.</p>
          }
        </div>

        @if (scene.status === 'AwaitingAssessment' && requirements()) {
          <form class="card form" (ngSubmit)="assess()">
            <h2>Assess the scene</h2>
            <p class="muted small">Complexity from 1 (simple) to 5 (very complex). The estimate goes to the manager with an ML prediction of hours.</p>
            <div class="grid-2">
              <label>Number of views <input type="number" name="views" min="1" [(ngModel)]="assessment.viewsCount" /></label>
              <label>Custom modeling share, % <input type="number" name="ratio" min="0" max="100" step="5" [(ngModel)]="customPercent" /></label>
              <label>Modeling <input type="number" name="modeling" min="1" max="5" [(ngModel)]="assessment.modelingComplexity" /></label>
              <label>Materials <input type="number" name="materials" min="1" max="5" [(ngModel)]="assessment.materialsComplexity" /></label>
              <label>Lighting <input type="number" name="lighting" min="1" max="5" [(ngModel)]="assessment.lightingComplexity" /></label>
              <label>Post-processing <input type="number" name="post" min="1" max="5" [(ngModel)]="assessment.postProcessingComplexity" /></label>
            </div>
            <div><button type="submit" [disabled]="busy()">Submit assessment</button></div>
          </form>
        }

        @if (scene.status === 'AwaitingPlanApproval') {
          <div class="alert info">Your assessment is with the manager. You can start once the plan is approved.</div>
        }

        <app-attachments [orderId]="scene.orderId" />

        @if (canLogTime()) {
          <div class="card stack">
            <h2>My time</h2>
            <table>
              <thead><tr><th>Date</th><th>Description</th><th class="num">Hours</th><th></th></tr></thead>
              <tbody>
                @for (entry of entries(); track entry.id) {
                  <tr>
                    <td>{{ entry.workDate }}</td>
                    <td>{{ entry.description }}</td>
                    <td class="num">{{ entry.hours }}</td>
                    <td class="num"><button class="link small" (click)="edit(entry)">Edit</button></td>
                  </tr>
                } @empty {
                  <tr><td colspan="4" class="empty">No time recorded yet.</td></tr>
                }
              </tbody>
            </table>
            <form class="form-inline" (ngSubmit)="saveTime()">
              <label>Date <input type="date" name="workDate" [(ngModel)]="timeDraft.workDate" required /></label>
              <label>Hours <input type="number" name="hours" min="0.25" step="0.25" [(ngModel)]="timeDraft.hours" required /></label>
              <label style="flex: 3 1 240px">What was done <input name="description" [(ngModel)]="timeDraft.description" required /></label>
              <button type="submit" [disabled]="busy() || !timeDraft.description.trim() || !(timeDraft.hours > 0)">
                {{ editingId() ? 'Save changes' : 'Add time' }}
              </button>
              @if (editingId()) { <button type="button" class="secondary" (click)="resetTime()">Cancel</button> }
            </form>
          </div>
        }

        <div class="card stack">
          <h2>Renders</h2>
          <app-render-gallery [orderId]="scene.orderId" [sceneId]="scene.id" [renders]="renders()" />
          @if (scene.status === 'InProgress') {
            <label>
              Upload a new version (PNG, JPEG, WebP, TIFF, EXR, up to 100 MB)
              <input type="file" accept=".png,.jpg,.jpeg,.webp,.tif,.tiff,.exr" (change)="upload($event)" [disabled]="busy()" />
            </label>
          }
        </div>

        <div class="card stack">
          <h2>Change requests</h2>
          <ul class="list">
            @for (revision of revisions(); track revision.id) {
              <li>
                <span class="pre">{{ revision.comment }}</span>
                <span class="muted small">
                  {{ revision.isInternal ? 'Manager' : 'Client' }} · {{ revision.createdAt | date: 'short' }}
                  @if (revision.resolvedByRenderVersionId) { · fixed }
                  @else if (!revision.isInternal && !revision.classification) { · waiting for the manager }
                </span>
              </li>
            } @empty {
              <li class="empty">No change requests.</li>
            }
          </ul>
        </div>

        <app-chat [orderId]="scene.orderId" [sceneId]="scene.id" title="Chat with the manager" />
      }
    </div>
  `,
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
  protected readonly error = signal('');
  protected readonly message = signal('');
  protected readonly busy = signal(false);

  protected assessment = {
    viewsCount: 1,
    modelingComplexity: 3,
    materialsComplexity: 3,
    lightingComplexity: 3,
    postProcessingComplexity: 3,
  };
  protected customPercent = 0;
  protected timeDraft = { workDate: today(), hours: 1, description: '' };

  protected readonly canLogTime = computed(() =>
    ['InProgress', 'InternalReview', 'ClientReview', 'ClientAccepted'].includes(this.scene()?.status ?? ''),
  );

  constructor() {
    effect(() => void this.load(this.sceneId()));
  }

  private async load(sceneId: number): Promise<void> {
    try {
      const scene = (await this.api.myScenes()).find((item) => item.id === sceneId) ?? null;
      this.scene.set(scene);
      if (!scene) {
        this.error.set('This scene is not assigned to you.');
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
      this.error.set(errorMessage(error));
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

  protected start = () => this.run('Work started. Good luck!', () => this.api.startWork(this.sceneId()));

  protected edit(entry: TimeEntry): void {
    this.editingId.set(entry.id);
    this.timeDraft = { workDate: entry.workDate, hours: entry.hours, description: entry.description };
  }

  protected resetTime(): void {
    this.editingId.set(null);
    this.timeDraft = { workDate: today(), hours: 1, description: '' };
  }

  protected saveTime = () =>
    this.run('Time saved.', async () => {
      const input = { ...this.timeDraft, description: this.timeDraft.description.trim() };
      const id = this.editingId();
      await (id ? this.api.editTimeEntry(this.sceneId(), id, input) : this.api.addTimeEntry(this.sceneId(), input));
      this.resetTime();
    });

  protected async upload(event: Event): Promise<void> {
    const input = event.target as HTMLInputElement;
    const file = input.files?.[0];
    const scene = this.scene();
    if (!file || !scene) return;

    await this.run('The render was sent for internal review.', () => this.api.uploadRender(scene.orderId, scene.id, file));
    input.value = '';
  }

  private async run(success: string, action: () => Promise<unknown>): Promise<void> {
    this.busy.set(true);
    this.error.set('');
    this.message.set('');
    try {
      await action();
      this.message.set(success);
      await this.load(this.sceneId());
    } catch (error) {
      this.error.set(errorMessage(error));
    } finally {
      this.busy.set(false);
    }
  }
}

function today(): string {
  return new Date().toISOString().slice(0, 10);
}

function notFoundAsNull(error: unknown): null {
  if (error instanceof HttpErrorResponse && error.status === 404) return null;
  throw error;
}

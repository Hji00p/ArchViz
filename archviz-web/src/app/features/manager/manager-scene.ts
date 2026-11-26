import { DatePipe, DecimalPipe } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import { Component, computed, effect, inject, input, numberAttribute, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { ApiService } from '../../core/api.service';
import { errorMessage } from '../../core/errors';
import { Render, Revision, SavedPrediction, Scene, SceneAssessment, SceneTimeSummary, UserSummary } from '../../core/models';
import { Chat } from '../../shared/chat';
import { RenderGallery } from '../../shared/render-gallery';
import { StatusBadge } from '../../shared/status-badge';

/**
 * The manager's work card of one scene, top to bottom in the order of the workflow:
 * requirements and visualizer → estimate and plan → time → renders and review → revisions → closing.
 */
@Component({
  selector: 'app-manager-scene',
  imports: [FormsModule, RouterLink, DatePipe, DecimalPipe, Chat, RenderGallery, StatusBadge],
  template: `
    <div class="page stack">
      <a [routerLink]="['/manager/orders', orderId()]" class="small">← Order</a>
      @if (error()) { <div class="alert error" role="alert">{{ error() }}</div> }
      @if (message()) { <div class="alert success">{{ message() }}</div> }

      @if (scene(); as scene) {
        <div class="page-header">
          <div>
            <h1>{{ scene.name }}</h1>
            <app-status [status]="scene.status" />
          </div>
          @if (scene.status === 'ClientAccepted') {
            <button (click)="closeScene()" [disabled]="busy()">Close scene</button>
          }
        </div>

        <div class="grid-2">
          <div class="card stack">
            <h2>Requirements</h2>
            <p class="muted small">Each save creates a new version. The visualizer always assesses the latest one.</p>
            <textarea [(ngModel)]="requirements" rows="6" maxlength="10000"
              placeholder="Style, materials, number of views, camera angles…" [disabled]="finished()"></textarea>
            <div><button (click)="saveRequirements()" [disabled]="busy() || finished() || !requirements.trim()">Save new version</button></div>
          </div>

          <div class="card stack">
            <h2>Visualizer</h2>
            <label>
              Visualizer
              <select [(ngModel)]="visualizerId" [disabled]="finished()">
                <option value="">Choose…</option>
                @for (visualizer of visualizers(); track visualizer.id) {
                  <option [value]="visualizer.id">{{ visualizer.email }}</option>
                }
              </select>
            </label>
            <div class="row">
              <button (click)="assign()" [disabled]="busy() || finished() || !visualizerId">Assign</button>
            </div>
            <label>Reason for replacing the current visualizer <input [(ngModel)]="reassignReason" maxlength="2000" [disabled]="finished()" /></label>
            <div><button class="secondary" (click)="reassign()" [disabled]="busy() || finished() || !visualizerId || !reassignReason.trim()">Replace visualizer</button></div>
            <p class="muted small">Replacing keeps the previous visualizer's time and renders in history.</p>
          </div>
        </div>

        <div class="card stack">
          <h2>Estimate and plan</h2>
          @if (assessment(); as a) {
            <table>
              <tbody>
                <tr><th>Requirements version</th><td>v{{ a.versionNumber }}</td><th>Views</th><td>{{ a.viewsCount }}</td></tr>
                <tr><th>Modeling</th><td>{{ a.modelingComplexity }} / 5</td><th>Custom modeling</th><td>{{ a.customModelingRatio * 100 | number: '1.0-0' }}%</td></tr>
                <tr><th>Materials</th><td>{{ a.materialsComplexity }} / 5</td><th>Lighting</th><td>{{ a.lightingComplexity }} / 5</td></tr>
                <tr><th>Post-processing</th><td>{{ a.postProcessingComplexity }} / 5</td><th></th><td></td></tr>
              </tbody>
            </table>

            @if (prediction(); as p) {
              <div class="alert info">
                ML prediction: <strong>{{ p.predictedHours | number: '1.0-2' }} h</strong>
                <span class="muted small">(model {{ p.modelVersion }})</span>
              </div>
            }

            @if (scene.status === 'AwaitingPlanApproval') {
              @if (!prediction()) {
                <div><button (click)="predict()" [disabled]="busy()">Get ML prediction</button></div>
              } @else {
                <div class="form-inline">
                  <label>Approved hours <input type="number" min="0.5" step="0.5" [(ngModel)]="approvedHours" /></label>
                  <label>
                    Reason {{ approvedHours !== prediction()!.predictedHours ? '(required, hours differ)' : '(optional)' }}
                    <input [(ngModel)]="adjustmentReason" maxlength="2000" />
                  </label>
                  <button (click)="approve()" [disabled]="busy() || !(approvedHours > 0)">Approve plan</button>
                </div>
              }
            }
          } @else {
            <p class="empty">The visualizer has not assessed the current requirements yet.</p>
          }
        </div>

        @if (time(); as t) {
          <div class="card stack">
            <div class="row">
              <h2>Time</h2>
              <span class="spacer"></span>
              <span>
                Plan {{ t.approvedHours ?? '—' }} h · Fact <strong>{{ t.actualHours | number: '1.0-2' }} h</strong>
              </span>
              @if (t.isOverPlan) { <span class="badge danger">Over plan</span> }
            </div>
            <table>
              <thead><tr><th>Date</th><th>Description</th><th class="num">Hours</th></tr></thead>
              <tbody>
                @for (entry of t.entries; track entry.id) {
                  <tr><td>{{ entry.workDate }}</td><td>{{ entry.description }}</td><td class="num">{{ entry.hours }}</td></tr>
                } @empty {
                  <tr><td colspan="3" class="empty">No time recorded.</td></tr>
                }
              </tbody>
            </table>
          </div>
        }

        <div class="card stack">
          <h2>Renders</h2>
          <app-render-gallery [orderId]="orderId()" [sceneId]="sceneId()" [renders]="renders()"
            [selectedId]="selected()?.id ?? null" (select)="selected.set($event)" />
          @if (selected()?.status === 'InternalReview' && scene.status === 'InternalReview') {
            <div class="card stack">
              <h3>Review v{{ selected()!.versionNumber }}</h3>
              <div><button (click)="publish()" [disabled]="busy()">Publish to the client</button></div>
              <label>Or return to the visualizer with a comment <textarea [(ngModel)]="internalComment" rows="2" maxlength="2000"></textarea></label>
              <div><button class="secondary" (click)="returnToVisualizer()" [disabled]="busy() || !internalComment.trim()">Request changes</button></div>
            </div>
          }
        </div>

        <div class="card stack">
          <h2>Change requests</h2>
          <table>
            <thead><tr><th>From</th><th>Comment</th><th>Classification</th><th>Fixed in</th></tr></thead>
            <tbody>
              @for (revision of revisions(); track revision.id) {
                <tr>
                  <td>{{ revision.isInternal ? 'Manager' : 'Client' }}<div class="muted small">{{ revision.createdAt | date: 'short' }}</div></td>
                  <td class="pre">{{ revision.comment }}</td>
                  <td>
                    @if (revision.classification) {
                      {{ revision.classification === 'ScopeChange' ? 'Scope change' : 'Correction' }}
                      <div class="muted small">{{ revision.classificationReason }}</div>
                    } @else if (!revision.isInternal) {
                      <button class="link" (click)="classifying.set(revision)">Classify</button>
                    }
                  </td>
                  <td>{{ revision.resolvedByRenderVersionId ? 'render #' + revision.resolvedByRenderVersionId : '' }}</td>
                </tr>
              } @empty {
                <tr><td colspan="4" class="empty">No change requests.</td></tr>
              }
            </tbody>
          </table>

          @if (classifying(); as revision) {
            <div class="card form">
              <h3>Classify the client request</h3>
              <p class="pre muted">{{ revision.comment }}</p>
              <label>
                Type
                <select [(ngModel)]="classification">
                  <option value="Correction">Correction: fix within the agreed scope</option>
                  <option value="ScopeChange">Scope change: new requirements and a new estimate</option>
                </select>
              </label>
              <label>Explanation <input [(ngModel)]="classificationReason" maxlength="2000" /></label>
              @if (classification === 'ScopeChange') {
                <label>Updated requirements <textarea [(ngModel)]="scopeRequirements" rows="4" maxlength="10000"></textarea></label>
              }
              <div class="row">
                <button (click)="classify(revision)" [disabled]="busy() || !classificationReason.trim() || (classification === 'ScopeChange' && !scopeRequirements.trim())">Save</button>
                <button class="secondary" (click)="classifying.set(null)">Cancel</button>
              </div>
            </div>
          }
        </div>

        <app-chat [orderId]="orderId()" [sceneId]="sceneId()" title="Chat with the visualizer" [readOnly]="finished()" />

        @if (!finished()) {
          <div class="card stack">
            <h2>Cancel the scene</h2>
            <p class="muted small">The scene stops; its history stays. The order can be completed without it.</p>
            <div class="form-inline">
              <label>Reason <input [(ngModel)]="cancelReason" maxlength="2000" /></label>
              <button class="danger" (click)="cancelScene()" [disabled]="busy() || !cancelReason.trim()">Cancel scene</button>
            </div>
          </div>
        }
      }
    </div>
  `,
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
  protected readonly error = signal('');
  protected readonly message = signal('');
  protected readonly busy = signal(false);

  protected requirements = '';
  protected visualizerId = '';
  protected reassignReason = '';
  protected approvedHours = 0;
  protected adjustmentReason = '';
  protected internalComment = '';
  protected classification: 'Correction' | 'ScopeChange' = 'Correction';
  protected classificationReason = '';
  protected scopeRequirements = '';
  protected cancelReason = '';

  protected readonly prediction = computed(() => this.savedPrediction() ?? this.assessment()?.prediction ?? null);
  protected readonly finished = computed(() => ['Closed', 'Cancelled'].includes(this.scene()?.status ?? ''));

  constructor() {
    effect(() => void this.load(this.orderId(), this.sceneId()));
  }

  private async load(orderId: number, sceneId: number): Promise<void> {
    try {
      const scenes = await this.api.orderScenes(orderId);
      this.scene.set(scenes.find((scene) => scene.id === sceneId) ?? null);
      if (!this.scene()) {
        this.error.set('Scene not found.');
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
      this.error.set(errorMessage(error));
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
      await this.api.reassignVisualizer(this.orderId(), this.sceneId(), this.visualizerId, this.reassignReason.trim());
      this.reassignReason = '';
    });

  protected async predict(): Promise<void> {
    this.busy.set(true);
    this.error.set('');
    try {
      const prediction = await this.api.savePrediction(this.orderId(), this.sceneId());
      this.savedPrediction.set(prediction);
      this.approvedHours = prediction.predictedHours;
    } catch (error) {
      this.error.set(errorMessage(error));
    } finally {
      this.busy.set(false);
    }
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

  protected returnToVisualizer = () =>
    this.run('The render was returned to the visualizer.', async () => {
      await this.api.requestInternalChanges(this.orderId(), this.sceneId(), this.selected()!.id, this.internalComment.trim());
      this.internalComment = '';
    });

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

  private async run(success: string, action: () => Promise<unknown>): Promise<void> {
    this.busy.set(true);
    this.error.set('');
    this.message.set('');
    try {
      await action();
      this.message.set(success);
      await this.load(this.orderId(), this.sceneId());
    } catch (error) {
      this.error.set(errorMessage(error));
    } finally {
      this.busy.set(false);
    }
  }
}

/** Some reads answer 404 when there is simply nothing yet (no assessment, no plan). */
function notFoundAsNull(error: unknown): null {
  if (error instanceof HttpErrorResponse && error.status === 404) return null;
  throw error;
}

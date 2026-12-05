import { Component, computed, inject, OnInit, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { ApiService } from '../../../core/api.service';
import { errorMessage } from '../../../core/errors';
import { Scene, SceneStatus } from '../../../core/models';
import { EmptyState } from '../../../shared/ui/empty-state';
import { Icon } from '../../../shared/ui/icon';
import { SkeletonRows } from '../../../shared/ui/skeleton-rows';
import { StatusBadge } from '../../../shared/ui/status-badge';

/** The columns of the board: scenes grouped by what they wait for, the ones to act on first. */
const COLUMNS: { title: string; hint: string; statuses: SceneStatus[]; mine: boolean }[] = [
  { title: 'To assess', hint: 'Estimate the work', statuses: ['AwaitingAssessment'], mine: true },
  { title: 'Ready to start', hint: 'The plan is approved', statuses: ['Ready'], mine: true },
  { title: 'In progress', hint: 'Log time, upload versions', statuses: ['InProgress'], mine: true },
  {
    title: 'Waiting',
    hint: 'With the manager or client',
    statuses: ['AwaitingPlanApproval', 'InternalReview', 'ClientReview', 'ClientAccepted'],
    mine: false,
  },
  { title: 'Done', hint: 'Closed or cancelled', statuses: ['Closed', 'Cancelled'], mine: false },
];

/** Scenes where the current user is the active visualizer, as a board by stage. */
@Component({
  selector: 'app-my-scenes',
  imports: [RouterLink, EmptyState, Icon, SkeletonRows, StatusBadge],
  templateUrl: './my-scenes.html',
  styleUrl: './my-scenes.css',
})
export class MyScenesPage implements OnInit {
  private readonly api = inject(ApiService);

  protected readonly scenes = signal<Scene[]>([]);
  protected readonly loaded = signal(false);
  protected readonly error = signal('');

  protected readonly columns = computed(() =>
    COLUMNS.map((column) => ({
      ...column,
      scenes: this.scenes().filter((scene) => column.statuses.includes(scene.status)),
    })),
  );
  protected readonly todo = computed(() =>
    this.columns()
      .filter((c) => c.mine)
      .reduce((sum, c) => sum + c.scenes.length, 0),
  );

  ngOnInit(): void {
    void this.load();
  }

  async load(): Promise<void> {
    try {
      this.scenes.set(await this.api.myScenes());
    } catch (error) {
      this.error.set(errorMessage(error));
    } finally {
      this.loaded.set(true);
    }
  }
}

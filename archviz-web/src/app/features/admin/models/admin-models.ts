import { DatePipe, DecimalPipe } from '@angular/common';
import { Component, inject, OnInit, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ApiService } from '../../../core/api.service';
import { errorMessage } from '../../../core/errors';
import { ModelVersion } from '../../../core/models';

/** ML model versions: one is active and makes new predictions. */
@Component({
  selector: 'app-admin-models',
  imports: [FormsModule, DatePipe, DecimalPipe],
  templateUrl: './admin-models.html',
})
export class AdminModelsPage implements OnInit {
  private readonly api = inject(ApiService);

  protected readonly models = signal<ModelVersion[]>([]);
  protected readonly error = signal('');
  protected readonly busy = signal(false);
  protected draft = {
    version: '',
    trainedAt: new Date().toISOString().slice(0, 10),
    mae: 0,
    rmse: 0,
    modelPath: 'Models/ArchVizHoursModel.zip',
  };

  ngOnInit(): void {
    void this.load();
  }

  async load(): Promise<void> {
    try {
      this.models.set(await this.api.modelVersions());
    } catch (error) {
      this.error.set(errorMessage(error));
    }
  }

  protected activate = (model: ModelVersion) => this.run(() => this.api.activateModel(model.id));

  protected register = () =>
    this.run(async () => {
      await this.api.registerModel({
        ...this.draft,
        version: this.draft.version.trim(),
        trainedAt: new Date(this.draft.trainedAt).toISOString(),
      });
      this.draft.version = '';
    });

  private async run(action: () => Promise<unknown>): Promise<void> {
    this.busy.set(true);
    this.error.set('');
    try {
      await action();
      await this.load();
    } catch (error) {
      this.error.set(errorMessage(error));
    } finally {
      this.busy.set(false);
    }
  }
}

import { DatePipe } from '@angular/common';
import { Component, effect, inject, input, signal } from '@angular/core';
import { ApiService, saveBlob } from '../core/api.service';
import { errorMessage } from '../core/errors';
import { Attachment } from '../core/models';

/** Order materials: list and download for everyone with access, upload for the client. */
@Component({
  selector: 'app-attachments',
  imports: [DatePipe],
  template: `
    <div class="card stack">
      <h2>Materials</h2>
      @if (error()) { <div class="alert error">{{ error() }}</div> }

      <ul class="list">
        @for (file of files(); track file.id) {
          <li>
            <span>
              {{ file.fileName }}
              <span class="muted small">· {{ size(file.sizeBytes) }} · {{ file.uploadedAt | date: 'short' }}</span>
            </span>
            <button class="secondary" (click)="download(file)">Download</button>
          </li>
        } @empty {
          <li class="empty">No materials yet.</li>
        }
      </ul>

      @if (canUpload()) {
        <label>
          Add a file (references, drawings, 3D files, up to 500 MB)
          <input type="file" (change)="upload($event)" [disabled]="uploading()" />
        </label>
        @if (uploading()) { <span class="muted small">Uploading…</span> }
      }
    </div>
  `,
})
export class Attachments {
  private readonly api = inject(ApiService);

  readonly orderId = input.required<number>();
  readonly canUpload = input(false);

  protected readonly files = signal<Attachment[]>([]);
  protected readonly error = signal('');
  protected readonly uploading = signal(false);

  constructor() {
    effect(() => void this.load(this.orderId()));
  }

  private async load(orderId: number): Promise<void> {
    try {
      this.files.set(await this.api.attachments(orderId));
    } catch (error) {
      this.error.set(errorMessage(error));
    }
  }

  protected async upload(event: Event): Promise<void> {
    const input = event.target as HTMLInputElement;
    const file = input.files?.[0];
    if (!file) return;

    this.uploading.set(true);
    this.error.set('');
    try {
      await this.api.uploadAttachment(this.orderId(), file);
      await this.load(this.orderId());
    } catch (error) {
      this.error.set(errorMessage(error));
    } finally {
      this.uploading.set(false);
      input.value = '';
    }
  }

  /** 830 B, 12.4 KB, 3.1 MB. */
  protected size(bytes: number): string {
    if (bytes < 1024) return `${bytes} B`;
    if (bytes < 1024 * 1024) return `${(bytes / 1024).toFixed(1)} KB`;
    return `${(bytes / 1024 / 1024).toFixed(1)} MB`;
  }

  protected async download(file: Attachment): Promise<void> {
    try {
      saveBlob(await this.api.attachmentFile(this.orderId(), file.id), file.fileName);
    } catch (error) {
      this.error.set(errorMessage(error));
    }
  }
}

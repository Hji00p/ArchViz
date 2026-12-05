import { DatePipe } from '@angular/common';
import { Component, effect, inject, input, signal } from '@angular/core';
import { ApiService, saveBlob } from '../../core/api.service';
import { errorMessage } from '../../core/errors';
import { fileExtension, fileKind, fileSize } from '../../core/format';
import { Attachment } from '../../core/models';
import { FileDrop } from '../file-drop/file-drop';
import { Icon } from '../ui/icon';

/** Order materials: list and download for everyone with access, upload for the client. */
@Component({
  selector: 'app-attachments',
  imports: [DatePipe, FileDrop, Icon],
  templateUrl: './attachments.html',
  styleUrl: './attachments.css',
})
export class Attachments {
  private readonly api = inject(ApiService);

  readonly orderId = input.required<number>();
  readonly canUpload = input(false);

  protected readonly files = signal<Attachment[]>([]);
  protected readonly error = signal('');
  protected readonly uploading = signal(false);
  protected readonly ext = fileExtension;
  protected readonly kind = fileKind;
  protected readonly size = fileSize;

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

  protected async upload(file: File): Promise<void> {
    this.uploading.set(true);
    this.error.set('');
    try {
      await this.api.uploadAttachment(this.orderId(), file);
      await this.load(this.orderId());
    } catch (error) {
      this.error.set(errorMessage(error));
    } finally {
      this.uploading.set(false);
    }
  }

  protected async download(file: Attachment): Promise<void> {
    try {
      saveBlob(await this.api.attachmentFile(this.orderId(), file.id), file.fileName);
    } catch (error) {
      this.error.set(errorMessage(error));
    }
  }
}

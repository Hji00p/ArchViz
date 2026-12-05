import { Component, HostListener, inject, output, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router } from '@angular/router';
import { ApiService } from '../../../core/api.service';
import { errorMessage } from '../../../core/errors';
import { Icon } from '../../../shared/ui/icon';

/** Lines a good brief covers; each chip adds one to the description. */
const BRIEF_PROMPTS = [
  { label: 'Rooms', line: 'Rooms: ' },
  { label: 'Style', line: 'Style and materials: ' },
  { label: 'Views', line: 'Views (number and angles): ' },
  { label: 'Deadline', line: 'Deadline: ' },
  { label: 'Format', line: 'Image size and format: ' },
];

/** The side panel where a client writes a new order; on submit it opens the new order's page. */
@Component({
  selector: 'app-new-order-sheet',
  imports: [FormsModule, Icon],
  templateUrl: './new-order-sheet.html',
  styleUrl: './new-order-sheet.css',
})
export class NewOrderSheet {
  private readonly api = inject(ApiService);
  private readonly router = inject(Router);

  readonly closed = output<void>();

  protected readonly prompts = BRIEF_PROMPTS;
  protected readonly error = signal('');
  protected readonly busy = signal(false);
  protected title = '';
  protected description = '';

  @HostListener('document:keydown.escape')
  protected close(): void {
    this.closed.emit();
  }

  protected isUsed(line: string): boolean {
    return this.description.includes(line.trim());
  }

  protected addLine(line: string): void {
    if (this.isUsed(line)) return;
    const current = this.description.trimEnd();
    this.description = current ? `${current}\n${line}` : line;
  }

  protected async submit(): Promise<void> {
    this.busy.set(true);
    this.error.set('');
    try {
      const created = await this.api.submitOrder(this.title.trim(), this.description.trim());
      await this.router.navigate(['/client/orders', created.id]);
    } catch (error) {
      this.error.set(errorMessage(error));
    } finally {
      this.busy.set(false);
    }
  }
}

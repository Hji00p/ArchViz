import { Component, ElementRef, input, output, signal, viewChild } from '@angular/core';
import { Icon } from '../ui/icon';

/**
 * A drop zone for one file: drag a file onto it, or click (or press Enter) to browse. Replaces the
 * browser's own file input, whose button and text follow the system language and cannot be styled.
 */
@Component({
  selector: 'app-file-drop',
  imports: [Icon],
  templateUrl: './file-drop.html',
  styleUrl: './file-drop.css',
})
export class FileDrop {
  readonly label = input('Add a file');
  readonly hint = input('');
  readonly accept = input('');
  readonly disabled = input(false);
  readonly busy = input(false);
  readonly picked = output<File>();

  protected readonly over = signal(false);
  protected readonly fileName = signal('');
  private readonly picker = viewChild.required<ElementRef<HTMLInputElement>>('picker');

  protected browse(): void {
    if (this.disabled() || this.busy()) return;
    this.picker().nativeElement.click();
  }

  protected onPick(event: Event): void {
    const input = event.target as HTMLInputElement;
    const file = input.files?.[0];
    input.value = '';
    if (file) this.emit(file);
  }

  protected onDragOver(event: DragEvent): void {
    event.preventDefault();
    if (!this.disabled() && !this.busy()) this.over.set(true);
  }

  protected onDrop(event: DragEvent): void {
    event.preventDefault();
    this.over.set(false);
    const file = event.dataTransfer?.files?.[0];
    if (file && !this.disabled() && !this.busy()) this.emit(file);
  }

  private emit(file: File): void {
    this.fileName.set(file.name);
    this.picked.emit(file);
  }
}

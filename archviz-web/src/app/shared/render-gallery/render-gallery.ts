import { DatePipe } from '@angular/common';
import {
  Component,
  computed,
  effect,
  ElementRef,
  HostListener,
  inject,
  input,
  OnDestroy,
  output,
  signal,
  viewChild,
} from '@angular/core';
import { ApiService, saveBlob } from '../../core/api.service';
import { errorMessage } from '../../core/errors';
import { Render } from '../../core/models';
import { EmptyState } from '../ui/empty-state';
import { StatusBadge } from '../ui/status-badge';
import { Icon } from '../ui/icon';

/**
 * Render versions of a scene, shown the way review tools show them: one large viewer with the
 * selected version, a strip of all versions under it, and a full-screen view (arrows switch versions).
 * The files need the access token, so they are downloaded with HttpClient and shown through object URLs.
 */
@Component({
  selector: 'app-render-gallery',
  imports: [DatePipe, EmptyState, Icon, StatusBadge],
  templateUrl: './render-gallery.html',
  styleUrl: './render-gallery.css',
})
export class RenderGallery implements OnDestroy {
  private readonly api = inject(ApiService);

  readonly orderId = input.required<number>();
  readonly sceneId = input.required<number>();
  readonly renders = input.required<Render[]>();
  /** The version the page works with; without it the gallery keeps its own choice, the latest by default. */
  readonly selectedId = input<number | null>(null);
  readonly select = output<Render>();

  protected readonly previews = signal<Record<number, string>>({});
  protected readonly error = signal('');
  protected readonly full = signal(false);
  protected readonly failed = signal<Record<number, boolean>>({});
  private readonly picked = signal<number | null>(null);
  /** A native dialog opens in the top layer, above the sticky header and outside any transformed parent. */
  private readonly lightbox = viewChild<ElementRef<HTMLDialogElement>>('lightbox');

  protected readonly current = computed(() => {
    const renders = this.renders();
    const id = this.selectedId() ?? this.picked();
    return renders.find((render) => render.id === id) ?? renders.at(-1) ?? null;
  });
  protected readonly index = computed(() =>
    this.renders().findIndex((render) => render.id === this.current()?.id),
  );

  constructor() {
    effect(() => {
      const dialog = this.lightbox()?.nativeElement;
      if (dialog && !dialog.open) dialog.showModal();
    });
    effect(() => {
      for (const render of this.renders()) {
        if (this.previewable(render)) void this.preview(render);
      }
    });
  }

  ngOnDestroy(): void {
    Object.values(this.previews()).forEach((url) => URL.revokeObjectURL(url));
  }

  @HostListener('document:keydown', ['$event'])
  protected onKey(event: KeyboardEvent): void {
    if (!this.full()) return;
    if (event.key === 'Escape') this.full.set(false);
    if (event.key === 'ArrowLeft') this.step(-1);
    if (event.key === 'ArrowRight') this.step(1);
  }

  protected previewable(render: Render): boolean {
    return (
      render.contentType.startsWith('image/') &&
      render.contentType !== 'image/tiff' &&
      render.contentType !== 'image/x-exr'
    );
  }

  protected choose(render: Render): void {
    this.picked.set(render.id);
    this.select.emit(render);
  }

  protected step(delta: number): void {
    const next = this.renders()[this.index() + delta];
    if (next) this.choose(next);
  }

  protected async download(render: Render): Promise<void> {
    try {
      saveBlob(
        await this.api.renderFile(this.orderId(), this.sceneId(), render.id),
        render.fileName,
      );
    } catch (error) {
      this.error.set(errorMessage(error));
    }
  }

  private async preview(render: Render): Promise<void> {
    if (this.previews()[render.id]) return;
    try {
      const blob = await this.api.renderFile(this.orderId(), this.sceneId(), render.id);
      this.previews.update((current) => ({ ...current, [render.id]: URL.createObjectURL(blob) }));
    } catch {
      // The viewer says there is no preview; the file can still be downloaded.
      this.failed.update((current) => ({ ...current, [render.id]: true }));
    }
  }
}

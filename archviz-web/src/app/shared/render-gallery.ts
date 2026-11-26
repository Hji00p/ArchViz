import { DatePipe } from '@angular/common';
import { Component, effect, inject, input, OnDestroy, output, signal } from '@angular/core';
import { ApiService, saveBlob } from '../core/api.service';
import { errorMessage } from '../core/errors';
import { Render } from '../core/models';
import { StatusBadge } from './status-badge';

/**
 * Render versions of a scene with image previews. The files need the access token,
 * so they are downloaded with HttpClient and shown through object URLs.
 * Clicking a card selects it; the parent page shows the actions for the selected render.
 */
@Component({
  selector: 'app-render-gallery',
  imports: [DatePipe, StatusBadge],
  template: `
    @if (error()) { <div class="alert error">{{ error() }}</div> }
    <div class="gallery">
      @for (render of renders(); track render.id) {
        <figure class="card" [class.selected]="render.id === selectedId()" (click)="select.emit(render)">
          @if (previews()[render.id]; as url) {
            <img [src]="url" [alt]="'Render version ' + render.versionNumber" />
          } @else {
            <div class="placeholder muted small">{{ render.contentType }}</div>
          }
          <figcaption class="stack">
            <div class="row">
              <strong>v{{ render.versionNumber }}</strong>
              <app-status [status]="render.status" />
            </div>
            <span class="muted small">{{ render.uploadedAt | date: 'short' }}</span>
            <button class="link small" (click)="download(render); $event.stopPropagation()">Download</button>
          </figcaption>
        </figure>
      } @empty {
        <p class="empty">No renders yet.</p>
      }
    </div>
  `,
  styles: `
    .gallery { display: grid; gap: .75rem; grid-template-columns: repeat(auto-fill, minmax(200px, 1fr)); }
    figure { margin: 0; padding: .5rem; cursor: pointer; }
    figure.selected { outline: 2px solid var(--accent); }
    img, .placeholder { width: 100%; aspect-ratio: 4 / 3; object-fit: cover; border-radius: 6px; background: var(--surface-muted); display: grid; place-items: center; }
    figcaption { gap: .2rem; margin-top: .4rem; }
  `,
})
export class RenderGallery implements OnDestroy {
  private readonly api = inject(ApiService);

  readonly orderId = input.required<number>();
  readonly sceneId = input.required<number>();
  readonly renders = input.required<Render[]>();
  readonly selectedId = input<number | null>(null);
  readonly select = output<Render>();

  protected readonly previews = signal<Record<number, string>>({});
  protected readonly error = signal('');

  constructor() {
    effect(() => {
      for (const render of this.renders()) {
        if (render.contentType.startsWith('image/') && render.contentType !== 'image/tiff' && render.contentType !== 'image/x-exr') {
          void this.preview(render);
        }
      }
    });
  }

  ngOnDestroy(): void {
    Object.values(this.previews()).forEach((url) => URL.revokeObjectURL(url));
  }

  protected async download(render: Render): Promise<void> {
    try {
      saveBlob(await this.api.renderFile(this.orderId(), this.sceneId(), render.id), render.fileName);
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
      // The card shows the content type instead of a preview.
    }
  }
}

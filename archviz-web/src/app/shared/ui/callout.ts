import { Component, computed, input } from '@angular/core';
import { Icon, IconName } from './icon';

export type CalloutTone = 'info' | 'success' | 'danger';

const TONE_ICONS: Record<CalloutTone, IconName> = {
  info: 'clock',
  success: 'check',
  danger: 'alert',
};

/** The one thing the reader should know or do next; an action button can be projected into it. */
@Component({
  selector: 'app-callout',
  imports: [Icon],
  template: `
    <div class="callout" [class]="tone()">
      <span class="ico"><app-icon [name]="icon()" [size]="20" /></span>
      <div>
        <strong>{{ title() }}</strong>
        @if (text()) {
          <p>{{ text() }}</p>
        }
      </div>
      <ng-content />
    </div>
  `,
  styles: `
    :host {
      display: block;
    }
    .callout {
      --tone: var(--accent);
      --tone-soft: var(--accent-soft);
      display: grid;
      grid-template-columns: auto minmax(0, 1fr) auto;
      gap: 0.9rem 1rem;
      align-items: center;
      padding: 1rem 1.2rem;
      border-radius: var(--radius);
      border: 1px solid color-mix(in srgb, var(--tone) 35%, var(--border));
      background: linear-gradient(120deg, var(--tone-soft), transparent 70%), var(--surface);
      animation: rise 0.6s var(--ease) both;
    }
    .callout.success {
      --tone: var(--success);
      --tone-soft: var(--success-soft);
    }
    .callout.danger {
      --tone: var(--danger);
      --tone-soft: var(--danger-soft);
    }
    .ico {
      width: 40px;
      height: 40px;
      display: grid;
      place-items: center;
      border-radius: 50%;
      background: var(--tone-soft);
      color: var(--tone);
    }
    strong {
      display: block;
      margin-bottom: 0.1rem;
    }
    p {
      margin: 0;
      color: var(--text-muted);
      font-size: 0.9rem;
    }
    @media (max-width: 560px) {
      .callout {
        grid-template-columns: auto minmax(0, 1fr);
      }
      .callout > :nth-child(n + 3) {
        grid-column: 1 / -1;
        justify-content: center;
      }
    }
  `,
})
export class Callout {
  readonly tone = input<CalloutTone>('info');
  readonly title = input.required<string>();
  readonly text = input('');

  protected readonly icon = computed(() => TONE_ICONS[this.tone()]);
}

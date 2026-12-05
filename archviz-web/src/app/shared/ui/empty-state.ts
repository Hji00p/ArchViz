import { Component, input } from '@angular/core';
import { Icon, IconName } from './icon';

/** An empty list that says what will appear here and offers the action that fills it. */
@Component({
  selector: 'app-empty',
  imports: [Icon],
  template: `
    <div class="empty-state">
      <span class="ico"><app-icon [name]="icon()" [size]="26" /></span>
      <strong>{{ title() }}</strong>
      @if (text()) {
        <p>{{ text() }}</p>
      }
      <ng-content />
    </div>
  `,
  styles: `
    .empty-state {
      display: grid;
      justify-items: center;
      text-align: center;
      gap: 0.35rem;
      padding: 2.5rem 1rem;
      animation: rise 0.5s var(--ease) both;
    }
    .ico {
      width: 56px;
      height: 56px;
      border-radius: 50%;
      display: grid;
      place-items: center;
      background: var(--accent-soft);
      color: var(--accent);
      margin-bottom: 0.5rem;
    }
    strong {
      font-size: 1.05rem;
    }
    p {
      margin: 0 0 0.6rem;
      color: var(--text-muted);
      max-width: 34rem;
      font-size: 0.92rem;
    }
  `,
})
export class EmptyState {
  readonly title = input.required<string>();
  readonly text = input('');
  readonly icon = input<IconName>('home');
}

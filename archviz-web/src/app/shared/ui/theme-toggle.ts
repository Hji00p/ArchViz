import { Component, inject } from '@angular/core';
import { ThemeService } from '../../core/theme.service';
import { Icon } from './icon';

/** A round button that switches between the dark and the light theme. */
@Component({
  selector: 'app-theme-toggle',
  imports: [Icon],
  template: `
    <button
      type="button"
      class="theme-toggle"
      [attr.aria-label]="
        theme.theme() === 'dark' ? 'Switch to the light theme' : 'Switch to the dark theme'
      "
      [attr.aria-pressed]="theme.theme() === 'light'"
      (click)="theme.toggleFrom($event)"
    >
      @if (theme.theme() === 'dark') {
        <app-icon name="sun" />
      } @else {
        <app-icon name="moon" />
      }
    </button>
  `,
  styles: `
    :host {
      display: inline-flex;
    }
    .theme-toggle {
      display: grid;
      place-items: center;
      width: 40px;
      height: 40px;
      padding: 0;
      border-radius: 50%;
      border: 1px solid var(--border);
      background: var(--surface);
      color: var(--text);
    }
    .theme-toggle:hover:not(:disabled) {
      border-color: var(--text-muted);
      filter: none;
    }
    app-icon {
      transition: transform 0.6s var(--ease);
    }
    .theme-toggle:hover app-icon {
      transform: rotate(-25deg);
    }
  `,
})
export class ThemeToggle {
  protected readonly theme = inject(ThemeService);
}

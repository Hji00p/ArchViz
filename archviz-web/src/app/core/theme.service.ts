import { DOCUMENT } from '@angular/common';
import { ApplicationRef, effect, inject, Injectable, signal } from '@angular/core';

export type Theme = 'dark' | 'light';

const THEME_KEY = 'planlight.theme';

/**
 * The colour theme of the whole app, the landing page included. Dark by default; the choice is kept
 * in localStorage and set on <html data-theme>, which styles.css reads.
 */
@Injectable({ providedIn: 'root' })
export class ThemeService {
  private readonly document = inject(DOCUMENT);
  private readonly appRef = inject(ApplicationRef);

  readonly theme = signal<Theme>(readTheme());

  constructor() {
    effect(() => {
      const root = this.document.documentElement;
      root.dataset['theme'] = this.theme();
      root.style.colorScheme = this.theme();
    });
  }

  /**
   * Switches the theme. Given the point that was clicked, the new theme opens as a circle from it
   * where the browser supports view transitions and the visitor has not asked for less motion.
   */
  toggle(origin?: { x: number; y: number }): void {
    const next: Theme = this.theme() === 'dark' ? 'light' : 'dark';
    const apply = () => {
      this.theme.set(next);
      try {
        localStorage.setItem(THEME_KEY, next);
      } catch {
        // storage can be off (private mode); the theme still switches for this visit
      }
    };

    const doc = this.document as Document & {
      startViewTransition?: (update: () => void) => { ready: Promise<void> };
    };
    const reduced = matchMedia('(prefers-reduced-motion: reduce)').matches;
    if (!origin || reduced || !doc.startViewTransition) {
      apply();
      return;
    }

    const { x, y } = origin;
    const radius = Math.hypot(Math.max(x, innerWidth - x), Math.max(y, innerHeight - y));
    const transition = doc.startViewTransition(() => {
      apply();
      this.appRef.tick(); // draw the new theme now, inside the transition's snapshot
    });
    transition.ready.then(() => {
      this.document.documentElement.animate(
        { clipPath: [`circle(0px at ${x}px ${y}px)`, `circle(${radius}px at ${x}px ${y}px)`] },
        {
          duration: 750,
          easing: 'cubic-bezier(0.22, 1, 0.36, 1)',
          pseudoElement: '::view-transition-new(root)',
        },
      );
    });
  }

  /** Toggles from a click, opening the new theme from the centre of the clicked element. */
  toggleFrom(event: MouseEvent): void {
    const rect = (event.currentTarget as HTMLElement).getBoundingClientRect();
    this.toggle({ x: rect.left + rect.width / 2, y: rect.top + rect.height / 2 });
  }
}

function readTheme(): Theme {
  try {
    const stored = localStorage.getItem(THEME_KEY) ?? localStorage.getItem('archviz.landing.theme');
    return stored === 'light' ? 'light' : 'dark';
  } catch {
    return 'dark';
  }
}

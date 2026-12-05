import { Component, computed, input } from '@angular/core';
import { RouterLink } from '@angular/router';
import { APP_NAME } from '../../../core/brand';
import { ThemeToggle } from '../../../shared/ui/theme-toggle';

const IMG = '/img/landing';

/**
 * The frame of every sign-in page: a render on one side (a banner on a phone), the form on the
 * other, with the way back to the site and the theme switch above it.
 */
@Component({
  selector: 'app-auth-layout',
  imports: [RouterLink, ThemeToggle],
  templateUrl: './auth-layout.html',
  styleUrl: './auth-layout.css',
})
export class AuthLayout {
  /** The photograph's file stem in public/img/landing. */
  readonly image = input('hero-house-dusk');

  protected readonly appName = APP_NAME;
  protected readonly year = new Date().getFullYear();
  /** The hero photograph comes in other widths than the rest. */
  private readonly widths = computed(() =>
    this.image() === 'hero-house-dusk' ? [1000, 2000] : [800, 1600],
  );
  protected readonly src = computed(() => `${IMG}/${this.image()}-${this.widths()[0]}.webp`);
  protected readonly srcset = computed(() =>
    this.widths()
      .map((w) => `${IMG}/${this.image()}-${w}.webp ${w}w`)
      .join(', '),
  );
}

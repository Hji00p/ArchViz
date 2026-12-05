import { Component, computed, DestroyRef, effect, inject, signal } from '@angular/core';
import { RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { AuthService } from '../../core/auth.service';
import { NotificationsService } from '../../core/notifications.service';
import { ThemeToggle } from '../../shared/ui/theme-toggle';
import { Icon } from '../../shared/ui/icon';

/** Layout of signed-in pages: navigation for each role the user has, notifications, sign-out. */
@Component({
  selector: 'app-shell',
  imports: [RouterOutlet, RouterLink, RouterLinkActive, Icon, ThemeToggle],
  templateUrl: './shell.html',
  styleUrl: './shell.css',
})
export class Shell {
  protected readonly auth = inject(AuthService);
  protected readonly notifications = inject(NotificationsService);
  protected readonly toast = this.notifications.latest;
  protected readonly scrolled = signal(false);
  protected readonly initial = computed(() => this.auth.user()?.email?.charAt(0) ?? '?');

  constructor() {
    // A real-time notification shows for a few seconds.
    let timer: ReturnType<typeof setTimeout> | undefined;
    effect(() => {
      if (this.toast()) {
        clearTimeout(timer);
        timer = setTimeout(() => this.toast.set(null), 6000);
      }
    });

    // The bar gets its bottom line once the page scrolls under it.
    const onScroll = () => this.scrolled.set(scrollY > 4);
    addEventListener('scroll', onScroll, { passive: true });
    inject(DestroyRef).onDestroy(() => removeEventListener('scroll', onScroll));

    // Roles may have changed since the last visit (for example, set by an admin).
    void this.auth.loadUser().catch(() => undefined);
  }
}

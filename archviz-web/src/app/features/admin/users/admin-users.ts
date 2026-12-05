import { Component, inject, OnInit, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ApiService } from '../../../core/api.service';
import { AuthService } from '../../../core/auth.service';
import { errorMessage } from '../../../core/errors';
import { Paged, Role, UserDetails } from '../../../core/models';
import { Pager } from '../../../shared/ui/pager';

const ALL_ROLES: Role[] = ['Admin', 'Manager', 'Visualizer', 'Client'];

/** Users, their roles, and blocking. New roles apply after the user signs in again or refreshes the token. */
@Component({
  selector: 'app-admin-users',
  imports: [FormsModule, Pager],
  templateUrl: './admin-users.html',
  styleUrl: './admin-users.css',
})
export class AdminUsersPage implements OnInit {
  private readonly api = inject(ApiService);
  private readonly auth = inject(AuthService);

  protected readonly roles = ALL_ROLES;
  protected readonly users = signal<Paged<UserDetails> | null>(null);
  protected readonly page = signal(1);
  protected readonly error = signal('');
  protected readonly message = signal('');
  protected readonly busy = signal(false);
  protected readonly myId = () => this.auth.user()?.userId;
  protected search = '';

  ngOnInit(): void {
    void this.load(1);
  }

  async load(page: number): Promise<void> {
    try {
      this.users.set(await this.api.adminUsers(this.search.trim(), page));
      this.page.set(page);
    } catch (error) {
      this.error.set(errorMessage(error));
    }
  }

  protected toggle(user: UserDetails, role: Role): Promise<void> {
    const roles = user.roles.includes(role)
      ? user.roles.filter((item) => item !== role)
      : [...user.roles, role];
    return this.run(`Roles of ${user.email} were updated.`, () =>
      this.api.setUserRoles(user.id, roles),
    );
  }

  protected lock(user: UserDetails): Promise<void> {
    // Blocking lasts 100 years; unblocking clears the end date.
    const until = user.isLockedOut
      ? null
      : new Date(Date.now() + 100 * 365 * 24 * 3600 * 1000).toISOString();
    return this.run(`${user.email} was ${user.isLockedOut ? 'unblocked' : 'blocked'}.`, () =>
      this.api.setUserLockout(user.id, until),
    );
  }

  private async run(success: string, action: () => Promise<unknown>): Promise<void> {
    this.busy.set(true);
    this.error.set('');
    this.message.set('');
    try {
      await action();
      this.message.set(success);
    } catch (error) {
      this.error.set(errorMessage(error));
    } finally {
      await this.load(this.page());
      this.busy.set(false);
    }
  }
}

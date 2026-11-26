import { DatePipe, DecimalPipe } from '@angular/common';
import { Component, inject, OnInit, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ApiService } from '../../core/api.service';
import { AuthService } from '../../core/auth.service';
import { errorMessage } from '../../core/errors';
import { AuditEntry, ModelVersion, Paged, Role, UserDetails } from '../../core/models';

const ALL_ROLES: Role[] = ['Admin', 'Manager', 'Visualizer', 'Client'];

/** Users, their roles, and blocking. New roles apply after the user signs in again or refreshes the token. */
@Component({
  selector: 'app-admin-users',
  imports: [FormsModule],
  template: `
    <div class="page stack">
      <div class="page-header">
        <h1>Users</h1>
        <form class="row" (ngSubmit)="load(1)">
          <input name="search" [(ngModel)]="search" placeholder="Search by email" aria-label="Search by email" />
          <button type="submit" class="secondary">Search</button>
        </form>
      </div>
      @if (error()) { <div class="alert error">{{ error() }}</div> }
      @if (message()) { <div class="alert success">{{ message() }}</div> }

      <div class="card">
        <table>
          <thead><tr><th>Email</th><th>Roles</th><th>State</th><th></th></tr></thead>
          <tbody>
            @for (user of users()?.items; track user.id) {
              <tr>
                <td>
                  {{ user.email }}
                  @if (!user.emailConfirmed) { <div class="muted small">email not confirmed</div> }
                </td>
                <td>
                  <div class="row">
                    @for (role of roles; track role) {
                      <label class="row small" style="font-weight: 400">
                        <input type="checkbox" [checked]="user.roles.includes(role)" (change)="toggle(user, role)"
                          [disabled]="busy() || (role === 'Admin' && user.id === myId())" />
                        {{ role }}
                      </label>
                    }
                  </div>
                </td>
                <td>
                  @if (user.isLockedOut) { <span class="badge danger">Blocked</span> }
                  @else { <span class="badge success">Active</span> }
                </td>
                <td class="num">
                  @if (user.id !== myId()) {
                    <button class="secondary" (click)="lock(user)" [disabled]="busy()">{{ user.isLockedOut ? 'Unblock' : 'Block' }}</button>
                  }
                </td>
              </tr>
            } @empty {
              <tr><td colspan="4" class="empty">No users found.</td></tr>
            }
          </tbody>
        </table>
        @if ((users()?.totalPages ?? 1) > 1) {
          <div class="row" style="margin-top: .75rem">
            <button class="secondary" [disabled]="page() <= 1" (click)="load(page() - 1)">Previous</button>
            <span class="muted small">Page {{ page() }} of {{ users()?.totalPages }}</span>
            <button class="secondary" [disabled]="page() >= (users()?.totalPages ?? 1)" (click)="load(page() + 1)">Next</button>
          </div>
        }
      </div>
    </div>
  `,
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
    const roles = user.roles.includes(role) ? user.roles.filter((item) => item !== role) : [...user.roles, role];
    return this.run(`Roles of ${user.email} were updated.`, () => this.api.setUserRoles(user.id, roles));
  }

  protected lock(user: UserDetails): Promise<void> {
    // Blocking lasts 100 years; unblocking clears the end date.
    const until = user.isLockedOut ? null : new Date(Date.now() + 100 * 365 * 24 * 3600 * 1000).toISOString();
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

/** ML model versions: one is active and makes new predictions. */
@Component({
  selector: 'app-admin-models',
  imports: [FormsModule, DatePipe, DecimalPipe],
  template: `
    <div class="page stack">
      <h1>ML models</h1>
      @if (error()) { <div class="alert error">{{ error() }}</div> }

      <div class="card">
        <table>
          <thead><tr><th>Version</th><th>Trained</th><th class="num">MAE</th><th class="num">RMSE</th><th>File</th><th></th></tr></thead>
          <tbody>
            @for (model of models(); track model.id) {
              <tr>
                <td><strong>{{ model.version }}</strong></td>
                <td>{{ model.trainedAt | date: 'mediumDate' }}</td>
                <td class="num">{{ model.mae | number: '1.0-2' }}</td>
                <td class="num">{{ model.rmse | number: '1.0-2' }}</td>
                <td class="muted small">{{ model.modelPath }}</td>
                <td class="num">
                  @if (model.isActive) { <span class="badge success">Active</span> }
                  @else { <button class="secondary" (click)="activate(model)" [disabled]="busy()">Activate</button> }
                </td>
              </tr>
            } @empty {
              <tr><td colspan="6" class="empty">No model versions. Register the trained ZIP below.</td></tr>
            }
          </tbody>
        </table>
      </div>

      <form class="card form" (ngSubmit)="register()">
        <h2>Register a model version</h2>
        <p class="muted small">Copy the ZIP into the API output folder first; the path is relative to it.</p>
        <div class="grid-2">
          <label>Version name <input name="version" [(ngModel)]="draft.version" required maxlength="100" /></label>
          <label>Trained at <input name="trainedAt" type="date" [(ngModel)]="draft.trainedAt" required /></label>
          <label>MAE <input name="mae" type="number" step="0.01" min="0" [(ngModel)]="draft.mae" /></label>
          <label>RMSE <input name="rmse" type="number" step="0.01" min="0" [(ngModel)]="draft.rmse" /></label>
        </div>
        <label>Model path <input name="modelPath" [(ngModel)]="draft.modelPath" required /></label>
        <div><button type="submit" [disabled]="busy() || !draft.version.trim()">Register</button></div>
      </form>
    </div>
  `,
})
export class AdminModelsPage implements OnInit {
  private readonly api = inject(ApiService);

  protected readonly models = signal<ModelVersion[]>([]);
  protected readonly error = signal('');
  protected readonly busy = signal(false);
  protected draft = {
    version: '',
    trainedAt: new Date().toISOString().slice(0, 10),
    mae: 0,
    rmse: 0,
    modelPath: 'Models/ArchVizHoursModel.zip',
  };

  ngOnInit(): void {
    void this.load();
  }

  async load(): Promise<void> {
    try {
      this.models.set(await this.api.modelVersions());
    } catch (error) {
      this.error.set(errorMessage(error));
    }
  }

  protected activate = (model: ModelVersion) => this.run(() => this.api.activateModel(model.id));

  protected register = () =>
    this.run(async () => {
      await this.api.registerModel({
        ...this.draft,
        version: this.draft.version.trim(),
        trainedAt: new Date(this.draft.trainedAt).toISOString(),
      });
      this.draft.version = '';
    });

  private async run(action: () => Promise<unknown>): Promise<void> {
    this.busy.set(true);
    this.error.set('');
    try {
      await action();
      await this.load();
    } catch (error) {
      this.error.set(errorMessage(error));
    } finally {
      this.busy.set(false);
    }
  }
}

/** Audit log of changes to business data. */
@Component({
  selector: 'app-admin-audit',
  imports: [FormsModule, DatePipe],
  template: `
    <div class="page stack">
      <div class="page-header">
        <h1>Audit log</h1>
        <form class="row" (ngSubmit)="load(1)">
          <input name="type" [(ngModel)]="entityType" placeholder="Entity, e.g. Scene" aria-label="Entity type" />
          <input name="id" [(ngModel)]="entityId" placeholder="ID" aria-label="Entity ID" style="width: 6rem" />
          <button type="submit" class="secondary">Filter</button>
        </form>
      </div>
      @if (error()) { <div class="alert error">{{ error() }}</div> }
      <div class="card">
        <table>
          <thead><tr><th>When</th><th>Entity</th><th>Action</th><th>Changes</th><th>User</th></tr></thead>
          <tbody>
            @for (entry of entries()?.items; track entry.id) {
              <tr>
                <td class="small">{{ entry.occurredAt | date: 'short' }}</td>
                <td>{{ entry.entityType }} #{{ entry.entityId }}</td>
                <td>{{ entry.action }}</td>
                <td><code class="small changes">{{ entry.changes }}</code></td>
                <td class="muted small">{{ entry.userId ?? 'system' }}</td>
              </tr>
            } @empty {
              <tr><td colspan="5" class="empty">No entries.</td></tr>
            }
          </tbody>
        </table>
        @if ((entries()?.totalPages ?? 1) > 1) {
          <div class="row" style="margin-top: .75rem">
            <button class="secondary" [disabled]="page() <= 1" (click)="load(page() - 1)">Previous</button>
            <span class="muted small">Page {{ page() }} of {{ entries()?.totalPages }}</span>
            <button class="secondary" [disabled]="page() >= (entries()?.totalPages ?? 1)" (click)="load(page() + 1)">Next</button>
          </div>
        }
      </div>
    </div>
  `,
  styles: `.changes { display: block; max-width: 420px; overflow-wrap: anywhere; }`,
})
export class AdminAuditPage implements OnInit {
  private readonly api = inject(ApiService);

  protected readonly entries = signal<Paged<AuditEntry> | null>(null);
  protected readonly page = signal(1);
  protected readonly error = signal('');
  protected entityType = '';
  protected entityId = '';

  ngOnInit(): void {
    void this.load(1);
  }

  async load(page: number): Promise<void> {
    try {
      this.entries.set(await this.api.auditLog(this.entityType.trim(), this.entityId.trim(), page));
      this.page.set(page);
    } catch (error) {
      this.error.set(errorMessage(error));
    }
  }
}

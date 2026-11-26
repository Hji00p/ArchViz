import { Component, inject, input, OnInit, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { AuthService } from '../../core/auth.service';
import { errorMessage } from '../../core/errors';

const PASSWORD_HINT = 'At least 8 characters with upper and lower case letters, a digit, and a symbol.';

const AUTH_STYLES = `
  :host { display: grid; place-items: center; min-height: 100vh; padding: 1rem; }
  .card { width: min(420px, 100%); }
  .brand { font-weight: 700; font-size: 1.2rem; margin-bottom: 1rem; }
`;

@Component({
  selector: 'app-login',
  imports: [FormsModule, RouterLink],
  styles: AUTH_STYLES,
  template: `
    <div class="card">
      <div class="brand">ArchViz</div>
      <h1>Sign in</h1>
      @if (expired()) { <div class="alert info">Your session has ended. Please sign in again.</div> }
      <form class="form" (ngSubmit)="submit()">
        <label>Email <input name="email" type="email" autocomplete="username" [(ngModel)]="email" required /></label>
        <label>Password <input name="password" type="password" autocomplete="current-password" [(ngModel)]="password" required /></label>
        @if (error()) { <div class="alert error">{{ error() }}</div> }
        <button type="submit" [disabled]="busy()">Sign in</button>
      </form>
      <p class="small" style="margin-top: 1rem">
        <a routerLink="/forgot-password">Forgot password?</a> ·
        <a routerLink="/register">Create a client account</a>
      </p>
    </div>
  `,
})
export class LoginPage {
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);

  readonly returnUrl = input<string>();
  readonly expired = input<string>();

  protected email = '';
  protected password = '';
  protected readonly error = signal('');
  protected readonly busy = signal(false);

  async submit(): Promise<void> {
    this.busy.set(true);
    this.error.set('');
    try {
      await this.auth.login(this.email.trim(), this.password);
      await this.router.navigateByUrl(this.returnUrl() || this.auth.homePath());
    } catch (error) {
      this.error.set(errorMessage(error));
    } finally {
      this.busy.set(false);
    }
  }
}

@Component({
  selector: 'app-register',
  imports: [FormsModule, RouterLink],
  styles: AUTH_STYLES,
  template: `
    <div class="card">
      <div class="brand">ArchViz</div>
      <h1>Create a client account</h1>
      <p class="muted small">Managers and visualizers get their accounts from an administrator.</p>
      <form class="form" (ngSubmit)="submit()">
        <label>Email <input name="email" type="email" autocomplete="email" [(ngModel)]="email" required /></label>
        <label>
          Password
          <input name="password" type="password" autocomplete="new-password" [(ngModel)]="password" required />
          <span class="muted small">{{ hint }}</span>
        </label>
        @if (error()) { <div class="alert error">{{ error() }}</div> }
        <button type="submit" [disabled]="busy()">Create account</button>
      </form>
      <p class="small" style="margin-top: 1rem">Already registered? <a routerLink="/login">Sign in</a></p>
    </div>
  `,
})
export class RegisterPage {
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);

  protected readonly hint = PASSWORD_HINT;
  protected email = '';
  protected password = '';
  protected readonly error = signal('');
  protected readonly busy = signal(false);

  async submit(): Promise<void> {
    this.busy.set(true);
    this.error.set('');
    try {
      await this.auth.register(this.email.trim(), this.password);
      await this.auth.login(this.email.trim(), this.password);
      await this.router.navigateByUrl(this.auth.homePath());
    } catch (error) {
      this.error.set(errorMessage(error));
    } finally {
      this.busy.set(false);
    }
  }
}

@Component({
  selector: 'app-forgot-password',
  imports: [FormsModule, RouterLink],
  styles: AUTH_STYLES,
  template: `
    <div class="card">
      <div class="brand">ArchViz</div>
      <h1>Reset your password</h1>
      @if (sent()) {
        <div class="alert success">If this email is registered, a reset link is on its way.</div>
      } @else {
        <form class="form" (ngSubmit)="submit()">
          <label>Email <input name="email" type="email" [(ngModel)]="email" required /></label>
          @if (error()) { <div class="alert error">{{ error() }}</div> }
          <button type="submit" [disabled]="busy()">Send reset link</button>
        </form>
      }
      <p class="small" style="margin-top: 1rem"><a routerLink="/login">Back to sign in</a></p>
    </div>
  `,
})
export class ForgotPasswordPage {
  private readonly auth = inject(AuthService);

  protected email = '';
  protected readonly sent = signal(false);
  protected readonly error = signal('');
  protected readonly busy = signal(false);

  async submit(): Promise<void> {
    this.busy.set(true);
    try {
      await this.auth.forgotPassword(this.email.trim());
      this.sent.set(true);
    } catch (error) {
      this.error.set(errorMessage(error));
    } finally {
      this.busy.set(false);
    }
  }
}

/** Opened from the email link: /reset-password?email=…&token=… */
@Component({
  selector: 'app-reset-password',
  imports: [FormsModule, RouterLink],
  styles: AUTH_STYLES,
  template: `
    <div class="card">
      <div class="brand">ArchViz</div>
      <h1>Choose a new password</h1>
      @if (done()) {
        <div class="alert success">Your password was changed. Other sessions were signed out.</div>
        <p style="margin-top: 1rem"><a routerLink="/login">Sign in</a></p>
      } @else {
        <form class="form" (ngSubmit)="submit()">
          <label>Email <input name="email" type="email" [(ngModel)]="emailValue" required /></label>
          <label>
            New password
            <input name="password" type="password" autocomplete="new-password" [(ngModel)]="password" required />
            <span class="muted small">{{ hint }}</span>
          </label>
          @if (error()) { <div class="alert error">{{ error() }}</div> }
          <button type="submit" [disabled]="busy() || !token()">Change password</button>
        </form>
      }
    </div>
  `,
})
export class ResetPasswordPage implements OnInit {
  private readonly auth = inject(AuthService);

  readonly email = input<string>();
  readonly token = input<string>();

  protected readonly hint = PASSWORD_HINT;
  protected emailValue = '';
  protected password = '';
  protected readonly done = signal(false);
  protected readonly error = signal('');
  protected readonly busy = signal(false);

  ngOnInit(): void {
    this.emailValue = this.email() ?? '';
    if (!this.token()) this.error.set('The reset link is incomplete. Open the link from the email again.');
  }

  async submit(): Promise<void> {
    this.busy.set(true);
    this.error.set('');
    try {
      await this.auth.resetPassword(this.emailValue.trim(), this.token()!, this.password);
      this.done.set(true);
    } catch (error) {
      this.error.set(errorMessage(error));
    } finally {
      this.busy.set(false);
    }
  }
}

/** Opened from the email link: /confirm-email?userId=…&token=… */
@Component({
  selector: 'app-confirm-email',
  imports: [RouterLink],
  styles: AUTH_STYLES,
  template: `
    <div class="card">
      <div class="brand">ArchViz</div>
      <h1>Email confirmation</h1>
      @if (state() === 'working') { <p class="muted">Confirming…</p> }
      @if (state() === 'done') { <div class="alert success">Your email is confirmed.</div> }
      @if (state() === 'failed') { <div class="alert error">{{ error() }}</div> }
      <p style="margin-top: 1rem"><a routerLink="/">Continue</a></p>
    </div>
  `,
})
export class ConfirmEmailPage implements OnInit {
  private readonly auth = inject(AuthService);

  readonly userId = input<string>();
  readonly token = input<string>();

  protected readonly state = signal<'working' | 'done' | 'failed'>('working');
  protected readonly error = signal('');

  async ngOnInit(): Promise<void> {
    try {
      await this.auth.confirmEmail(this.userId() ?? '', this.token() ?? '');
      this.state.set('done');
    } catch (error) {
      this.error.set(errorMessage(error));
      this.state.set('failed');
    }
  }
}

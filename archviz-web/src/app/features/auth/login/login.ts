import { Component, inject, input, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { AuthService } from '../../../core/auth.service';
import { APP_NAME } from '../../../core/brand';
import { errorMessage } from '../../../core/errors';
import { AuthLayout } from '../auth-layout/auth-layout';
import { PasswordField } from '../password-field/password-field';

@Component({
  selector: 'app-login',
  imports: [FormsModule, RouterLink, AuthLayout, PasswordField],
  styleUrl: '../auth-form.css',
  templateUrl: './login.html',
})
export class LoginPage {
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);

  readonly returnUrl = input<string>();
  readonly expired = input<string>();

  protected readonly appName = APP_NAME;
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

import { Component, inject, input, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { AuthService } from '../../../core/auth.service';
import { errorMessage } from '../../../core/errors';
import { AuthLayout } from '../auth-layout/auth-layout';
import { PasswordField } from '../password-field/password-field';

@Component({
  selector: 'app-register',
  imports: [FormsModule, RouterLink, AuthLayout, PasswordField],
  styleUrl: '../auth-form.css',
  templateUrl: './register.html',
})
export class RegisterPage {
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);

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

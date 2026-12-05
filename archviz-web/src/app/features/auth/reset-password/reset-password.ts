import { Component, inject, input, OnInit, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { AuthService } from '../../../core/auth.service';
import { errorMessage } from '../../../core/errors';
import { AuthLayout } from '../auth-layout/auth-layout';
import { PasswordField } from '../password-field/password-field';

/** Opened from the email link: /reset-password?email=…&token=… */
@Component({
  selector: 'app-reset-password',
  imports: [FormsModule, RouterLink, AuthLayout, PasswordField],
  styleUrl: '../auth-form.css',
  templateUrl: './reset-password.html',
})
export class ResetPasswordPage implements OnInit {
  private readonly auth = inject(AuthService);

  readonly email = input<string>();
  readonly token = input<string>();

  protected emailValue = '';
  protected password = '';
  protected readonly done = signal(false);
  protected readonly error = signal('');
  protected readonly busy = signal(false);

  ngOnInit(): void {
    this.emailValue = this.email() ?? '';
    if (!this.token())
      this.error.set('The reset link is incomplete. Open the link from the email again.');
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

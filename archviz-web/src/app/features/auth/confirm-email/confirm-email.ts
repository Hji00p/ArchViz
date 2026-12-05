import { Component, inject, input, OnInit, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { AuthService } from '../../../core/auth.service';
import { errorMessage } from '../../../core/errors';
import { AuthLayout } from '../auth-layout/auth-layout';

/** Opened from the email link: /confirm-email?userId=…&token=… */
@Component({
  selector: 'app-confirm-email',
  imports: [RouterLink, AuthLayout],
  styleUrl: '../auth-form.css',
  templateUrl: './confirm-email.html',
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

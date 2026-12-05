import { Component, computed, input, model, signal } from '@angular/core';

/** A password field with a show/hide button and, for a new password, the rules ticked off as they are met. */
@Component({
  selector: 'app-password',
  templateUrl: './password-field.html',
  styleUrl: './password-field.css',
})
export class PasswordField {
  readonly value = model('');
  readonly label = input('Password');
  readonly name = input('password');
  readonly autocomplete = input('current-password');
  /** Shows the rules of a new password under the field. */
  readonly rules = input(false);

  protected readonly visible = signal(false);
  protected readonly checks = computed(() => {
    const v = this.value();
    return [
      { text: '8 characters or more', ok: v.length >= 8 },
      { text: 'An upper case letter', ok: /[A-Z]/.test(v) },
      { text: 'A lower case letter', ok: /[a-z]/.test(v) },
      { text: 'A digit', ok: /\d/.test(v) },
      { text: 'A symbol', ok: /[^A-Za-z0-9]/.test(v) },
    ];
  });
}

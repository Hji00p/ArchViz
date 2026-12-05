import { signal } from '@angular/core';
import { errorMessage } from './errors';

/**
 * The state every work page keeps around its buttons: busy while a request runs, the error of the last
 * one, and a success message. `run` does an action, shows the outcome and reloads the page's data.
 */
export class PageActions {
  readonly busy = signal(false);
  readonly error = signal('');
  readonly message = signal('');

  constructor(private readonly reload: () => Promise<void>) {}

  /** Runs `action`; on success shows `success` (if any) and reloads. Returns whether it succeeded. */
  async run(action: () => Promise<unknown>, success = ''): Promise<boolean> {
    this.busy.set(true);
    this.error.set('');
    this.message.set('');
    try {
      await action();
      this.message.set(success);
      await this.reload();
      return true;
    } catch (error) {
      this.error.set(errorMessage(error));
      return false;
    } finally {
      this.busy.set(false);
    }
  }

  /** Shows an error from a load or another call made outside `run`. */
  fail(error: unknown): void {
    this.error.set(errorMessage(error));
  }
}

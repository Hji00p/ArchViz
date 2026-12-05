import { Component, input, output, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Icon } from './icon';

/**
 * The review decision under a render: approve it, or open a box and say what to change.
 * Used by the client (accept or ask for changes) and the manager (publish or return).
 */
@Component({
  selector: 'app-decision',
  imports: [FormsModule, Icon],
  template: `
    <div class="decision">
      <div>
        <strong>{{ title() }}</strong>
        <p class="muted small">{{ text() }}</p>
      </div>
      <div class="row">
        <button class="secondary" (click)="open.set(!open())" [disabled]="busy()">
          Request changes
        </button>
        <button (click)="approve.emit()" [disabled]="busy()">
          <app-icon name="check" [size]="16" />
          {{ approveLabel() }}
        </button>
      </div>
      @if (open()) {
        <div class="changes">
          <label>
            {{ changesLabel() }}
            <textarea
              [(ngModel)]="draft"
              maxlength="2000"
              rows="3"
              [placeholder]="placeholder()"
            ></textarea>
          </label>
          <div class="row end">
            <button class="secondary" (click)="open.set(false)">Cancel</button>
            <button (click)="send()" [disabled]="busy() || !draft.trim()">{{ sendLabel() }}</button>
          </div>
        </div>
      }
    </div>
  `,
  styles: `
    .decision {
      margin-top: 1rem;
      display: flex;
      flex-wrap: wrap;
      align-items: center;
      justify-content: space-between;
      gap: 0.75rem 1rem;
      padding: 1rem 1.1rem;
      border-radius: 12px;
      border: 1px solid color-mix(in srgb, var(--accent) 35%, var(--border));
      background: var(--accent-soft);
      animation: rise 0.5s var(--ease) both;
    }
    p {
      margin: 0;
    }
    .changes {
      flex-basis: 100%;
      display: grid;
      gap: 0.6rem;
      animation: rise 0.35s var(--ease) both;
    }
    .end {
      justify-content: flex-end;
    }
  `,
})
export class Decision {
  readonly title = input.required<string>();
  readonly text = input('');
  readonly approveLabel = input('Approve');
  readonly changesLabel = input('What should change?');
  readonly sendLabel = input('Send');
  readonly placeholder = input('');
  readonly busy = input(false);
  readonly approve = output<void>();
  /** The text of the change request. */
  readonly changes = output<string>();

  protected readonly open = signal(false);
  protected draft = '';

  protected send(): void {
    this.changes.emit(this.draft.trim());
    this.draft = '';
    this.open.set(false);
  }
}

import { Component, input, output } from '@angular/core';

/** Previous and next buttons with "Page 2 of 5"; hidden when everything fits on one page. */
@Component({
  selector: 'app-pager',
  template: `
    @if (totalPages() > 1) {
      <nav class="pager" aria-label="Pages">
        <button class="secondary" [disabled]="page() <= 1" (click)="pageChange.emit(page() - 1)">
          ← Previous
        </button>
        <span class="muted small">Page {{ page() }} of {{ totalPages() }}</span>
        <button
          class="secondary"
          [disabled]="page() >= totalPages()"
          (click)="pageChange.emit(page() + 1)"
        >
          Next →
        </button>
      </nav>
    }
  `,
  styles: `
    .pager {
      display: flex;
      align-items: center;
      justify-content: center;
      gap: 0.75rem;
      margin-top: 1rem;
    }
  `,
})
export class Pager {
  readonly page = input.required<number>();
  readonly totalPages = input.required<number>();
  readonly pageChange = output<number>();
}

import { booleanAttribute, Component, computed, input } from '@angular/core';

/** Grey rows in place of a list that is still loading; with `heading`, a grey page title above them. */
@Component({
  selector: 'app-skeleton-rows',
  template: `
    @if (heading()) {
      <div class="skeleton title"></div>
    }
    @for (row of rowsArray(); track $index) {
      <div class="row-sk card">
        <div class="skeleton line"></div>
        <div class="skeleton line small"></div>
      </div>
    }
  `,
  styles: `
    :host {
      display: grid;
      gap: 0.6rem;
    }
    .title {
      height: 44px;
      width: 50%;
      margin-bottom: 0.9rem;
    }
    .row-sk {
      display: grid;
      gap: 0.55rem;
      padding: 1.1rem 1.2rem;
    }
    .line {
      height: 14px;
      width: 42%;
    }
    .line.small {
      height: 11px;
      width: 68%;
    }
  `,
})
export class SkeletonRows {
  readonly rows = input(3);
  /** Also shows a placeholder for the page title, for a page whose header waits for data. */
  readonly heading = input(false, { transform: booleanAttribute });

  protected readonly rowsArray = computed(() => Array.from({ length: this.rows() }));
}

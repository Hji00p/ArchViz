import { Component, computed, input } from '@angular/core';

/** A horizontal row of stages: done ones ticked, the current one lit, the line between them filled. */
@Component({
  selector: 'app-steps',
  template: `
    <ol
      class="steps"
      [class.stopped]="cancelled()"
      [style.--progress]="progress()"
      [attr.aria-label]="label()"
    >
      @for (step of steps(); track step; let i = $index) {
        <li
          [class.done]="!cancelled() && (complete() || i < current())"
          [class.current]="!cancelled() && !complete() && i === current()"
          [attr.aria-current]="!complete() && i === current() ? 'step' : null"
        >
          <span class="dot" aria-hidden="true">
            @if (!cancelled() && (complete() || i < current())) {
              <svg
                viewBox="0 0 16 16"
                fill="none"
                stroke="currentColor"
                stroke-width="2.2"
                stroke-linecap="round"
                stroke-linejoin="round"
              >
                <path d="m3.5 8.5 3 3 6-7" />
              </svg>
            } @else {
              {{ i + 1 }}
            }
          </span>
          <span class="name">{{ step }}</span>
        </li>
      }
    </ol>
    @if (cancelled()) {
      <p class="stopped-note">Cancelled</p>
    }
  `,
  styles: `
    :host {
      display: block;
    }
    .steps {
      list-style: none;
      margin: 0;
      padding: 0;
      display: grid;
      grid-auto-flow: column;
      grid-auto-columns: 1fr;
      position: relative;
    }
    .steps::before,
    .steps::after {
      content: '';
      position: absolute;
      top: 15px;
      height: 2px;
      border-radius: 2px;
      left: calc(50% / var(--count));
      right: calc(50% / var(--count));
    }
    .steps::before {
      background: var(--border);
    }
    .steps::after {
      background: var(--accent);
      right: auto;
      width: calc((100% - 100% / var(--count)) * var(--progress));
      transition: width 1s var(--ease);
      animation: grow 1.1s var(--ease) both;
    }
    li {
      position: relative;
      z-index: 1;
      display: grid;
      justify-items: center;
      gap: 0.45rem;
      text-align: center;
    }
    .dot {
      width: 32px;
      height: 32px;
      border-radius: 50%;
      display: grid;
      place-items: center;
      background: var(--surface);
      border: 1.5px solid var(--border);
      color: var(--text-muted);
      font-size: 0.8rem;
      font-weight: 600;
      font-variant-numeric: tabular-nums;
      transition:
        background-color 0.4s var(--ease),
        border-color 0.4s var(--ease),
        color 0.4s var(--ease);
    }
    .dot svg {
      width: 14px;
      height: 14px;
    }
    .name {
      font-size: 0.8rem;
      color: var(--text-muted);
      line-height: 1.2;
    }
    li.done .dot {
      background: var(--accent);
      border-color: var(--accent);
      color: var(--accent-text);
    }
    li.done .name {
      color: var(--text);
    }
    li.current .dot {
      border-color: var(--accent);
      color: var(--accent);
      box-shadow: 0 0 0 5px var(--accent-soft);
      animation: halo 2.4s var(--ease) infinite;
    }
    li.current .name {
      color: var(--text);
      font-weight: 600;
    }
    .stopped {
      opacity: 0.5;
    }
    .stopped-note {
      margin: 0.6rem 0 0;
      text-align: center;
      font-size: 0.8rem;
      color: var(--danger);
      font-weight: 600;
    }
    @keyframes grow {
      from {
        width: 0;
      }
    }
    @keyframes halo {
      50% {
        box-shadow: 0 0 0 9px transparent;
      }
    }
    @media (max-width: 520px) {
      .name {
        font-size: 0.7rem;
      }
      .dot {
        width: 26px;
        height: 26px;
        font-size: 0.72rem;
      }
      .steps::before,
      .steps::after {
        top: 12px;
      }
    }
  `,
  host: { '[style.--count]': 'steps().length' },
})
export class Steps {
  readonly steps = input.required<string[]>();
  readonly current = input(0);
  /** Every step is done. */
  readonly complete = input(false);
  readonly cancelled = input(false);
  readonly label = input('Progress');

  protected readonly progress = computed(() => {
    if (this.cancelled()) return 0;
    const last = this.steps().length - 1;
    return this.complete() ? 1 : Math.min(this.current(), last) / last;
  });
}

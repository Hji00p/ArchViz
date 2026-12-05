import { Component, computed, input } from '@angular/core';
import { RouterLink } from '@angular/router';
import { firstLine } from '../../core/format';
import { Order } from '../../core/models';
import { orderProgress } from '../../core/workflow';
import { Icon } from './icon';
import { StatusBadge } from './status-badge';

/** One order in a list: title, number and first line of the brief, a progress bar and the status. */
@Component({
  selector: 'app-order-row',
  imports: [RouterLink, Icon, StatusBadge],
  template: `
    <a class="row-card" [routerLink]="link()">
      <div>
        <div class="title">{{ order().title }}</div>
        <div class="sub">#{{ order().id }} · {{ preview() }}</div>
      </div>
      <div class="end">
        @if (order().status !== 'Cancelled') {
          <div
            class="meter"
            [class.done]="order().status === 'Completed'"
            [attr.aria-label]="progress() + '% done'"
          >
            <span [style.width.%]="progress()"></span>
          </div>
        }
        <app-status [status]="order().status" />
        <app-icon class="chev" name="chevron-right" />
      </div>
    </a>
  `,
  styles: `
    :host {
      display: block;
    }
  `,
})
export class OrderRow {
  readonly order = input.required<Order>();
  /** Router link of the order page. */
  readonly link = input.required<unknown[]>();

  protected readonly preview = computed(() => firstLine(this.order().description));
  protected readonly progress = computed(() => orderProgress(this.order().status));
}

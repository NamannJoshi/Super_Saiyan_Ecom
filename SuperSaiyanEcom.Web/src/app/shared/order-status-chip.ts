import { Component, computed, input } from '@angular/core';
import { OrderStatus } from '../core/models/dtos';

const STYLES: Record<OrderStatus, string> = {
  Pending: 'bg-amber-100 text-amber-900',
  Processing: 'bg-sky-100 text-sky-900',
  Shipping: 'bg-indigo-100 text-indigo-900',
  Delivered: 'bg-emerald-100 text-emerald-900',
  Cancelled: 'bg-neutral-200 text-neutral-700',
};

@Component({
  selector: 'app-order-status-chip',
  template: `<span [class]="style()">{{ status() }}</span>`,
})
export class OrderStatusChip {
  readonly status = input.required<OrderStatus>();
  protected readonly style = computed(() => 'rounded-full px-2.5 py-0.5 text-xs font-medium ' + STYLES[this.status()]);
}

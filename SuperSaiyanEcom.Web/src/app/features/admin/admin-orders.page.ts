import { CurrencyPipe, DatePipe } from '@angular/common';
import { Component, effect, inject, signal, untracked } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { MatButtonModule } from '@angular/material/button';
import { MatChipsModule } from '@angular/material/chips';
import { MatExpansionModule } from '@angular/material/expansion';
import { MatIconModule } from '@angular/material/icon';
import { MatPaginatorModule, PageEvent } from '@angular/material/paginator';
import { debounceTime, filter, Observable, Subscription } from 'rxjs';
import { OrdersApi } from '../../core/api/orders.api';
import { ORDER_STATUSES, OrderDto, OrderStatus, PagedResult } from '../../core/models/dtos';
import { NotificationService } from '../../core/notify/notification.service';
import { LiveOrders } from '../../core/realtime/live-orders.service';
import { ConfirmService } from '../../shared/confirm-dialog';
import { OrderDetails } from '../../shared/order-details';
import { OrderStatusChip } from '../../shared/order-status-chip';
import { EmptyState, Spinner } from '../../shared/states';

const PAGE_SIZE = 20;

/** The only moves the API allows (OrderService.UpdateOrderStatus); paid orders go forward only. */
const NEXT_STATUS: Partial<Record<OrderStatus, OrderStatus>> = {
  Processing: 'Shipping',
  Shipping: 'Delivered',
};

@Component({
  selector: 'app-admin-orders-page',
  imports: [
    CurrencyPipe,
    DatePipe,
    MatButtonModule,
    MatChipsModule,
    MatExpansionModule,
    MatIconModule,
    MatPaginatorModule,
    OrderDetails,
    OrderStatusChip,
    EmptyState,
    Spinner,
  ],
  template: `
    <mat-chip-listbox aria-label="Filter by status" class="mb-4" [value]="status()" (change)="setStatus($event.value)">
      <mat-chip-option [value]="null">All</mat-chip-option>
      @for (s of statuses; track s) {
        <mat-chip-option [value]="s">{{ s }}</mat-chip-option>
      }
    </mat-chip-listbox>

    @if (!result()) {
      <app-spinner />
    } @else if (!result()!.items.length) {
      <app-empty-state icon="local_shipping" title="No orders" />
    } @else {
      <mat-accordion multi>
        @for (order of result()!.items; track order.id) {
          <mat-expansion-panel>
            <mat-expansion-panel-header class="!h-auto !py-3">
              <div class="flex w-full flex-wrap items-center gap-x-4 gap-y-1 pr-2">
                <span class="font-medium">{{ order.orderNumber }}</span>
                <app-order-status-chip [status]="order.status" />
                <span class="text-sm opacity-70">{{ order.createdAt | date: 'medium' }}</span>
                @if (order.shipTo) {
                  <span class="text-sm opacity-70">{{ order.shipTo.recipientName }} · {{ order.shipTo.city }}</span>
                }
                <span class="flex-1"></span>
                <span class="font-semibold">{{ order.totalPrice | currency }}</span>
              </div>
            </mat-expansion-panel-header>

            <app-order-details [order]="order" />

            <div class="mt-4 flex flex-wrap justify-end gap-2 border-t border-black/10 pt-4">
              @if (order.status === 'Pending') {
                <span class="mr-auto self-center text-sm opacity-70">Awaiting payment until {{ order.expiresAt | date: 'short' }}</span>
                <button mat-button [disabled]="busyId() === order.id" (click)="cancel(order)">Cancel order</button>
              }
              @if (order.status === 'Pending' || order.status === 'Cancelled') {
                <button mat-button [disabled]="busyId() === order.id" (click)="remove(order)">Delete</button>
              }
              @if (next(order); as nextStatus) {
                <button mat-flat-button [disabled]="busyId() === order.id" (click)="advance(order, nextStatus)">
                  <mat-icon>{{ nextStatus === 'Shipping' ? 'local_shipping' : 'task_alt' }}</mat-icon>
                  Mark as {{ nextStatus }}
                </button>
              }
            </div>
          </mat-expansion-panel>
        }
      </mat-accordion>

      <mat-paginator
        class="mt-4"
        [length]="result()!.totalCount"
        [pageIndex]="page() - 1"
        [pageSize]="pageSize"
        [hidePageSize]="true"
        (page)="setPage($event)"
      />
    }
  `,
})
export class AdminOrdersPage {
  private readonly api = inject(OrdersApi);
  private readonly notify = inject(NotificationService);
  private readonly confirm = inject(ConfirmService);

  protected readonly statuses = ORDER_STATUSES;
  protected readonly pageSize = PAGE_SIZE;
  protected readonly status = signal<OrderStatus | null>(null);
  protected readonly page = signal(1);
  protected readonly result = signal<PagedResult<OrderDto> | null>(null);
  protected readonly busyId = signal<string | null>(null);
  private loading?: Subscription;

  constructor() {
    effect(() => {
      const status = this.status();
      const page = this.page();
      untracked(() => this.load(status, page));
    });

    // Debounced: one action or a batch of expired orders can report several changes at once.
    inject(LiveOrders)
      .changes$.pipe(debounceTime(300), takeUntilDestroyed())
      .subscribe(() => this.load(this.status(), this.page(), true));
  }

  protected next(order: OrderDto): OrderStatus | null {
    return NEXT_STATUS[order.status] ?? null;
  }

  protected setStatus(status: OrderStatus | null): void {
    this.page.set(1);
    this.status.set(status ?? null);
  }

  protected setPage(event: PageEvent): void {
    this.page.set(event.pageIndex + 1);
  }

  protected advance(order: OrderDto, status: OrderStatus): void {
    this.run(order, this.api.updateStatus(order.id, status), `${order.orderNumber} marked as ${status}.`);
  }

  protected cancel(order: OrderDto): void {
    this.confirmThen(
      { title: `Cancel ${order.orderNumber}?`, message: 'Its reserved stock is released.', confirmText: 'Cancel order' },
      () => this.run(order, this.api.cancel(order.id), 'Order cancelled.'),
    );
  }

  protected remove(order: OrderDto): void {
    this.confirmThen(
      { title: `Delete ${order.orderNumber}?`, message: 'The order is removed permanently.', confirmText: 'Delete' },
      () => this.run(order, this.api.delete(order.id), 'Order deleted.'),
    );
  }

  private confirmThen(data: { title: string; message: string; confirmText: string }, action: () => void): void {
    this.confirm.ask(data).pipe(filter(Boolean)).subscribe(action);
  }

  private run(order: OrderDto, action: Observable<void>, message: string): void {
    this.busyId.set(order.id);
    action.subscribe({
      next: () => {
        this.busyId.set(null);
        this.notify.success(message);
        this.load(this.status(), this.page());
      },
      error: () => this.busyId.set(null),
    });
  }

  /** `quiet`: a background refresh, which leaves the current list on screen until (and unless) it succeeds. */
  private load(status: OrderStatus | null, page: number, quiet = false): void {
    this.loading?.unsubscribe(); // a slower, older response must not replace this one
    this.loading = this.api.all(status, page, PAGE_SIZE).subscribe({
      next: (result) => this.result.set(result),
      error: () => {
        if (quiet && this.result()) return;
        this.result.set({ items: [], page, pageSize: PAGE_SIZE, totalCount: 0, totalPages: 0 });
      },
    });
  }
}

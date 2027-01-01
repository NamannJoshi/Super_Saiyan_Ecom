import { CurrencyPipe, DatePipe } from '@angular/common';
import { Component, effect, inject, input, linkedSignal, signal, untracked } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { MatButtonModule } from '@angular/material/button';
import { MatChipsModule } from '@angular/material/chips';
import { MatExpansionModule } from '@angular/material/expansion';
import { MatIconModule } from '@angular/material/icon';
import { MatPaginatorModule, PageEvent } from '@angular/material/paginator';
import { Router, RouterLink } from '@angular/router';
import { debounceTime, filter, Subscription, switchMap } from 'rxjs';
import { OrdersApi } from '../../core/api/orders.api';
import { PaymentsApi } from '../../core/api/payments.api';
import { ORDER_STATUSES, OrderDto, OrderStatus, PagedResult } from '../../core/models/dtos';
import { NotificationService } from '../../core/notify/notification.service';
import { LiveOrders } from '../../core/realtime/live-orders.service';
import { ConfirmService } from '../../shared/confirm-dialog';
import { OrderDetails } from '../../shared/order-details';
import { OrderStatusChip } from '../../shared/order-status-chip';
import { EmptyState, Spinner } from '../../shared/states';

const PAGE_SIZE = 10;

@Component({
  selector: 'app-my-orders-page',
  imports: [
    CurrencyPipe,
    DatePipe,
    MatButtonModule,
    MatChipsModule,
    MatExpansionModule,
    MatIconModule,
    MatPaginatorModule,
    RouterLink,
    OrderDetails,
    OrderStatusChip,
    EmptyState,
    Spinner,
  ],
  template: `
    <h1 class="mb-4 text-3xl font-semibold tracking-tight">My orders</h1>

    <mat-chip-listbox aria-label="Filter by status" class="mb-4" [value]="filter()" (change)="setFilter($event.value)">
      <mat-chip-option [value]="null">All</mat-chip-option>
      @for (s of statuses; track s) {
        <mat-chip-option [value]="s">{{ s }}</mat-chip-option>
      }
    </mat-chip-listbox>

    @if (!result()) {
      <app-spinner />
    } @else if (!result()!.items.length) {
      <app-empty-state icon="receipt_long" [title]="filter() ? 'No ' + filter()!.toLowerCase() + ' orders' : 'No orders yet'">
        <a mat-flat-button routerLink="/">Start shopping</a>
      </app-empty-state>
    } @else {
      <mat-accordion multi>
        @for (order of result()!.items; track order.id) {
          <mat-expansion-panel>
            <mat-expansion-panel-header class="!h-auto !py-3">
              <div class="flex w-full flex-wrap items-center gap-x-4 gap-y-1 pr-2">
                <span class="font-medium">{{ order.orderNumber }}</span>
                <app-order-status-chip [status]="order.status" />
                <span class="text-sm opacity-70">{{ order.createdAt | date: 'medium' }}</span>
                <span class="flex-1"></span>
                <span class="font-semibold">{{ order.totalPrice | currency }}</span>
              </div>
            </mat-expansion-panel-header>

            <app-order-details [order]="order" />
            <a mat-button class="mt-2" [routerLink]="['/orders', order.id]"><mat-icon>local_shipping</mat-icon> Track order</a>

            @if (order.status === 'Pending') {
              <div class="mt-4 flex flex-wrap items-center gap-2 border-t border-black/10 pt-4">
                <span class="text-sm opacity-70">Pay before {{ order.expiresAt | date: 'short' }} or the items are released.</span>
                <span class="flex-1"></span>
                <button mat-button [disabled]="busyId() === order.id" (click)="cancel(order)">Cancel order</button>
                <button mat-flat-button [disabled]="busyId() === order.id" (click)="pay(order)">
                  <mat-icon>lock</mat-icon> Pay now
                </button>
              </div>
            }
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
export class MyOrdersPage {
  private readonly orders = inject(OrdersApi);
  private readonly payments = inject(PaymentsApi);
  private readonly notify = inject(NotificationService);
  private readonly confirm = inject(ConfirmService);
  private readonly router = inject(Router);

  /** ?status= (e.g. from the payment-cancelled page). */
  readonly status = input<string>();

  protected readonly statuses = ORDER_STATUSES;
  protected readonly pageSize = PAGE_SIZE;
  protected readonly filter = linkedSignal<OrderStatus | null>(() => {
    const s = this.status();
    return ORDER_STATUSES.includes(s as OrderStatus) ? (s as OrderStatus) : null;
  });
  protected readonly page = signal(1);
  protected readonly result = signal<PagedResult<OrderDto> | null>(null);
  protected readonly busyId = signal<string | null>(null);
  private loading?: Subscription;

  constructor() {
    effect(() => {
      const status = this.filter();
      const page = this.page();
      untracked(() => this.load(status, page));
    });

    // Debounced: one action or a batch of expired orders can report several changes at once.
    inject(LiveOrders)
      .changes$.pipe(debounceTime(300), takeUntilDestroyed())
      .subscribe(() => this.load(this.filter(), this.page(), true));
  }

  protected setFilter(status: OrderStatus | null): void {
    this.page.set(1);
    this.filter.set(status ?? null);
    void this.router.navigate([], { queryParams: { status }, replaceUrl: true });
  }

  protected setPage(event: PageEvent): void {
    this.page.set(event.pageIndex + 1);
  }

  protected pay(order: OrderDto): void {
    this.busyId.set(order.id);
    this.payments.startCheckout(order.id).subscribe({
      next: (url) => window.location.assign(url),
      error: () => this.busyId.set(null),
    });
  }

  protected cancel(order: OrderDto): void {
    this.confirm
      .ask({
        title: `Cancel ${order.orderNumber}?`,
        message: 'The items will be released and this order can no longer be paid.',
        confirmText: 'Cancel order',
      })
      .pipe(
        filter(Boolean),
        switchMap(() => {
          this.busyId.set(order.id);
          return this.orders.cancel(order.id);
        }),
      )
      .subscribe({
        next: () => {
          this.busyId.set(null);
          this.notify.success('Order cancelled.');
          this.load(this.filter(), this.page());
        },
        error: () => this.busyId.set(null),
      });
  }

  /** `quiet`: a background refresh, which leaves the current list on screen until (and unless) it succeeds. */
  private load(status: OrderStatus | null, page: number, quiet = false): void {
    if (!quiet) this.result.set(null);
    this.loading?.unsubscribe(); // a slower, older response must not replace this one
    this.loading = this.orders.mine(status, page, PAGE_SIZE).subscribe({
      next: (result) => this.result.set(result),
      error: () => {
        if (quiet && this.result()) return;
        this.result.set({ items: [], page, pageSize: PAGE_SIZE, totalCount: 0, totalPages: 0 });
      },
    });
  }
}

import { DatePipe } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import { Component, computed, inject, input, signal } from '@angular/core';
import { takeUntilDestroyed, toObservable } from '@angular/core/rxjs-interop';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { RouterLink } from '@angular/router';
import { catchError, concat, defer, EMPTY, exhaustMap, filter, merge, Observable, switchMap, take, takeWhile, tap, timer } from 'rxjs';
import { OrdersApi } from '../../core/api/orders.api';
import { CartStore } from '../../core/cart/cart.store';
import { OrderDto, OrderStatus } from '../../core/models/dtos';
import { LiveOrders } from '../../core/realtime/live-orders.service';
import { OrderDetails } from '../../shared/order-details';
import { OrderStatusChip } from '../../shared/order-status-chip';
import { EmptyState, Spinner } from '../../shared/states';

const POLL_MS = 2000;
const MAX_POLLS = 15;

const STEPS: readonly { status: OrderStatus; label: string; icon: string }[] = [
  { status: 'Pending', label: 'Order placed', icon: 'receipt_long' },
  { status: 'Processing', label: 'Paid & processing', icon: 'inventory_2' },
  { status: 'Shipping', label: 'Shipping', icon: 'local_shipping' },
  { status: 'Delivered', label: 'Delivered', icon: 'home' },
];

/**
 * Progress of one order. Straight after payment (?confirming=true) the order may still be Pending
 * because Stripe's webhook hasn't landed. Live updates report the change; it is also re-read for a
 * short while in case they can't connect.
 */
@Component({
  selector: 'app-order-tracker-page',
  imports: [DatePipe, MatButtonModule, MatIconModule, RouterLink, OrderDetails, OrderStatusChip, EmptyState, Spinner],
  template: `
    @if (failure(); as f) {
      <app-empty-state icon="search_off" [title]="f === 'not-found' ? 'Order not found' : 'This order could not be loaded'">
        <a mat-flat-button routerLink="/orders">View my orders</a>
      </app-empty-state>
    } @else if (order(); as o) {
      <a mat-button routerLink="/orders" class="mb-2"><mat-icon>arrow_back</mat-icon> My orders</a>
      <div class="mb-6 flex flex-wrap items-center gap-3">
        <h1 class="text-3xl font-semibold tracking-tight">{{ o.orderNumber }}</h1>
        <app-order-status-chip [status]="o.status" />
        <span class="text-sm opacity-70">{{ o.createdAt | date: 'medium' }}</span>
      </div>

      <div aria-live="polite">
        @if (o.status === 'Cancelled') {
          <p class="mb-6 rounded-lg bg-neutral-100 p-4">
            This order was cancelled.
            @if (cameFromPayment()) {
              If you were charged, please contact us with the order number above.
            }
          </p>
        } @else if (o.status === 'Pending') {
          @if (polling()) {
            <p class="mb-6 rounded-lg bg-sky-50 p-4 text-sky-900">Confirming your payment…</p>
          } @else if (cameFromPayment()) {
            <p class="mb-6 rounded-lg bg-amber-50 p-4 text-amber-900">
              Your payment is taking longer than usual to confirm. If you completed it, please don't pay again; check back here shortly.
            </p>
          } @else {
            <div class="mb-6 flex flex-wrap items-center gap-3 rounded-lg bg-amber-50 p-4 text-amber-900">
              <span class="flex-1">Awaiting payment. Pay before {{ o.expiresAt | date: 'short' }} or the items are released.</span>
              <a mat-flat-button routerLink="/orders" [queryParams]="{ status: 'Pending' }">Pay from My orders</a>
            </div>
          }
        } @else if (cameFromPayment()) {
          <p class="mb-6 rounded-lg bg-emerald-50 p-4 text-emerald-900">Thank you! Your payment is confirmed.</p>
        }
      </div>

      @if (o.status !== 'Cancelled') {
        <ol class="mb-8 grid gap-4 sm:grid-cols-4" aria-label="Order progress">
          @for (step of steps; track step.status; let i = $index) {
            <li
              class="flex items-center gap-3 border-t-4 pt-3"
              [class.border-emerald-600]="i <= currentStep()"
              [class.border-neutral-200]="i > currentStep()"
              [class.opacity-50]="i > currentStep()"
              [attr.aria-current]="i === currentStep() ? 'step' : null"
            >
              <mat-icon>{{ step.icon }}</mat-icon>
              <span [class.font-semibold]="i === currentStep()">{{ step.label }}</span>
            </li>
          }
        </ol>
      }

      <app-order-details [order]="o" />
    } @else {
      <app-spinner />
    }
  `,
})
export class OrderTrackerPage {
  private readonly api = inject(OrdersApi);
  private readonly cart = inject(CartStore);
  private readonly live = inject(LiveOrders);
  // Polls and live updates can overlap: an older response must not replace a newer one.
  private lastRead = 0;
  private lastShown = 0;

  /** Route param :id. */
  readonly id = input.required<string>();
  /** ?confirming=true, set by the checkout success page. */
  readonly confirming = input<string>();

  protected readonly steps = STEPS;
  protected readonly cameFromPayment = computed(() => this.confirming() === 'true');
  protected readonly order = signal<OrderDto | null>(null);
  protected readonly failure = signal<'not-found' | 'error' | null>(null);
  protected readonly polling = signal(false);
  protected readonly currentStep = computed(() => STEPS.findIndex((s) => s.status === this.order()?.status));

  constructor() {
    toObservable(this.id)
      .pipe(
        switchMap((id) => this.track(id)),
        takeUntilDestroyed(),
      )
      .subscribe();
  }

  private track(id: string): Observable<unknown> {
    this.order.set(null);
    this.failure.set(null);
    this.polling.set(this.cameFromPayment());

    const polls = this.cameFromPayment() ? MAX_POLLS : 1;
    const reads = timer(0, POLL_MS).pipe(
      take(polls),
      exhaustMap(() => this.read(id)),
      takeWhile((order) => order.status === 'Pending', true),
    );

    const polled = concat(
      reads,
      defer(() => {
        this.polling.set(false);
        return EMPTY;
      }),
    );
    const pushed = this.live.changes$.pipe(
      filter((changed) => changed === null || changed === id),
      switchMap(() => this.read(id)),
    );

    return merge(polled, pushed);
  }

  private read(id: string): Observable<OrderDto> {
    const read = ++this.lastRead;
    return this.api.get(id).pipe(
      tap((order) => {
        if (read < this.lastShown) return;
        this.lastShown = read;

        const before = this.order()?.status ?? 'Pending';
        this.failure.set(null);
        this.order.set(order);
        // A confirmed order closes the cart server-side; refresh the badge.
        if (this.cameFromPayment() && before === 'Pending' && order.status !== 'Pending') this.cart.load().subscribe();
      }),
      catchError((err: unknown) => {
        // A failed re-read keeps showing the order we already have.
        if (!this.order()) this.failure.set(err instanceof HttpErrorResponse && err.status === 404 ? 'not-found' : 'error');
        return EMPTY;
      }),
    );
  }
}

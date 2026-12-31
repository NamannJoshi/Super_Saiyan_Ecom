import { Component, inject, input, OnInit, signal } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { Router, RouterLink } from '@angular/router';
import { PaymentsApi } from '../../core/api/payments.api';
import { EmptyState, Spinner } from '../../shared/states';

/**
 * Stripe's success_url. Exchanges ?session_id= for the order and moves on to its tracker. Opening
 * this URL proves nothing about payment, so nothing here says "paid": only the webhook decides.
 */
@Component({
  selector: 'app-checkout-success-page',
  imports: [EmptyState, MatButtonModule, RouterLink, Spinner],
  template: `
    @if (failed()) {
      <app-empty-state
        icon="receipt_long"
        title="We couldn't open your order"
        message="If you completed the payment, your order will show up as Processing in My orders shortly."
      >
        <a mat-flat-button routerLink="/orders">View my orders</a>
      </app-empty-state>
    } @else {
      <app-spinner />
    }
  `,
})
export class CheckoutSuccessPage implements OnInit {
  private readonly payments = inject(PaymentsApi);
  private readonly router = inject(Router);

  /** Filled in by Stripe (query param, component input binding). */
  readonly session_id = input<string>();
  protected readonly failed = signal(false);

  ngOnInit(): void {
    const sessionId = this.session_id();
    if (!sessionId) {
      this.failed.set(true);
      return;
    }

    this.payments.session(sessionId).subscribe({
      // replaceUrl: Back shouldn't land on this hop again.
      next: ({ orderId }) =>
        void this.router.navigate(['/orders', orderId], { queryParams: { confirming: true }, replaceUrl: true }),
      error: () => this.failed.set(true),
    });
  }
}

/** Stripe's cancel_url. The order stays Pending (stock held) until it expires. */
@Component({
  selector: 'app-checkout-cancel-page',
  imports: [EmptyState, MatButtonModule, RouterLink],
  template: `
    <app-empty-state
      icon="hourglass_empty"
      title="Payment cancelled"
      message="Your order is saved and its items are held for a short while. You can pay for it from My orders before it expires."
    >
      <div class="flex gap-2">
        <a mat-flat-button routerLink="/orders" [queryParams]="{ status: 'Pending' }">Pay from My orders</a>
        <a mat-button routerLink="/cart">Back to cart</a>
      </div>
    </app-empty-state>
  `,
})
export class CheckoutCancelPage {}

import { Component, inject } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { RouterLink } from '@angular/router';
import { CartStore } from '../../core/cart/cart.store';
import { EmptyState } from '../../shared/states';

/** Stripe's success_url. The order is confirmed by Stripe's webhook, which may land a moment later. */
@Component({
  selector: 'app-checkout-success-page',
  imports: [EmptyState, MatButtonModule, RouterLink],
  template: `
    <app-empty-state
      icon="check_circle"
      title="Thank you! Payment received."
      message="We're confirming your order now — it moves to Processing within a few moments."
    >
      <div class="flex gap-2">
        <a mat-flat-button routerLink="/orders">View my orders</a>
        <a mat-button routerLink="/">Continue shopping</a>
      </div>
    </app-empty-state>
  `,
})
export class CheckoutSuccessPage {
  constructor() {
    // A confirmed order closes the cart server-side; refresh the badge.
    inject(CartStore).load().subscribe();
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

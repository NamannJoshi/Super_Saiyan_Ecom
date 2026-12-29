import { CurrencyPipe } from '@angular/common';
import { Component, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { MatRadioModule } from '@angular/material/radio';
import { Router, RouterLink } from '@angular/router';
import { switchMap } from 'rxjs';
import { AddressesApi } from '../../core/api/addresses.api';
import { OrdersApi } from '../../core/api/orders.api';
import { PaymentsApi } from '../../core/api/payments.api';
import { CartStore } from '../../core/cart/cart.store';
import { OrderDto, ShippingAddressReadDto, ShippingAddressWriteDto } from '../../core/models/dtos';
import { NotificationService } from '../../core/notify/notification.service';
import { AddressLines } from '../../shared/address-lines';
import { EmptyState, Spinner } from '../../shared/states';
import { AddressForm } from '../account/address-form';

/**
 * 1. pick or add a delivery address, 2. place the order (stock is reserved for 30 minutes),
 * 3. go to Stripe Checkout to pay. Stripe brings the browser back to /checkout/success or /cancel.
 */
@Component({
  selector: 'app-checkout-page',
  imports: [
    CurrencyPipe,
    FormsModule,
    MatButtonModule,
    MatIconModule,
    MatRadioModule,
    RouterLink,
    AddressForm,
    AddressLines,
    EmptyState,
    Spinner,
  ],
  template: `
    <h1 class="mb-6 text-3xl font-semibold tracking-tight">Checkout</h1>

    @if (!cart.cart() || addresses() === null) {
      <app-spinner />
    } @else if (cart.isEmpty()) {
      <app-empty-state icon="remove_shopping_cart" title="Your cart is empty">
        <a mat-flat-button routerLink="/">Back to the shop</a>
      </app-empty-state>
    } @else {
      <div class="grid gap-8 lg:grid-cols-[1fr_340px]">
        <section>
          <h2 class="mb-3 text-lg font-semibold">Delivery address</h2>

          @if (addresses()!.length) {
            <mat-radio-group [(ngModel)]="selectedAddressId" class="flex flex-col gap-3" aria-label="Delivery address">
              @for (address of addresses(); track address.id) {
                <label
                  class="flex cursor-pointer items-start gap-2 rounded-xl border p-3"
                  [style.border-color]="selectedAddressId() === address.id ? 'var(--mat-sys-primary)' : 'rgb(0 0 0 / 0.12)'"
                >
                  <mat-radio-button [value]="address.id" />
                  <app-address-lines [address]="address" />
                </label>
              }
            </mat-radio-group>
          }

          @if (addingAddress()) {
            <div class="mt-4 rounded-xl border border-black/10 p-4">
              <h3 class="mb-3 font-medium">New address</h3>
              <app-address-form [busy]="savingAddress()" (saved)="addAddress($event)" (cancelled)="addingAddress.set(false)" />
            </div>
          } @else {
            <button mat-stroked-button class="mt-4" (click)="addingAddress.set(true)">
              <mat-icon>add</mat-icon> Add a new address
            </button>
          }
        </section>

        <aside class="h-fit rounded-xl border border-black/10 p-5">
          <h2 class="mb-4 text-lg font-semibold">Order summary</h2>
          <ul class="mb-4 flex flex-col gap-2 text-sm">
            @for (line of cart.lines(); track line.productId) {
              <li class="flex justify-between gap-2">
                <span class="truncate">{{ line.quantity }} × {{ line.productTitle }}</span>
                <span class="shrink-0">{{ line.lineTotal | currency }}</span>
              </li>
            }
          </ul>
          <div class="mb-4 flex justify-between border-t border-black/10 pt-3 text-lg font-semibold">
            <span>Total</span><span>{{ cart.subTotal() | currency }}</span>
          </div>
          <button mat-flat-button class="w-full" [disabled]="!selectedAddressId() || placing()" (click)="placeOrder()">
            <mat-icon>lock</mat-icon>
            {{ placing() ? 'Redirecting to payment…' : 'Place order & pay' }}
          </button>
          <p class="mt-3 text-xs opacity-70">You'll pay securely on Stripe. Items are held for 30 minutes while you pay.</p>
        </aside>
      </div>
    }
  `,
})
export class CheckoutPage {
  protected readonly cart = inject(CartStore);
  private readonly addressesApi = inject(AddressesApi);
  private readonly orders = inject(OrdersApi);
  private readonly payments = inject(PaymentsApi);
  private readonly notify = inject(NotificationService);
  private readonly router = inject(Router);

  protected readonly addresses = signal<ShippingAddressReadDto[] | null>(null);
  protected readonly selectedAddressId = signal<string | null>(null);
  protected readonly addingAddress = signal(false);
  protected readonly savingAddress = signal(false);
  protected readonly placing = signal(false);
  protected readonly hasAddresses = computed(() => (this.addresses()?.length ?? 0) > 0);

  constructor() {
    this.cart.load().subscribe();
    this.addressesApi.mine().subscribe((list) => {
      this.addresses.set(list);
      this.selectedAddressId.set(list[0]?.id ?? null);
      this.addingAddress.set(list.length === 0);
    });
  }

  protected addAddress(payload: ShippingAddressWriteDto): void {
    this.savingAddress.set(true);
    this.addressesApi.create(payload).subscribe({
      next: (created) => {
        this.savingAddress.set(false);
        this.addresses.update((list) => [...(list ?? []), created]);
        this.selectedAddressId.set(created.id);
        this.addingAddress.set(false);
      },
      error: () => this.savingAddress.set(false),
    });
  }

  protected placeOrder(): void {
    const addressId = this.selectedAddressId();
    if (!addressId) return;

    this.placing.set(true);
    let order: OrderDto | null = null;

    this.orders
      .checkout(addressId)
      .pipe(
        switchMap((created) => {
          order = created;
          return this.payments.startCheckout(created.id);
        }),
      )
      .subscribe({
        // Leave the SPA for Stripe's hosted payment page.
        next: (url) => window.location.assign(url),
        error: () => {
          this.placing.set(false);
          // The order exists but payment didn't start: it can be paid from My orders until it expires.
          if (order) {
            this.notify.error(`Order ${order.orderNumber} was placed but payment couldn't start. Pay it from My orders.`);
            void this.router.navigate(['/orders']);
          }
        },
      });
  }
}

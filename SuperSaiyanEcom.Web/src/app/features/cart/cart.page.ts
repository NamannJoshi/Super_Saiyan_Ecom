import { CurrencyPipe } from '@angular/common';
import { Component, inject, signal } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { RouterLink } from '@angular/router';
import { filter, Observable, switchMap } from 'rxjs';
import { CartStore } from '../../core/cart/cart.store';
import { CartDto, CartItemDto } from '../../core/models/dtos';
import { ConfirmService } from '../../shared/confirm-dialog';
import { ProductImage } from '../../shared/product-image';
import { EmptyState, Spinner } from '../../shared/states';

@Component({
  selector: 'app-cart-page',
  imports: [CurrencyPipe, MatButtonModule, MatIconModule, RouterLink, ProductImage, EmptyState, Spinner],
  template: `
    <h1 class="mb-6 text-3xl font-semibold tracking-tight">Your cart</h1>

    @if (!cart.cart()) {
      <app-spinner />
    } @else if (cart.isEmpty()) {
      <app-empty-state icon="remove_shopping_cart" title="Your cart is empty" message="Find something you like in the shop.">
        <a mat-flat-button routerLink="/">Start shopping</a>
      </app-empty-state>
    } @else {
      <div class="grid gap-8 lg:grid-cols-[1fr_320px]">
        <ul class="flex flex-col divide-y divide-black/10" [class.opacity-60]="busy()">
          @for (line of cart.lines(); track line.productId) {
            <li class="flex gap-4 py-4">
              <a [routerLink]="['/products', line.productId]" class="shrink-0">
                <app-product-image [src]="line.imageUrl" [alt]="line.productTitle" class="h-24 w-24 rounded-lg" />
              </a>
              <div class="flex flex-1 flex-col gap-2">
                <div class="flex justify-between gap-4">
                  <a [routerLink]="['/products', line.productId]" class="font-medium no-underline hover:underline">{{ line.productTitle }}</a>
                  <span class="font-semibold">{{ line.lineTotal | currency }}</span>
                </div>
                <span class="text-sm opacity-70">{{ line.price | currency }} each</span>
                <div class="flex items-center gap-2">
                  <div class="flex items-center rounded-full border border-black/20">
                    <button mat-icon-button aria-label="Decrease quantity" [disabled]="busy()" (click)="setQuantity(line, line.quantity - 1)">
                      <mat-icon>{{ line.quantity === 1 ? 'delete' : 'remove' }}</mat-icon>
                    </button>
                    <span class="w-8 text-center tabular-nums">{{ line.quantity }}</span>
                    <button mat-icon-button aria-label="Increase quantity" [disabled]="busy()" (click)="setQuantity(line, line.quantity + 1)">
                      <mat-icon>add</mat-icon>
                    </button>
                  </div>
                  <button mat-button [disabled]="busy()" (click)="remove(line)">Remove</button>
                </div>
              </div>
            </li>
          }
        </ul>

        <aside class="h-fit rounded-xl border border-black/10 p-5">
          <h2 class="mb-4 text-lg font-semibold">Summary</h2>
          <div class="mb-1 flex justify-between">
            <span>Items</span><span>{{ cart.itemCount() }}</span>
          </div>
          <div class="mb-4 flex justify-between text-lg font-semibold">
            <span>Subtotal</span><span>{{ cart.subTotal() | currency }}</span>
          </div>
          <p class="mb-4 text-sm opacity-70">Prices and stock are confirmed when you place the order.</p>
          <a mat-flat-button routerLink="/checkout" class="w-full" [disabled]="busy()">Proceed to checkout</a>
          <button mat-button class="mt-2 w-full" [disabled]="busy()" (click)="clear()">Empty cart</button>
        </aside>
      </div>
    }
  `,
})
export class CartPage {
  protected readonly cart = inject(CartStore);
  private readonly confirm = inject(ConfirmService);
  protected readonly busy = signal(false);

  constructor() {
    // Prices may have changed since the badge was loaded.
    this.cart.load().subscribe();
  }

  protected setQuantity(line: CartItemDto, quantity: number): void {
    this.run(this.cart.setQuantity(line.productId, quantity)); // 0 removes the line
  }

  protected remove(line: CartItemDto): void {
    this.run(this.cart.remove(line.productId));
  }

  protected clear(): void {
    this.confirm
      .ask({ title: 'Empty your cart?', message: 'Every item will be removed.', confirmText: 'Empty cart' })
      .pipe(filter(Boolean))
      .subscribe(() => this.run(this.cart.clear()));
  }

  private run(action: Observable<CartDto>): void {
    this.busy.set(true);
    action.subscribe({ next: () => this.busy.set(false), error: () => this.busy.set(false) });
  }
}

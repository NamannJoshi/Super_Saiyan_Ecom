import { CurrencyPipe, NgTemplateOutlet } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import { Component, computed, inject, input, linkedSignal, signal } from '@angular/core';
import { toObservable, toSignal } from '@angular/core/rxjs-interop';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { Router, RouterLink } from '@angular/router';
import { catchError, map, of, startWith, switchMap } from 'rxjs';
import { ProductsApi } from '../../core/api/products.api';
import { AuthStore } from '../../core/auth/auth.store';
import { CartStore } from '../../core/cart/cart.store';
import { ProductDetailDto, ProductReadDto } from '../../core/models/dtos';
import { NotificationService } from '../../core/notify/notification.service';
import { ProductCard } from '../../shared/product-card';
import { ProductImage } from '../../shared/product-image';
import { EmptyState, Spinner } from '../../shared/states';
import { ProductReviews } from './product-reviews';

type ProductState =
  | { kind: 'loading' }
  | { kind: 'loaded'; product: ProductDetailDto }
  | { kind: 'not-found' }
  | { kind: 'error' };

@Component({
  selector: 'app-product-detail-page',
  imports: [CurrencyPipe, MatButtonModule, MatIconModule, RouterLink, NgTemplateOutlet, ProductCard, ProductImage, ProductReviews, Spinner, EmptyState],
  template: `
    @switch (state().kind) {
      @case ('loading') {
        <app-spinner />
      }
      @case ('not-found') {
        <app-empty-state icon="search_off" title="Product not found" message="It may have been removed.">
          <a mat-flat-button routerLink="/">Back to the shop</a>
        </app-empty-state>
      }
      @case ('error') {
        <app-empty-state icon="cloud_off" title="Couldn't load this product">
          <a mat-stroked-button routerLink="/">Back to the shop</a>
        </app-empty-state>
      }
      @case ('loaded') {
        @let p = product()!;
        <a routerLink="/" class="mb-4 inline-flex items-center gap-1 text-sm opacity-70 no-underline hover:opacity-100">
          <mat-icon class="!text-base">arrow_back</mat-icon> Back to shop
        </a>

        <div class="grid gap-8 md:grid-cols-2">
          <!-- Gallery -->
          <div class="flex flex-col gap-3">
            <app-product-image [src]="p.imageUrls[selectedImage()]" [alt]="p.title" class="aspect-square rounded-xl" />
            @if (p.imageUrls.length > 1) {
              <div class="flex gap-2 overflow-x-auto">
                @for (url of p.imageUrls; track $index) {
                  <button
                    type="button"
                    class="h-16 w-16 shrink-0 overflow-hidden rounded-lg border-2"
                    [class.border-transparent]="$index !== selectedImage()"
                    [style.border-color]="$index === selectedImage() ? 'var(--mat-sys-primary)' : null"
                    (click)="selectedImage.set($index)"
                    [attr.aria-label]="'Show image ' + ($index + 1)"
                  >
                    <app-product-image [src]="url" class="h-full w-full" />
                  </button>
                }
              </div>
            }
          </div>

          <!-- Details -->
          <div class="flex flex-col gap-4">
            @if (p.categoryName) {
              <span class="text-sm uppercase tracking-wide opacity-60">{{ p.categoryName }}</span>
            }
            <h1 class="text-3xl font-semibold tracking-tight">{{ p.title }}</h1>
            <p class="text-2xl font-semibold">{{ p.price | currency }}</p>

            @if (!p.isActive) {
              <p class="font-medium text-red-700">This product is currently unavailable.</p>
            } @else if (p.quantityInStock === 0) {
              <p class="font-medium text-red-700">Out of stock</p>
            } @else {
              <p class="text-sm" [class.text-amber-700]="p.quantityInStock <= 5">
                {{ p.quantityInStock <= 5 ? 'Only ' + p.quantityInStock + ' left' : 'In stock' }}
              </p>

              <div class="flex items-center gap-3">
                <div class="flex items-center rounded-full border border-black/20">
                  <button mat-icon-button aria-label="Decrease quantity" [disabled]="quantity() <= 1" (click)="quantity.set(quantity() - 1)">
                    <mat-icon>remove</mat-icon>
                  </button>
                  <span class="w-8 text-center tabular-nums" aria-live="polite">{{ quantity() }}</span>
                  <button
                    mat-icon-button
                    aria-label="Increase quantity"
                    [disabled]="quantity() >= p.quantityInStock"
                    (click)="quantity.set(quantity() + 1)"
                  >
                    <mat-icon>add</mat-icon>
                  </button>
                </div>

                <button mat-flat-button class="flex-1" [disabled]="adding()" (click)="addToCart(p)">
                  <mat-icon>add_shopping_cart</mat-icon>
                  {{ adding() ? 'Adding…' : 'Add to cart' }}
                </button>
              </div>
            }

            @if (p.description) {
              <div class="border-t border-black/10 pt-4">
                <h2 class="mb-2 font-medium">Description</h2>
                <p class="whitespace-pre-line leading-relaxed opacity-80">{{ p.description }}</p>
              </div>
            }
          </div>
        </div>

        <ng-container
          [ngTemplateOutlet]="productRow"
          [ngTemplateOutletContext]="{ title: 'Frequently bought together', products: p.frequentlyBoughtTogether }"
        />
        <ng-container
          [ngTemplateOutlet]="productRow"
          [ngTemplateOutletContext]="{ title: 'Similar products', products: p.similarProducts }"
        />

        <app-product-reviews [productId]="p.id" class="mt-12 block" />
      }
    }

    <ng-template #productRow let-title="title" let-products="products">
      @if (products.length > 0) {
        <section class="mt-12">
          <h2 class="mb-4 text-xl font-semibold">{{ title }}</h2>
          <div class="flex gap-4 overflow-x-auto pb-2">
            @for (item of products; track item.id) {
              <app-product-card [product]="item" class="w-48 shrink-0" />
            }
          </div>
        </section>
      }
    </ng-template>
  `,
})
export class ProductDetailPage {
  private readonly api = inject(ProductsApi);
  private readonly auth = inject(AuthStore);
  private readonly cart = inject(CartStore);
  private readonly notify = inject(NotificationService);
  private readonly router = inject(Router);

  /** Route param :id (component input binding). */
  readonly id = input.required<string>();

  protected readonly state = toSignal(
    toObservable(this.id).pipe(
      switchMap((id) =>
        this.api.get(id).pipe(
          map((product): ProductState => ({ kind: 'loaded', product })),
          catchError((err: unknown) =>
            of<ProductState>(err instanceof HttpErrorResponse && err.status === 404 ? { kind: 'not-found' } : { kind: 'error' }),
          ),
          startWith<ProductState>({ kind: 'loading' }),
        ),
      ),
    ),
    { initialValue: { kind: 'loading' } as ProductState },
  );

  protected readonly product = computed(() => {
    const state = this.state();
    return state.kind === 'loaded' ? state.product : null;
  });

  // Both reset when another product is opened.
  protected readonly selectedImage = linkedSignal({ source: this.id, computation: () => 0 });
  protected readonly quantity = linkedSignal({ source: this.id, computation: () => 1 });
  protected readonly adding = signal(false);

  protected addToCart(product: ProductReadDto): void {
    // The cart lives on the server and needs an account: sign in first, then come back here.
    if (!this.auth.isAuthenticated()) {
      void this.router.navigate(['/login'], { queryParams: { returnUrl: `/products/${product.id}` } });
      return;
    }

    this.adding.set(true);
    this.cart.add(product.id, this.quantity()).subscribe({
      next: () => {
        this.adding.set(false);
        this.notify.success(`Added ${this.quantity()} × ${product.title} to your cart.`);
      },
      error: () => this.adding.set(false), // the interceptor already explained why
    });
  }
}

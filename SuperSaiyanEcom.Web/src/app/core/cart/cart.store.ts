import { computed, effect, inject, Injectable, signal, untracked } from '@angular/core';
import { Observable, switchMap, tap } from 'rxjs';
import { CartApi } from '../api/cart.api';
import { AuthStore } from '../auth/auth.store';
import { CartDto } from '../models/dtos';

/** The signed-in user's cart, shared by the header badge, the cart page and checkout. */
@Injectable({ providedIn: 'root' })
export class CartStore {
  private readonly api = inject(CartApi);
  private readonly auth = inject(AuthStore);

  private readonly _cart = signal<CartDto | null>(null);
  readonly cart = this._cart.asReadonly();
  readonly lines = computed(() => this._cart()?.cartItems.items ?? []);
  readonly itemCount = computed(() => this.lines().reduce((sum, line) => sum + line.quantity, 0));
  readonly subTotal = computed(() => this._cart()?.subTotal ?? 0);
  readonly isEmpty = computed(() => this.lines().length === 0);

  constructor() {
    // Follow the session: load on sign-in, forget on sign-out.
    effect(() => {
      const signedIn = this.auth.isAuthenticated();
      untracked(() => (signedIn ? this.load().subscribe() : this._cart.set(null)));
    });
  }

  load(): Observable<CartDto> {
    return this.api.get().pipe(tap((cart) => this._cart.set(cart)));
  }

  add(productId: string, quantity: number): Observable<CartDto> {
    return this.api.addItem({ productId, quantity }).pipe(switchMap(() => this.load()));
  }

  setQuantity(productId: string, quantity: number): Observable<CartDto> {
    return this.api.setQuantity({ productId, quantity }).pipe(switchMap(() => this.load()));
  }

  remove(productId: string): Observable<CartDto> {
    return this.api.removeItem(productId).pipe(switchMap(() => this.load()));
  }

  clear(): Observable<CartDto> {
    return this.api.clear().pipe(switchMap(() => this.load()));
  }
}

import { HttpClient, HttpParams } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { CartDto, CartWriteDto } from '../models/dtos';

@Injectable({ providedIn: 'root' })
export class CartApi {
  private readonly http = inject(HttpClient);
  private readonly base = '/api/cart';

  /** An empty cart (no lines) if the user has none yet. pageSize is capped at 50 by the API. */
  get(page = 1, pageSize = 50): Observable<CartDto> {
    return this.http.get<CartDto>(this.base, { params: new HttpParams().set('page', page).set('pageSize', pageSize) });
  }

  addItem(payload: CartWriteDto): Observable<void> {
    return this.http.post<void>(`${this.base}/items`, payload);
  }

  /** Quantity 0 removes the line. */
  setQuantity(payload: CartWriteDto): Observable<void> {
    return this.http.put<void>(`${this.base}/items`, payload);
  }

  removeItem(productId: string): Observable<void> {
    return this.http.delete<void>(`${this.base}/items/${productId}`);
  }

  clear(): Observable<void> {
    return this.http.delete<void>(this.base);
  }
}

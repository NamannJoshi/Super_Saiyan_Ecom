import { HttpClient, HttpParams } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { silent } from '../http/http-context';
import { OrderDto, OrderStatus, PagedResult } from '../models/dtos';

@Injectable({ providedIn: 'root' })
export class OrdersApi {
  private readonly http = inject(HttpClient);
  private readonly base = '/api/orders';

  /** The signed-in user's orders, newest first. */
  mine(status: OrderStatus | null, page: number, pageSize: number): Observable<PagedResult<OrderDto>> {
    return this.http.get<PagedResult<OrderDto>>(this.base, { params: pageParams(status, page, pageSize) });
  }

  /** One order; owner or admin (404 otherwise). The caller shows the error. */
  get(orderId: string): Observable<OrderDto> {
    return this.http.get<OrderDto>(`${this.base}/${orderId}`, { context: silent() });
  }

  /** Admin: every user's orders. */
  all(status: OrderStatus | null, page: number, pageSize: number): Observable<PagedResult<OrderDto>> {
    return this.http.get<PagedResult<OrderDto>>(`${this.base}/all`, { params: pageParams(status, page, pageSize) });
  }

  /** Turns the cart into a Pending order (stock reserved until expiresAt). */
  checkout(shippingAddressId: string): Observable<OrderDto> {
    return this.http.post<OrderDto>(`${this.base}/checkout`, { shippingAddressId });
  }

  /** Owner or admin; only Pending orders. */
  cancel(orderId: string): Observable<void> {
    return this.http.post<void>(`${this.base}/${orderId}/cancel`, null);
  }

  /** Admin: Processing -> Shipping -> Delivered. */
  updateStatus(orderId: string, status: OrderStatus): Observable<void> {
    return this.http.put<void>(`${this.base}/${orderId}/status`, { status });
  }

  /** Admin: only Pending or Cancelled orders. */
  delete(orderId: string): Observable<void> {
    return this.http.delete<void>(`${this.base}/${orderId}`);
  }
}

function pageParams(status: OrderStatus | null, page: number, pageSize: number): HttpParams {
  let params = new HttpParams().set('page', page).set('pageSize', pageSize);
  if (status) params = params.set('status', status);
  return params;
}

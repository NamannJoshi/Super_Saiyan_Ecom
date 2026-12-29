import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { map, Observable } from 'rxjs';

@Injectable({ providedIn: 'root' })
export class PaymentsApi {
  private readonly http = inject(HttpClient);

  /** Starts a Stripe Checkout session for a Pending order; resolves to the URL to send the browser to. */
  startCheckout(orderId: string): Observable<string> {
    // The API returns the bare string, which ASP.NET writes as text/plain (JSON-quoted if a JSON
    // formatter ever picks it up instead), so read text and accept both forms.
    return this.http
      .post('/api/payments/initialize-payment', { orderId }, { responseType: 'text' })
      .pipe(map((body) => (body.startsWith('"') ? (JSON.parse(body) as string) : body)));
  }
}

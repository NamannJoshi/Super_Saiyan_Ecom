import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { map, Observable } from 'rxjs';
import { silent } from '../http/http-context';
import { CheckoutSessionDto } from '../models/dtos';

@Injectable({ providedIn: 'root' })
export class PaymentsApi {
  private readonly http = inject(HttpClient);

  /** The order paid for through the session Stripe put in the success URL. The caller shows the error. */
  session(sessionId: string): Observable<CheckoutSessionDto> {
    return this.http.get<CheckoutSessionDto>(`/api/payments/session/${encodeURIComponent(sessionId)}`, { context: silent() });
  }

  /** Starts a Stripe Checkout session for a Pending order; resolves to the URL to send the browser to. */
  startCheckout(orderId: string): Observable<string> {
    // The API returns the bare string, which ASP.NET writes as text/plain (JSON-quoted if a JSON
    // formatter ever picks it up instead), so read text and accept both forms.
    return this.http
      .post('/api/payments/initialize-payment', { orderId }, { responseType: 'text' })
      .pipe(map((body) => (body.startsWith('"') ? (JSON.parse(body) as string) : body)));
  }
}

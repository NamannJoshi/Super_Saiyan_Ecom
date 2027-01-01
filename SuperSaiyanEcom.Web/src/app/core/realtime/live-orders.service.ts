import { computed, effect, inject, Injectable, InjectionToken, untracked } from '@angular/core';
import { Router } from '@angular/router';
import { firstValueFrom, Observable, Subject } from 'rxjs';
import { AuthService } from '../auth/auth.service';
import { AuthStore } from '../auth/auth.store';
import { OrderStatus } from '../models/dtos';
import { NotificationService } from '../notify/notification.service';

// Mirrors SignalROrderBroadcaster in the API.
interface OrderChangedMessage {
  orderId: string;
  status: OrderStatus;
}

interface AdminAlertMessage {
  type: 'NewPaidOrder' | 'PaymentNeedsReview';
  orderId: string;
  orderNumber: string;
}

/** The part of SignalR's HubConnection used here. */
export interface OrderHubConnection {
  on(method: string, handler: (message: never) => void): void;
  onclose(callback: () => void): void;
  start(): Promise<void>;
  stop(): Promise<void>;
}

/** Replaced in tests. SignalR is imported on demand so it stays out of the initial bundle. */
export const ORDER_HUB_FACTORY = new InjectionToken<() => Promise<OrderHubConnection>>(
  'ORDER_HUB_FACTORY',
  {
    providedIn: 'root',
    factory: () => async () => {
      const { HubConnectionBuilder, LogLevel } = await import('@microsoft/signalr');
      // Failures are expected (offline, deploys) and retried below, so they are not worth console noise.
      return new HubConnectionBuilder()
        .withUrl('/api/hubs/orders')
        .configureLogging(LogLevel.Critical)
        .build();
    },
  },
);

const MAX_RETRY_MS = 30_000;
/** A connection that lasted this long was healthy: the next retry starts from the shortest delay. */
const HEALTHY_MS = 60_000;

/**
 * Live order updates while someone is signed in. A push only says "this order changed"; pages re-read
 * it from the API, so a missed push never leaves wrong data once the page is reloaded.
 */
@Injectable({ providedIn: 'root' })
export class LiveOrders {
  private readonly auth = inject(AuthService);
  private readonly store = inject(AuthStore);
  private readonly notify = inject(NotificationService);
  private readonly router = inject(Router);
  private readonly createConnection = inject(ORDER_HUB_FACTORY);

  private readonly _changes = new Subject<string | null>();
  /** Id of an order that changed, or null after (re)connecting: anything may have changed meanwhile. */
  readonly changes$: Observable<string | null> = this._changes.asObservable();

  constructor() {
    // By id, so re-reading the same user doesn't reconnect.
    const userId = computed(() => this.store.user()?.id ?? null);

    effect((onCleanup) => {
      if (!userId()) return;

      const session = new AbortController();
      onCleanup(() => session.abort());
      untracked(() => void this.keepConnected(session.signal));
    });
  }

  // Not SignalR's withAutomaticReconnect: the server closes a connection when its access token expires,
  // and SignalR's own requests bypass our interceptors, so the cookie has to be renewed first.
  private async keepConnected(session: AbortSignal): Promise<void> {
    for (let attempt = 0; !session.aborted; attempt++) {
      if (attempt > 0) {
        await delay(retryDelay(attempt), session);
        if (session.aborted) return;
        try {
          // Renews an expired cookie. If the session is over this signs out, which aborts `session`.
          await firstValueFrom(this.auth.reloadUser());
        } catch {
          continue;
        }
        if (session.aborted) return;
      }

      const startedAt = Date.now();
      try {
        await this.connectUntilClosed(session);
      } catch {
        // Couldn't connect: retry.
      }
      if (Date.now() - startedAt >= HEALTHY_MS) attempt = 0;
    }
  }

  private async connectUntilClosed(session: AbortSignal): Promise<void> {
    const connection = await this.createConnection();
    if (session.aborted) return;

    connection.on('orderChanged', (message: OrderChangedMessage) => {
      if (!session.aborted) this._changes.next(message.orderId);
    });
    connection.on('adminAlert', (message: AdminAlertMessage) => {
      if (!session.aborted) this.showAlert(message);
    });
    const closed = new Promise<void>((resolve) => connection.onclose(() => resolve()));

    const stop = () => void connection.stop().catch(() => undefined);
    session.addEventListener('abort', stop, { once: true });
    try {
      await connection.start();
      if (session.aborted) return;
      this._changes.next(null);
      await closed;
    } finally {
      session.removeEventListener('abort', stop);
    }
  }

  private showAlert({ type, orderId, orderNumber }: AdminAlertMessage): void {
    const view = () => void this.router.navigate(['/orders', orderId]);

    if (type === 'PaymentNeedsReview') {
      this.notify.action(
        `${orderNumber} was paid but couldn't be confirmed. Review the payment.`,
        'View',
        view,
        15_000,
      );
    } else {
      this.notify.action(`New paid order ${orderNumber}`, 'View', view);
    }
  }
}

/** 1s, 2s, 4s… up to 30s, with jitter so browsers don't all return at once after a deploy. */
function retryDelay(attempt: number): number {
  const base = Math.min(1000 * 2 ** (attempt - 1), MAX_RETRY_MS);
  return base * (0.75 + Math.random() * 0.5);
}

function delay(ms: number, signal: AbortSignal): Promise<void> {
  return new Promise((resolve) => {
    const done = () => {
      clearTimeout(timer);
      signal.removeEventListener('abort', done);
      resolve();
    };
    const timer = setTimeout(done, ms);
    signal.addEventListener('abort', done);
  });
}

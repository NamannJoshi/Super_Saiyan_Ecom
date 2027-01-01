import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { of, throwError } from 'rxjs';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { AuthService } from '../auth/auth.service';
import { AuthStore } from '../auth/auth.store';
import { UserReadDto } from '../models/dtos';
import { NotificationService } from '../notify/notification.service';
import { LiveOrders, ORDER_HUB_FACTORY, OrderHubConnection } from './live-orders.service';

const user = (id: string): UserReadDto => ({
  id,
  username: 'Goku',
  email: 'goku@example.com',
  profileImageUrl: null,
  role: 'User',
  createdAt: '2026-01-01T00:00:00Z',
  updatedAt: null,
});

class FakeConnection implements OrderHubConnection {
  private readonly handlers = new Map<string, (message: never) => void>();
  private closed: () => void = () => undefined;
  readonly start = vi.fn(async () => undefined);
  readonly stop = vi.fn(async () => this.closed());

  on(method: string, handler: (message: never) => void): void {
    this.handlers.set(method, handler);
  }
  onclose(callback: () => void): void {
    this.closed = callback;
  }
  push(method: string, message: unknown): void {
    this.handlers.get(method)?.(message as never);
  }
  drop(): void {
    this.closed();
  }
}

describe('LiveOrders', () => {
  let connections: FakeConnection[];
  let store: AuthStore;
  let seen: (string | null)[];
  const reloadUser = vi.fn();
  const action = vi.fn();

  const settle = async (ms = 0) => {
    TestBed.tick();
    await vi.advanceTimersByTimeAsync(ms);
  };

  beforeEach(() => {
    vi.useFakeTimers();
    connections = [];
    seen = [];
    reloadUser.mockReset().mockReturnValue(of(user('u1')));
    action.mockReset();
    TestBed.configureTestingModule({
      providers: [
        provideRouter([]),
        { provide: AuthService, useValue: { reloadUser } },
        { provide: NotificationService, useValue: { action } },
        {
          provide: ORDER_HUB_FACTORY,
          useValue: async () => {
            const connection = new FakeConnection();
            connections.push(connection);
            return connection;
          },
        },
      ],
    });
    store = TestBed.inject(AuthStore);
    TestBed.inject(LiveOrders).changes$.subscribe((change) => seen.push(change));
  });

  afterEach(() => {
    store.clear();
    TestBed.tick();
    vi.useRealTimers();
  });

  it('connects only while signed in', async () => {
    await settle();
    expect(connections).toHaveLength(0);

    store.setUser(user('u1'));
    await settle();
    expect(connections).toHaveLength(1);

    store.clear();
    await settle(120_000);
    expect(connections[0].stop).toHaveBeenCalled();
    expect(connections).toHaveLength(1);
  });

  it('keeps the connection when the same user is re-read, and replaces it for another user', async () => {
    store.setUser(user('u1'));
    await settle();
    store.setUser(user('u1'));
    await settle();
    expect(connections).toHaveLength(1);

    store.setUser(user('u2'));
    await settle();
    expect(connections[0].stop).toHaveBeenCalled();
    expect(connections).toHaveLength(2);
  });

  it('reports a resync on connecting, then the orders that change', async () => {
    store.setUser(user('u1'));
    await settle();
    connections[0].push('orderChanged', { orderId: 'o1', status: 'Shipping' });
    expect(seen).toEqual([null, 'o1']);
  });

  it('renews the session before reconnecting, then reports a resync', async () => {
    store.setUser(user('u1'));
    await settle();
    connections[0].drop();
    await settle(2000);

    expect(reloadUser).toHaveBeenCalledTimes(1);
    expect(connections).toHaveLength(2);
    expect(seen).toEqual([null, null]);
  });

  it('keeps retrying while the API is unreachable', async () => {
    store.setUser(user('u1'));
    await settle();
    reloadUser.mockReturnValueOnce(throwError(() => new Error('offline')));
    connections[0].drop();
    await settle(10_000);

    expect(reloadUser).toHaveBeenCalledTimes(2);
    expect(connections).toHaveLength(2);
  });

  it('shows admin alerts', async () => {
    store.setUser(user('u1'));
    await settle();
    connections[0].push('adminAlert', {
      type: 'NewPaidOrder',
      orderId: 'o1',
      orderNumber: 'ORD-1',
    });
    expect(action).toHaveBeenCalledWith('New paid order ORD-1', 'View', expect.any(Function));
  });
});

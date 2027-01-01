import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { App } from './app';
import { AuthStore } from './core/auth/auth.store';
import { UserReadDto } from './core/models/dtos';
import { ORDER_HUB_FACTORY } from './core/realtime/live-orders.service';

const user = (role: UserReadDto['role']): UserReadDto => ({
  id: 'u1',
  username: 'Goku',
  email: 'goku@example.com',
  profileImageUrl: null,
  role,
  createdAt: '2026-01-01T00:00:00Z',
  updatedAt: null,
});

describe('App shell', () => {
  let store: AuthStore;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      imports: [App],
      providers: [
        provideRouter([]),
        provideHttpClient(),
        provideHttpClientTesting(),
        // Never connects.
        { provide: ORDER_HUB_FACTORY, useValue: () => new Promise(() => undefined) },
      ],
    });
    store = TestBed.inject(AuthStore);
    http = TestBed.inject(HttpTestingController);
  });

  async function render(): Promise<HTMLElement> {
    const fixture = TestBed.createComponent(App);
    await fixture.whenStable();
    // A signed-in shell loads the cart for its badge.
    for (const req of http.match((r) => r.url === '/api/cart')) {
      req.flush({ userId: 'u1', status: 'Active', shippingAddressId: null, subTotal: 0, cartItems: { items: [], page: 1, pageSize: 50, totalCount: 0, totalPages: 0 } });
    }
    await fixture.whenStable();
    return fixture.nativeElement as HTMLElement;
  }

  it('offers sign-in to anonymous visitors and hides the admin link', async () => {
    store.clear();
    const el = await render();
    expect(el.textContent).toContain('Sign in');
    expect(el.querySelector('a[href="/admin"]')).toBeNull();
  });

  it('shows the account menu but no admin link to a regular user', async () => {
    store.setUser(user('User'));
    const el = await render();
    expect(el.textContent).toContain('Goku');
    expect(el.querySelector('a[href="/cart"]')).not.toBeNull();
    expect(el.querySelector('a[href="/admin"]')).toBeNull();
  });

  it('shows the admin link to an admin', async () => {
    store.setUser(user('Admin'));
    const el = await render();
    expect(el.querySelector('a[href="/admin"]')).not.toBeNull();
  });
});

import { HttpClient, provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting, TestRequest } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { AuthStore } from '../auth/auth.store';
import { AuthResponse, UserReadDto } from '../models/dtos';
import { NotificationService } from '../notify/notification.service';
import { apiInterceptor } from './api.interceptor';
import { errorInterceptor } from './error.interceptor';
import { silent } from './http-context';

const user: UserReadDto = {
  id: 'u1',
  username: 'Gohan',
  email: 'gohan@example.com',
  profileImageUrl: null,
  role: 'User',
  createdAt: '2026-01-01T00:00:00Z',
  updatedAt: null,
};
const refreshed: AuthResponse = { expiresAt: '2030-01-01T00:00:00Z', user };
const unauthorized = { status: 401, statusText: 'Unauthorized' };

describe('errorInterceptor', () => {
  let http: HttpClient;
  let backend: HttpTestingController;
  let store: AuthStore;
  let navigate: ReturnType<typeof vi.spyOn>;
  let notify: { error: ReturnType<typeof vi.fn>; success: ReturnType<typeof vi.fn> };

  beforeEach(() => {
    localStorage.clear();
    notify = { error: vi.fn(), success: vi.fn() };

    TestBed.configureTestingModule({
      providers: [
        provideRouter([]),
        provideHttpClient(withInterceptors([apiInterceptor, errorInterceptor])),
        provideHttpClientTesting(),
        { provide: NotificationService, useValue: notify },
      ],
    });

    http = TestBed.inject(HttpClient);
    backend = TestBed.inject(HttpTestingController);
    store = TestBed.inject(AuthStore);
    navigate = vi.spyOn(TestBed.inject(Router), 'navigate').mockResolvedValue(true);
    store.setUser(user);
  });

  afterEach(() => backend.verify());

  // The refresh runs inside a promise, so its request appears a few microtasks later.
  const next = (url: string): Promise<TestRequest> => vi.waitFor(() => backend.expectOne(url));

  it('sends cookies and the CSRF header with API calls', () => {
    http.post('/api/cart/items', {}).subscribe();
    const req = backend.expectOne('/api/cart/items');
    expect(req.request.withCredentials).toBe(true);
    expect(req.request.headers.get('X-Requested-With')).toBe('XMLHttpRequest');
    req.flush(null);
  });

  it('refreshes once for a burst of 401s and replays every request', async () => {
    const results: string[] = [];
    http.get<string>('/api/cart').subscribe((v) => results.push(`cart:${v}`));
    http.get<string>('/api/orders').subscribe((v) => results.push(`orders:${v}`));

    backend.expectOne('/api/cart').flush(null, unauthorized);
    backend.expectOne('/api/orders').flush(null, unauthorized);

    (await next('/api/auth/refresh')).flush(refreshed);
    backend.expectNone('/api/auth/refresh'); // single-flight

    (await next('/api/cart')).flush('ok');
    (await next('/api/orders')).flush('ok');

    expect(results.sort()).toEqual(['cart:ok', 'orders:ok']);
    expect(store.isAuthenticated()).toBe(true);
    expect(navigate).not.toHaveBeenCalled();
  });

  it('ends the session and sends the user to login when the refresh fails', async () => {
    let failed = false;
    http.get('/api/cart').subscribe({ error: () => (failed = true) });

    backend.expectOne('/api/cart').flush(null, unauthorized);
    (await next('/api/auth/refresh')).flush(null, unauthorized);

    await vi.waitFor(() => expect(failed).toBe(true));
    expect(store.status()).toBe('anonymous');
    expect(navigate).toHaveBeenCalledWith(['/login'], expect.objectContaining({ queryParams: expect.any(Object) }));
  });

  it('does not refresh a second time if the replayed request is still unauthorized', async () => {
    http.get('/api/cart').subscribe({ error: () => undefined });

    backend.expectOne('/api/cart').flush(null, unauthorized);
    (await next('/api/auth/refresh')).flush(refreshed);
    (await next('/api/cart')).flush(null, unauthorized);

    backend.expectNone('/api/auth/refresh');
    expect(store.status()).toBe('anonymous');
  });

  it('treats a 401 from login as bad credentials, not an expired session', () => {
    store.clear();
    http.post('/api/auth/login', {}, { context: silent() }).subscribe({ error: () => undefined });
    backend.expectOne('/api/auth/login').flush(null, unauthorized);

    backend.expectNone('/api/auth/refresh');
    expect(navigate).not.toHaveBeenCalled();
    expect(notify.error).not.toHaveBeenCalled();
  });

  it('restores silently: no redirect or toast when a silent request cannot be refreshed', async () => {
    http.get('/api/auth/me', { context: silent() }).subscribe({ error: () => undefined });

    backend.expectOne('/api/auth/me').flush(null, unauthorized);
    (await next('/api/auth/refresh')).flush(null, unauthorized);

    await vi.waitFor(() => expect(store.status()).toBe('anonymous'));
    expect(navigate).not.toHaveBeenCalled();
    expect(notify.error).not.toHaveBeenCalled();
  });

  it('adopts a rotation another tab just made instead of rotating again', async () => {
    localStorage.setItem('sse.auth.lastRotation', String(Date.now()));
    http.get<string>('/api/cart').subscribe();

    backend.expectOne('/api/cart').flush(null, unauthorized);
    (await next('/api/auth/me')).flush(user);
    backend.expectNone('/api/auth/refresh');
    (await next('/api/cart')).flush('ok');
  });

  it('reports rate limiting with the Retry-After delay', () => {
    http.get('/api/products').subscribe({ error: () => undefined });
    backend.expectOne('/api/products').flush(null, { status: 429, statusText: 'Too Many Requests', headers: { 'Retry-After': '12' } });
    expect(notify.error).toHaveBeenCalledWith('Too many requests. Please try again in 12s.');
  });
});

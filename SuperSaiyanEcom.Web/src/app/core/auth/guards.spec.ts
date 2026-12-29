import { TestBed } from '@angular/core/testing';
import { CanMatchFn, GuardResult, PartialMatchRouteSnapshot, provideRouter, Route, Router, UrlSegment, UrlTree } from '@angular/router';
import { firstValueFrom, Observable } from 'rxjs';
import { UserReadDto } from '../models/dtos';
import { AuthStore } from './auth.store';
import { authGuard, guestGuard, roleGuard } from './guards';

const user = (role: UserReadDto['role']): UserReadDto => ({
  id: 'u1',
  username: 'Vegeta',
  email: 'vegeta@example.com',
  profileImageUrl: null,
  role,
  createdAt: '2026-01-01T00:00:00Z',
  updatedAt: null,
});

describe('route guards', () => {
  let store: AuthStore;
  let router: Router;

  beforeEach(() => {
    TestBed.configureTestingModule({ providers: [provideRouter([])] });
    store = TestBed.inject(AuthStore);
    router = TestBed.inject(Router);
  });

  const snapshot = (queryParams: Record<string, string> = {}) => ({ queryParams }) as unknown as PartialMatchRouteSnapshot;

  /** Runs a canMatch guard for /<path> and returns its decision, a URL string for redirects. */
  async function run(
    guard: CanMatchFn,
    path: string,
    data?: Route['data'],
    queryParams?: Record<string, string>,
  ): Promise<true | false | string> {
    const segments = path.split('/').map((p) => new UrlSegment(p, {}));
    const result$ = TestBed.runInInjectionContext(() => guard({ path, data }, segments, snapshot(queryParams))) as Observable<GuardResult>;
    const decision = firstValueFrom(result$);
    TestBed.tick(); // toObservable(status) emits through an effect
    const value = await decision;
    return value instanceof UrlTree ? router.serializeUrl(value) : (value as boolean);
  }

  describe('authGuard', () => {
    it('sends anonymous visitors to login with a way back', async () => {
      store.clear();
      expect(await run(authGuard, 'cart')).toBe('/login?returnUrl=%2Fcart');
    });

    it('keeps the query string in the way back', async () => {
      store.clear();
      expect(await run(authGuard, 'orders', undefined, { status: 'Pending' })).toBe('/login?returnUrl=%2Forders%3Fstatus%3DPending');
    });

    it('lets signed-in users through', async () => {
      store.setUser(user('User'));
      expect(await run(authGuard, 'cart')).toBe(true);
    });

    it('waits for the startup session check instead of deciding on "unknown"', async () => {
      const segments = [new UrlSegment('orders', {})];
      const result$ = TestBed.runInInjectionContext(() => authGuard({ path: 'orders' }, segments, snapshot())) as Observable<GuardResult>;
      let decided: GuardResult | undefined;
      result$.subscribe((v) => (decided = v));

      TestBed.tick();
      expect(decided).toBeUndefined(); // still 'unknown'

      store.setUser(user('User'));
      TestBed.tick();
      expect(decided).toBe(true);
    });
  });

  describe('roleGuard', () => {
    const adminOnly = { roles: ['Admin'] };

    it('lets an admin into admin routes', async () => {
      store.setUser(user('Admin'));
      expect(await run(roleGuard, 'admin', adminOnly)).toBe(true);
    });

    it('sends a regular user to /forbidden', async () => {
      store.setUser(user('User'));
      expect(await run(roleGuard, 'admin', adminOnly)).toBe('/forbidden');
    });

    it('sends anonymous visitors to login first', async () => {
      store.clear();
      expect(await run(roleGuard, 'admin', adminOnly)).toBe('/login?returnUrl=%2Fadmin');
    });
  });

  describe('guestGuard', () => {
    it('keeps signed-in users off the login page', async () => {
      store.setUser(user('User'));
      expect(await run(guestGuard, 'login')).toBe('/');
    });

    it('lets anonymous visitors in', async () => {
      store.clear();
      expect(await run(guestGuard, 'login')).toBe(true);
    });
  });
});

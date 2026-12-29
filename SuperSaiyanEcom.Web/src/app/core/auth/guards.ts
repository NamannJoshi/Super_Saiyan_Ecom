import { inject } from '@angular/core';
import { toObservable } from '@angular/core/rxjs-interop';
import { CanMatchFn, PartialMatchRouteSnapshot, Router, UrlSegment, UrlTree } from '@angular/router';
import { filter, map, Observable, take } from 'rxjs';
import { UserRole } from '../models/dtos';
import { AuthStore } from './auth.store';

// Route data for roleGuard: { roles: ['Admin'] }.
export interface RoleRouteData {
  roles: UserRole[];
}

// The startup session check normally finishes before the first navigation (app initializer),
// but a guard must never decide on 'unknown'.
function whenSessionKnown(): Observable<AuthStore> {
  const store = inject(AuthStore);
  return toObservable(store.status).pipe(
    filter((status) => status !== 'unknown'),
    take(1),
    map(() => store),
  );
}

/** /login?returnUrl=<the URL being opened, query string included>. */
function loginRedirect(router: Router, segments: UrlSegment[], snapshot?: PartialMatchRouteSnapshot): UrlTree {
  const target = router.createUrlTree(
    segments.map((s) => s.path),
    { queryParams: snapshot?.queryParams },
  );
  return router.createUrlTree(['/login'], { queryParams: { returnUrl: router.serializeUrl(target) } });
}

/**
 * Signed-in users only; everyone else goes to the login page and comes back afterwards.
 * canMatch (not canActivate), so a lazy route's code isn't even downloaded for them.
 */
export const authGuard: CanMatchFn = (_route, segments, snapshot) => {
  const router = inject(Router);
  return whenSessionKnown().pipe(
    map((store) => (store.isAuthenticated() ? true : loginRedirect(router, segments, snapshot))),
  );
};

/** Signed-in users holding one of route.data.roles; the wrong role goes to /forbidden. */
export const roleGuard: CanMatchFn = (route, segments, snapshot) => {
  const router = inject(Router);
  const roles = (route.data as RoleRouteData | undefined)?.roles ?? [];

  return whenSessionKnown().pipe(
    map((store) => {
      if (!store.isAuthenticated()) return loginRedirect(router, segments, snapshot);
      return store.hasRole(...roles) ? true : router.createUrlTree(['/forbidden']);
    }),
  );
};

/** Login/register pages: a signed-in user has no business there. */
export const guestGuard: CanMatchFn = () => {
  const router = inject(Router);
  return whenSessionKnown().pipe(map((store) => (store.isAuthenticated() ? router.createUrlTree(['/']) : true)));
};

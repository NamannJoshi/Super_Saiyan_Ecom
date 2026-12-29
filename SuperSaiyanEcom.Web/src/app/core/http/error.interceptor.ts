import { HttpErrorResponse, HttpInterceptorFn, HttpRequest } from '@angular/common/http';
import { inject } from '@angular/core';
import { Router } from '@angular/router';
import { catchError, switchMap, throwError } from 'rxjs';
import { AuthService } from '../auth/auth.service';
import { AuthStore } from '../auth/auth.store';
import { NotificationService } from '../notify/notification.service';
import { SILENT_ERRORS, SKIP_REFRESH } from './http-context';
import { problemMessage, retryAfterSeconds } from './problem';

// Their 401s mean "wrong credentials" or "no session", never "access token expired".
// /api/auth/me is the exception: it is how a session is restored, so it may be refreshed.
const isRefreshExempt = (url: string) => url.startsWith('/api/auth/') && !url.startsWith('/api/auth/me');

/**
 * - 401: renew the access cookie once (single-flight, see AuthService.refresh) and replay the request.
 *   If the session can't be renewed: clear it and send the user to the login page.
 * - 403 / 429 / anything else: tell the user, unless the request is marked SILENT_ERRORS.
 */
export const errorInterceptor: HttpInterceptorFn = (req, next) => {
  const auth = inject(AuthService);
  const store = inject(AuthStore);
  const router = inject(Router);
  const notify = inject(NotificationService);
  const quiet = req.context.get(SILENT_ERRORS);

  const endSession = () => {
    store.clear();
    if (quiet) return;
    notify.error('Your session has ended. Please sign in again.');
    void router.navigate(['/login'], { queryParams: { returnUrl: router.url } });
  };

  const report = (error: unknown) => {
    if (!(error instanceof HttpErrorResponse)) return;
    if (error.status === 401) return endSession();
    if (quiet) return;
    reportOther(error, req, router, notify);
  };

  return next(req).pipe(
    catchError((error: unknown) => {
      const canRefresh =
        error instanceof HttpErrorResponse &&
        error.status === 401 &&
        req.url.startsWith('/api/') &&
        !req.context.get(SKIP_REFRESH) &&
        !isRefreshExempt(req.url) &&
        store.status() !== 'anonymous';

      if (!canRefresh) {
        report(error);
        return throwError(() => error);
      }

      return auth.refresh().pipe(
        // Only the refresh's own failure lands here: the session is over.
        catchError(() => {
          endSession();
          return throwError(() => error);
        }),
        // Replay once with the renewed cookie. A second 401 is not refreshed again.
        switchMap(() =>
          next(req).pipe(
            catchError((retryError: unknown) => {
              report(retryError);
              return throwError(() => retryError);
            }),
          ),
        ),
      );
    }),
  );
};

function reportOther(error: HttpErrorResponse, req: HttpRequest<unknown>, router: Router, notify: NotificationService) {
  switch (error.status) {
    case 403:
      // Loading a page you may not see: show the forbidden page. A refused action: say so in place.
      if (req.method === 'GET') void router.navigateByUrl('/forbidden', { skipLocationChange: true });
      else notify.error(problemMessage(error, "You don't have permission to do that."));
      return;
    case 429: {
      const seconds = retryAfterSeconds(error);
      notify.error(seconds ? `Too many requests. Please try again in ${seconds}s.` : problemMessage(error));
      return;
    }
    default:
      notify.error(problemMessage(error));
  }
}

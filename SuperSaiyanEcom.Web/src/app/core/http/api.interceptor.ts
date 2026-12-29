import { HttpInterceptorFn } from '@angular/common/http';

export const CSRF_HEADER = 'X-Requested-With';
export const CSRF_VALUE = 'XMLHttpRequest';

/**
 * Every API call carries the auth cookies, plus the header the API's CSRF check requires on
 * state-changing requests (a cross-origin page cannot add it).
 */
export const apiInterceptor: HttpInterceptorFn = (req, next) => {
  if (!req.url.startsWith('/api/')) return next(req);

  return next(req.clone({ withCredentials: true, setHeaders: { [CSRF_HEADER]: CSRF_VALUE } }));
};

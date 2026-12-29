import { HttpContext, HttpContextToken } from '@angular/common/http';

/**
 * The caller shows the error itself (inline form message, not-found state, ...), so the error
 * interceptor must not toast it or redirect to the login page. A 401 is still silently refreshed.
 */
export const SILENT_ERRORS = new HttpContextToken<boolean>(() => false);

/** Never answer this request's 401 with a token refresh (used by the refresh machinery itself). */
export const SKIP_REFRESH = new HttpContextToken<boolean>(() => false);

export const silent = () => new HttpContext().set(SILENT_ERRORS, true);

export const silentNoRefresh = () => new HttpContext().set(SILENT_ERRORS, true).set(SKIP_REFRESH, true);

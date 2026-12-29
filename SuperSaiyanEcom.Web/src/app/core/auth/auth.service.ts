import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Router } from '@angular/router';
import { catchError, defer, finalize, firstValueFrom, map, Observable, of, shareReplay, tap } from 'rxjs';
import { silent, silentNoRefresh } from '../http/http-context';
import {
  AuthResponse,
  ForgotPasswordRequest,
  LoginRequest,
  RegisterRequest,
  ResetPasswordRequest,
  UserReadDto,
} from '../models/dtos';
import { AuthStore } from './auth.store';

// Shared by every tab of this site.
const LAST_ROTATION_KEY = 'sse.auth.lastRotation';
const REFRESH_LOCK = 'sse.auth.refresh';
const CHANNEL = 'sse.auth';
// A rotation newer than this was done by another tab moments ago: reuse it, don't rotate again.
const RECENT_ROTATION_MS = 10_000;

type AuthEvent = 'login' | 'logout';

@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly http = inject(HttpClient);
  private readonly store = inject(AuthStore);
  private readonly router = inject(Router);
  private readonly channel = typeof BroadcastChannel === 'undefined' ? null : new BroadcastChannel(CHANNEL);
  private refreshInFlight: Observable<void> | null = null;

  constructor() {
    // Keep every open tab on the same session.
    this.channel?.addEventListener('message', (event: MessageEvent<AuthEvent>) => {
      if (event.data === 'logout') {
        this.store.clear();
        void this.router.navigateByUrl('/');
      } else if (event.data === 'login') {
        void this.restoreSession();
      }
    });
  }

  /**
   * Startup check (app initializer). A 401 from /me is answered by the error interceptor with one
   * refresh attempt, so an expired access cookie with a live refresh cookie still restores the session.
   */
  restoreSession(): Promise<void> {
    return firstValueFrom(this.http.get<UserReadDto>('/api/auth/me', { context: silent() })).then(
      (user) => this.store.setUser(user),
      () => this.store.clear(),
    );
  }

  login(request: LoginRequest): Observable<UserReadDto> {
    return this.http
      .post<AuthResponse>('/api/auth/login', request, { context: silent() })
      .pipe(map((response) => this.signedIn(response)));
  }

  register(request: RegisterRequest): Observable<UserReadDto> {
    return this.http
      .post<AuthResponse>('/api/auth/register', request, { context: silent() })
      .pipe(map((response) => this.signedIn(response)));
  }

  logout(): Observable<void> {
    return this.http.post<void>('/api/auth/logout', null, { context: silentNoRefresh() }).pipe(
      // The local session ends even if the server can't be reached.
      catchError(() => of(undefined)),
      tap(() => {
        this.store.clear();
        this.channel?.postMessage('logout' satisfies AuthEvent);
      }),
      map(() => undefined),
    );
  }

  forgotPassword(request: ForgotPasswordRequest): Observable<void> {
    return this.http.post<void>('/api/auth/forgot-password', request, { context: silent() });
  }

  resetPassword(request: ResetPasswordRequest): Observable<void> {
    return this.http.post<void>('/api/auth/reset-password', request, { context: silent() });
  }

  /** Re-reads the signed-in user (after a profile edit, for example). */
  reloadUser(): Observable<UserReadDto> {
    return this.http
      .get<UserReadDto>('/api/auth/me', { context: silent() })
      .pipe(tap((user) => this.store.setUser(user)));
  }

  /**
   * Renews the access cookie. Single-flight: every caller that arrives while a refresh is running
   * shares it, so a burst of 401s causes exactly one /refresh call. Errors if the session is over.
   */
  refresh(): Observable<void> {
    this.refreshInFlight ??= defer(() => this.runRefresh()).pipe(
      finalize(() => (this.refreshInFlight = null)),
      shareReplay({ bufferSize: 1, refCount: false }),
    );
    return this.refreshInFlight;
  }

  private signedIn(response: AuthResponse): UserReadDto {
    localStorage.setItem(LAST_ROTATION_KEY, String(Date.now()));
    this.store.setUser(response.user);
    this.channel?.postMessage('login' satisfies AuthEvent);
    return response.user;
  }

  // Refresh tokens are single-use and the server treats a reused one as stolen (it revokes the whole
  // session). Tabs share one cookie jar, so tabs must not rotate concurrently: a Web Lock serialises
  // them, and a tab that waited behind a fresh rotation just adopts it.
  private runRefresh(): Promise<void> {
    const work = async (): Promise<void> => {
      const lastRotation = Number(localStorage.getItem(LAST_ROTATION_KEY) ?? 0);

      if (Date.now() - lastRotation < RECENT_ROTATION_MS) {
        const user = await firstValueFrom(this.http.get<UserReadDto>('/api/auth/me', { context: silentNoRefresh() }));
        this.store.setUser(user);
        return;
      }

      const response = await firstValueFrom(
        this.http.post<AuthResponse>('/api/auth/refresh', null, { context: silentNoRefresh() }),
      );
      localStorage.setItem(LAST_ROTATION_KEY, String(Date.now()));
      this.store.setUser(response.user);
    };

    return typeof navigator !== 'undefined' && navigator.locks
      ? navigator.locks.request(REFRESH_LOCK, work)
      : work();
  }
}

import { computed, Injectable, signal } from '@angular/core';
import { UserReadDto, UserRole } from '../models/dtos';

/** unknown: the startup session check has not finished yet. */
export type AuthStatus = 'unknown' | 'authenticated' | 'anonymous';

/**
 * Who is signed in. The tokens are HttpOnly cookies the app cannot read, so the session is simply
 * whatever the API last said about the user (/api/auth/me, login, register or refresh).
 *
 * Everything here only shapes the UI; the API enforces every rule on its own.
 */
@Injectable({ providedIn: 'root' })
export class AuthStore {
  private readonly _user = signal<UserReadDto | null>(null);
  private readonly _status = signal<AuthStatus>('unknown');

  readonly user = this._user.asReadonly();
  readonly status = this._status.asReadonly();
  readonly isAuthenticated = computed(() => this._status() === 'authenticated');
  readonly role = computed<UserRole | null>(() => this._user()?.role ?? null);
  readonly isAdmin = computed(() => this.role() === 'Admin');

  hasRole(...roles: UserRole[]): boolean {
    const role = this.role();
    return role !== null && roles.includes(role);
  }

  /** Mirrors the API's IsSelfOrAdmin rule for user records. */
  isSelf(userId: string): boolean {
    return this._user()?.id === userId;
  }

  /** Mirrors ReviewsController: a review is changed only by its author or an admin. */
  canEditReview(review: { userId: string }): boolean {
    return this.isAdmin() || this.isSelf(review.userId);
  }

  setUser(user: UserReadDto): void {
    this._user.set(user);
    this._status.set('authenticated');
  }

  clear(): void {
    this._user.set(null);
    this._status.set('anonymous');
  }
}

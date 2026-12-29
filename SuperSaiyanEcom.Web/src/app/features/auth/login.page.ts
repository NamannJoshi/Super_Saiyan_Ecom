import { Component, inject, input, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { Router, RouterLink } from '@angular/router';
import { AuthService } from '../../core/auth/auth.service';
import { safeReturnUrl } from '../../core/auth/return-url';
import { problemMessage, retryAfterSeconds } from '../../core/http/problem';
import { HttpErrorResponse } from '@angular/common/http';
import { AuthCard } from './auth-card';

@Component({
  selector: 'app-login-page',
  imports: [ReactiveFormsModule, MatFormFieldModule, MatInputModule, MatButtonModule, RouterLink, AuthCard],
  template: `
    <app-auth-card heading="Sign in" subheading="Welcome back">
      <form [formGroup]="form" (ngSubmit)="submit()" class="flex flex-col gap-2">
        <mat-form-field>
          <mat-label>Email</mat-label>
          <input matInput type="email" formControlName="email" autocomplete="email" />
          <mat-error>Enter a valid email address.</mat-error>
        </mat-form-field>

        <mat-form-field>
          <mat-label>Password</mat-label>
          <input matInput type="password" formControlName="password" autocomplete="current-password" />
          <mat-error>Enter your password.</mat-error>
        </mat-form-field>

        @if (error()) {
          <p class="text-sm text-red-700" role="alert">{{ error() }}</p>
        }

        <button mat-flat-button type="submit" [disabled]="submitting()">
          {{ submitting() ? 'Signing in…' : 'Sign in' }}
        </button>

        <div class="mt-2 flex justify-between text-sm">
          <a routerLink="/forgot-password">Forgot password?</a>
          <a routerLink="/register" [queryParams]="{ returnUrl: returnUrl() }">Create an account</a>
        </div>
      </form>
    </app-auth-card>
  `,
})
export class LoginPage {
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);

  /** From ?returnUrl= (component input binding). */
  readonly returnUrl = input<string>();

  protected readonly submitting = signal(false);
  protected readonly error = signal<string | null>(null);

  protected readonly form = inject(FormBuilder).nonNullable.group({
    email: ['', [Validators.required, Validators.email]],
    password: ['', Validators.required],
  });

  protected submit(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    this.submitting.set(true);
    this.error.set(null);

    this.auth.login(this.form.getRawValue()).subscribe({
      next: () => void this.router.navigateByUrl(safeReturnUrl(this.returnUrl())),
      error: (err: unknown) => {
        this.submitting.set(false);
        const lockedFor = err instanceof HttpErrorResponse && err.status === 429 ? retryAfterSeconds(err) : null;
        this.error.set(
          lockedFor
            ? `Too many attempts. Try again in ${Math.ceil(lockedFor / 60)} minute(s).`
            : problemMessage(err, 'Sign-in failed. Please try again.'),
        );
      },
    });
  }
}

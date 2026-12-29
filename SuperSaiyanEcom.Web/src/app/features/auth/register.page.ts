import { Component, inject, input, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { Router, RouterLink } from '@angular/router';
import { AuthService } from '../../core/auth/auth.service';
import { safeReturnUrl } from '../../core/auth/return-url';
import { problemMessage } from '../../core/http/problem';
import { AuthCard } from './auth-card';
import { PASSWORD_MAX, PASSWORD_MIN, passwordsMatch } from './password-match';

@Component({
  selector: 'app-register-page',
  imports: [ReactiveFormsModule, MatFormFieldModule, MatInputModule, MatButtonModule, RouterLink, AuthCard],
  template: `
    <app-auth-card heading="Create your account">
      <form [formGroup]="form" (ngSubmit)="submit()" class="flex flex-col gap-2">
        <mat-form-field>
          <mat-label>Name</mat-label>
          <input matInput formControlName="username" autocomplete="name" />
          <mat-error>Enter your name.</mat-error>
        </mat-form-field>

        <mat-form-field>
          <mat-label>Email</mat-label>
          <input matInput type="email" formControlName="email" autocomplete="email" />
          <mat-error>Enter a valid email address.</mat-error>
        </mat-form-field>

        <mat-form-field>
          <mat-label>Password</mat-label>
          <input matInput type="password" formControlName="password" autocomplete="new-password" />
          <mat-hint>{{ min }}–{{ max }} characters</mat-hint>
          <mat-error>Use {{ min }}–{{ max }} characters.</mat-error>
        </mat-form-field>

        <mat-form-field>
          <mat-label>Confirm password</mat-label>
          <input matInput type="password" formControlName="confirmPassword" autocomplete="new-password" />
        </mat-form-field>
        @if (form.hasError('passwordMismatch') && form.controls.confirmPassword.touched) {
          <p class="-mt-3 text-sm text-red-700">Passwords do not match.</p>
        }

        @if (error()) {
          <p class="text-sm text-red-700" role="alert">{{ error() }}</p>
        }

        <button mat-flat-button type="submit" [disabled]="submitting()">
          {{ submitting() ? 'Creating account…' : 'Create account' }}
        </button>

        <p class="mt-2 text-sm">
          Already have an account?
          <a routerLink="/login" [queryParams]="{ returnUrl: returnUrl() }">Sign in</a>
        </p>
      </form>
    </app-auth-card>
  `,
})
export class RegisterPage {
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);

  readonly returnUrl = input<string>();

  protected readonly min = PASSWORD_MIN;
  protected readonly max = PASSWORD_MAX;
  protected readonly submitting = signal(false);
  protected readonly error = signal<string | null>(null);

  protected readonly form = inject(FormBuilder).nonNullable.group(
    {
      username: ['', [Validators.required, Validators.maxLength(512)]],
      email: ['', [Validators.required, Validators.email, Validators.maxLength(512)]],
      password: ['', [Validators.required, Validators.minLength(PASSWORD_MIN), Validators.maxLength(PASSWORD_MAX)]],
      confirmPassword: ['', Validators.required],
    },
    { validators: passwordsMatch('password', 'confirmPassword') },
  );

  protected submit(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    const { username, email, password } = this.form.getRawValue();
    this.submitting.set(true);
    this.error.set(null);

    this.auth.register({ username: username.trim(), email, password }).subscribe({
      next: () => void this.router.navigateByUrl(safeReturnUrl(this.returnUrl())),
      error: (err: unknown) => {
        this.submitting.set(false);
        this.error.set(problemMessage(err, 'Could not create the account. Please try again.'));
      },
    });
  }
}

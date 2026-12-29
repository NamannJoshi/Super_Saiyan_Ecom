import { Component, computed, inject, input, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { RouterLink } from '@angular/router';
import { AuthService } from '../../core/auth/auth.service';
import { problemMessage } from '../../core/http/problem';
import { AuthCard } from './auth-card';
import { PASSWORD_MAX, PASSWORD_MIN, passwordsMatch } from './password-match';

/** Opened from the emailed link: /reset-password?userId=…&token=… */
@Component({
  selector: 'app-reset-password-page',
  imports: [ReactiveFormsModule, MatFormFieldModule, MatInputModule, MatButtonModule, RouterLink, AuthCard],
  template: `
    <app-auth-card heading="Choose a new password">
      @if (!linkValid()) {
        <p class="mb-4">This reset link is incomplete. Please use the link from the email, or request a new one.</p>
        <a mat-button routerLink="/forgot-password">Request a new link</a>
      } @else if (done()) {
        <p class="mb-4">Your password has been changed. Every device was signed out; sign in with the new password.</p>
        <a mat-flat-button routerLink="/login">Sign in</a>
      } @else {
        <form [formGroup]="form" (ngSubmit)="submit()" class="flex flex-col gap-2">
          <mat-form-field>
            <mat-label>New password</mat-label>
            <input matInput type="password" formControlName="newPassword" autocomplete="new-password" />
            <mat-hint>{{ min }}–{{ max }} characters</mat-hint>
            <mat-error>Use {{ min }}–{{ max }} characters.</mat-error>
          </mat-form-field>

          <mat-form-field>
            <mat-label>Confirm new password</mat-label>
            <input matInput type="password" formControlName="confirmNewPassword" autocomplete="new-password" />
          </mat-form-field>
          @if (form.hasError('passwordMismatch') && form.controls.confirmNewPassword.touched) {
            <p class="-mt-3 text-sm text-red-700">Passwords do not match.</p>
          }

          @if (error()) {
            <p class="text-sm text-red-700" role="alert">
              {{ error() }} <a routerLink="/forgot-password">Request a new link</a>
            </p>
          }

          <button mat-flat-button type="submit" [disabled]="submitting()">Change password</button>
        </form>
      }
    </app-auth-card>
  `,
})
export class ResetPasswordPage {
  private readonly auth = inject(AuthService);

  readonly userId = input<string>();
  readonly token = input<string>();

  protected readonly min = PASSWORD_MIN;
  protected readonly max = PASSWORD_MAX;
  protected readonly linkValid = computed(() => !!this.userId() && !!this.token());
  protected readonly submitting = signal(false);
  protected readonly done = signal(false);
  protected readonly error = signal<string | null>(null);

  protected readonly form = inject(FormBuilder).nonNullable.group(
    {
      newPassword: ['', [Validators.required, Validators.minLength(PASSWORD_MIN), Validators.maxLength(PASSWORD_MAX)]],
      confirmNewPassword: ['', Validators.required],
    },
    { validators: passwordsMatch('newPassword', 'confirmNewPassword') },
  );

  protected submit(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    this.submitting.set(true);
    this.error.set(null);

    this.auth
      .resetPassword({ userId: this.userId()!, token: this.token()!, ...this.form.getRawValue() })
      .subscribe({
        next: () => this.done.set(true),
        error: (err: unknown) => {
          this.submitting.set(false);
          this.error.set(problemMessage(err, 'This reset link is invalid or has expired.'));
        },
      });
  }
}

import { Component, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { RouterLink } from '@angular/router';
import { AuthService } from '../../core/auth/auth.service';
import { problemMessage } from '../../core/http/problem';
import { AuthCard } from './auth-card';

@Component({
  selector: 'app-forgot-password-page',
  imports: [ReactiveFormsModule, MatFormFieldModule, MatInputModule, MatButtonModule, RouterLink, AuthCard],
  template: `
    <app-auth-card heading="Forgot your password?" subheading="We'll email you a link to reset it.">
      @if (sent()) {
        <!-- Same answer whether or not the email is registered: the API never reveals which. -->
        <p class="mb-4">If an account exists for that email, a reset link is on its way. It expires in 30 minutes.</p>
        <a mat-button routerLink="/login">Back to sign in</a>
      } @else {
        <form [formGroup]="form" (ngSubmit)="submit()" class="flex flex-col gap-2">
          <mat-form-field>
            <mat-label>Email</mat-label>
            <input matInput type="email" formControlName="email" autocomplete="email" />
            <mat-error>Enter a valid email address.</mat-error>
          </mat-form-field>

          @if (error()) {
            <p class="text-sm text-red-700" role="alert">{{ error() }}</p>
          }

          <button mat-flat-button type="submit" [disabled]="submitting()">Send reset link</button>
          <a mat-button routerLink="/login">Back to sign in</a>
        </form>
      }
    </app-auth-card>
  `,
})
export class ForgotPasswordPage {
  private readonly auth = inject(AuthService);

  protected readonly submitting = signal(false);
  protected readonly sent = signal(false);
  protected readonly error = signal<string | null>(null);

  protected readonly form = inject(FormBuilder).nonNullable.group({
    email: ['', [Validators.required, Validators.email]],
  });

  protected submit(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    this.submitting.set(true);
    this.error.set(null);

    this.auth.forgotPassword(this.form.getRawValue()).subscribe({
      next: () => this.sent.set(true),
      error: (err: unknown) => {
        this.submitting.set(false);
        this.error.set(problemMessage(err));
      },
    });
  }
}

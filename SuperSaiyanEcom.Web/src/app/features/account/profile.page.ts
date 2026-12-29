import { DatePipe } from '@angular/common';
import { Component, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { switchMap } from 'rxjs';
import { UsersApi } from '../../core/api/users.api';
import { AuthService } from '../../core/auth/auth.service';
import { AuthStore } from '../../core/auth/auth.store';
import { NotificationService } from '../../core/notify/notification.service';
import { PASSWORD_MAX, PASSWORD_MIN } from '../auth/password-match';

/** PUT /api/users/{me}: the API lets a user update only their own record. */
@Component({
  selector: 'app-profile-page',
  imports: [ReactiveFormsModule, DatePipe, MatFormFieldModule, MatInputModule, MatButtonModule],
  template: `
    <div class="mx-auto max-w-xl">
      <h1 class="mb-1 text-3xl font-semibold tracking-tight">Profile</h1>
      <p class="mb-6 text-sm opacity-70">
        {{ auth.user()?.role }} account · member since {{ auth.user()?.createdAt | date: 'mediumDate' }}
      </p>

      <form [formGroup]="form" (ngSubmit)="save()" class="flex flex-col gap-1">
        <mat-form-field>
          <mat-label>Name</mat-label>
          <input matInput formControlName="username" autocomplete="name" />
          <mat-error>Required.</mat-error>
        </mat-form-field>
        <mat-form-field>
          <mat-label>Email</mat-label>
          <input matInput type="email" formControlName="email" autocomplete="email" />
          <mat-error>Enter a valid email address.</mat-error>
        </mat-form-field>
        <mat-form-field>
          <mat-label>Profile image URL</mat-label>
          <input matInput type="url" formControlName="profileImageUrl" />
        </mat-form-field>
        <mat-form-field>
          <mat-label>New password</mat-label>
          <input matInput type="password" formControlName="password" autocomplete="new-password" />
          <mat-hint>Leave empty to keep your current password.</mat-hint>
          <mat-error>Use {{ min }}–{{ max }} characters.</mat-error>
        </mat-form-field>

        <div class="mt-2">
          <button mat-flat-button type="submit" [disabled]="saving() || form.pristine">Save changes</button>
        </div>
      </form>
    </div>
  `,
})
export class ProfilePage {
  protected readonly auth = inject(AuthStore);
  private readonly authService = inject(AuthService);
  private readonly users = inject(UsersApi);
  private readonly notify = inject(NotificationService);

  protected readonly min = PASSWORD_MIN;
  protected readonly max = PASSWORD_MAX;
  protected readonly saving = signal(false);

  protected readonly form = inject(FormBuilder).nonNullable.group({
    username: [this.auth.user()?.username ?? '', [Validators.required, Validators.maxLength(512)]],
    email: [this.auth.user()?.email ?? '', [Validators.required, Validators.email, Validators.maxLength(512)]],
    profileImageUrl: [this.auth.user()?.profileImageUrl ?? ''],
    password: ['', [Validators.minLength(PASSWORD_MIN), Validators.maxLength(PASSWORD_MAX)]],
  });

  protected save(): void {
    const user = this.auth.user();
    if (this.form.invalid || !user) {
      this.form.markAllAsTouched();
      return;
    }

    const { username, email, profileImageUrl, password } = this.form.getRawValue();
    this.saving.set(true);

    this.users
      .update(user.id, {
        username: username.trim(),
        email,
        profileImageUrl: profileImageUrl.trim() || null,
        password: password || null,
      })
      .pipe(switchMap(() => this.authService.reloadUser()))
      .subscribe({
        next: () => {
          this.saving.set(false);
          this.form.controls.password.reset();
          this.form.markAsPristine();
          this.notify.success('Profile updated.');
        },
        error: () => this.saving.set(false),
      });
  }
}

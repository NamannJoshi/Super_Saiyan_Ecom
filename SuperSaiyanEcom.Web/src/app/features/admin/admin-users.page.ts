import { DatePipe } from '@angular/common';
import { Component, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';
import { MatInputModule } from '@angular/material/input';
import { MatTableModule } from '@angular/material/table';
import { MatTooltipModule } from '@angular/material/tooltip';
import { filter, switchMap } from 'rxjs';
import { UsersApi } from '../../core/api/users.api';
import { AuthStore } from '../../core/auth/auth.store';
import { UserReadDto } from '../../core/models/dtos';
import { NotificationService } from '../../core/notify/notification.service';
import { ConfirmService } from '../../shared/confirm-dialog';
import { Spinner } from '../../shared/states';
import { PASSWORD_MAX, PASSWORD_MIN } from '../auth/password-match';

/** Admin user management. The API has no role-change endpoint, so roles are shown, not edited. */
@Component({
  selector: 'app-admin-users-page',
  imports: [
    ReactiveFormsModule,
    DatePipe,
    MatButtonModule,
    MatFormFieldModule,
    MatIconModule,
    MatInputModule,
    MatTableModule,
    MatTooltipModule,
    Spinner,
  ],
  template: `
    <div class="grid gap-8 lg:grid-cols-[1fr_340px]">
      <section>
        @if (users() === null) {
          <app-spinner />
        } @else {
          <div class="overflow-x-auto rounded-xl border border-black/10">
            <table mat-table [dataSource]="users()!" class="w-full">
              <ng-container matColumnDef="name">
                <th mat-header-cell *matHeaderCellDef>Name</th>
                <td mat-cell *matCellDef="let u">
                  <span class="font-medium">{{ u.username }}</span>
                  @if (auth.isSelf(u.id)) {
                    <span class="ml-1 text-xs opacity-60">(you)</span>
                  }
                </td>
              </ng-container>
              <ng-container matColumnDef="email">
                <th mat-header-cell *matHeaderCellDef>Email</th>
                <td mat-cell *matCellDef="let u">{{ u.email }}</td>
              </ng-container>
              <ng-container matColumnDef="role">
                <th mat-header-cell *matHeaderCellDef>Role</th>
                <td mat-cell *matCellDef="let u">
                  <span [class.font-semibold]="u.role === 'Admin'">{{ u.role }}</span>
                </td>
              </ng-container>
              <ng-container matColumnDef="joined">
                <th mat-header-cell *matHeaderCellDef>Joined</th>
                <td mat-cell *matCellDef="let u">{{ u.createdAt | date: 'mediumDate' }}</td>
              </ng-container>
              <ng-container matColumnDef="actions">
                <th mat-header-cell *matHeaderCellDef></th>
                <td mat-cell *matCellDef="let u" class="!text-right">
                  <!-- Deleting your own account here would lock you out of the admin panel mid-session. -->
                  <button
                    mat-icon-button
                    aria-label="Delete user"
                    [disabled]="auth.isSelf(u.id)"
                    [matTooltip]="auth.isSelf(u.id) ? 'You cannot delete your own account here' : 'Delete'"
                    (click)="remove(u)"
                  >
                    <mat-icon>delete</mat-icon>
                  </button>
                </td>
              </ng-container>
              <tr mat-header-row *matHeaderRowDef="columns"></tr>
              <tr mat-row *matRowDef="let row; columns: columns"></tr>
            </table>
          </div>
        }
      </section>

      <aside class="h-fit rounded-xl border border-black/10 p-4">
        <h2 class="mb-3 font-semibold">New user</h2>
        <form [formGroup]="form" (ngSubmit)="create()" class="flex flex-col gap-1">
          <mat-form-field>
            <mat-label>Name</mat-label>
            <input matInput formControlName="username" />
            <mat-error>Required.</mat-error>
          </mat-form-field>
          <mat-form-field>
            <mat-label>Email</mat-label>
            <input matInput type="email" formControlName="email" />
            <mat-error>Enter a valid email address.</mat-error>
          </mat-form-field>
          <mat-form-field>
            <mat-label>Password</mat-label>
            <input matInput type="password" formControlName="password" autocomplete="new-password" />
            <mat-error>Use {{ min }}–{{ max }} characters.</mat-error>
          </mat-form-field>
          <p class="mb-2 text-xs opacity-70">New accounts get the User role.</p>
          <button mat-flat-button type="submit" [disabled]="saving()">Create user</button>
        </form>
      </aside>
    </div>
  `,
})
export class AdminUsersPage {
  private readonly api = inject(UsersApi);
  private readonly notify = inject(NotificationService);
  private readonly confirm = inject(ConfirmService);
  protected readonly auth = inject(AuthStore);

  protected readonly columns = ['name', 'email', 'role', 'joined', 'actions'];
  protected readonly min = PASSWORD_MIN;
  protected readonly max = PASSWORD_MAX;
  protected readonly users = signal<UserReadDto[] | null>(null);
  protected readonly saving = signal(false);

  protected readonly form = inject(FormBuilder).nonNullable.group({
    username: ['', [Validators.required, Validators.maxLength(512)]],
    email: ['', [Validators.required, Validators.email, Validators.maxLength(512)]],
    password: ['', [Validators.required, Validators.minLength(PASSWORD_MIN), Validators.maxLength(PASSWORD_MAX)]],
  });

  constructor() {
    this.load();
  }

  protected create(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    const raw = this.form.getRawValue();
    this.saving.set(true);
    this.api.create({ ...raw, username: raw.username.trim() }).subscribe({
      next: () => {
        this.saving.set(false);
        this.form.reset();
        this.notify.success('User created.');
        this.load();
      },
      error: () => this.saving.set(false),
    });
  }

  protected remove(user: UserReadDto): void {
    this.confirm
      .ask({ title: `Delete ${user.username}?`, message: `${user.email} will lose access permanently.`, confirmText: 'Delete' })
      .pipe(
        filter(Boolean),
        switchMap(() => this.api.delete(user.id)),
      )
      .subscribe(() => {
        this.notify.success('User deleted.');
        this.load();
      });
  }

  private load(): void {
    this.api.list().subscribe((list) => this.users.set(list));
  }
}

import { Component, computed, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { MatSlideToggleModule } from '@angular/material/slide-toggle';
import { MatTableModule } from '@angular/material/table';
import { filter, Observable, switchMap } from 'rxjs';
import { CategoriesApi } from '../../core/api/categories.api';
import { ProductCategoryReadDto, ProductCategoryWriteDto } from '../../core/models/dtos';
import { NotificationService } from '../../core/notify/notification.service';
import { ConfirmService } from '../../shared/confirm-dialog';
import { Spinner } from '../../shared/states';

@Component({
  selector: 'app-admin-categories-page',
  imports: [
    ReactiveFormsModule,
    MatButtonModule,
    MatFormFieldModule,
    MatIconModule,
    MatInputModule,
    MatSelectModule,
    MatSlideToggleModule,
    MatTableModule,
    Spinner,
  ],
  template: `
    <div class="grid gap-8 lg:grid-cols-[1fr_360px]">
      <section>
        @if (categories() === null) {
          <app-spinner />
        } @else {
          <div class="overflow-x-auto rounded-xl border border-black/10">
            <table mat-table [dataSource]="categories()!" class="w-full">
              <ng-container matColumnDef="name">
                <th mat-header-cell *matHeaderCellDef>Name</th>
                <td mat-cell *matCellDef="let c" class="font-medium">{{ c.name }}</td>
              </ng-container>
              <ng-container matColumnDef="parent">
                <th mat-header-cell *matHeaderCellDef>Parent</th>
                <td mat-cell *matCellDef="let c">{{ nameOf(c.parentCategoryId) }}</td>
              </ng-container>
              <ng-container matColumnDef="active">
                <th mat-header-cell *matHeaderCellDef>Status</th>
                <td mat-cell *matCellDef="let c" [class.opacity-50]="!c.isActive">{{ c.isActive ? 'Active' : 'Inactive' }}</td>
              </ng-container>
              <ng-container matColumnDef="actions">
                <th mat-header-cell *matHeaderCellDef></th>
                <td mat-cell *matCellDef="let c" class="!text-right whitespace-nowrap">
                  <button mat-icon-button aria-label="Edit" (click)="edit(c)"><mat-icon>edit</mat-icon></button>
                  <button mat-icon-button aria-label="Delete" (click)="remove(c)"><mat-icon>delete</mat-icon></button>
                </td>
              </ng-container>
              <tr mat-header-row *matHeaderRowDef="columns"></tr>
              <tr mat-row *matRowDef="let row; columns: columns" [class.bg-orange-50]="row.id === editingId()"></tr>
              <tr *matNoDataRow>
                <td class="p-4 opacity-70" [attr.colspan]="columns.length">No categories yet.</td>
              </tr>
            </table>
          </div>
        }
      </section>

      <aside class="h-fit rounded-xl border border-black/10 p-4">
        <h2 class="mb-3 font-semibold">{{ editingId() ? 'Edit category' : 'New category' }}</h2>
        <form [formGroup]="form" (ngSubmit)="save()" class="flex flex-col gap-1">
          <mat-form-field>
            <mat-label>Name</mat-label>
            <input matInput formControlName="name" maxlength="156" />
            <mat-error>Required.</mat-error>
          </mat-form-field>
          <mat-form-field>
            <mat-label>Parent category</mat-label>
            <mat-select formControlName="parentCategoryId">
              <mat-option [value]="null">None (top level)</mat-option>
              @for (c of parentOptions(); track c.id) {
                <mat-option [value]="c.id">{{ c.name }}</mat-option>
              }
            </mat-select>
          </mat-form-field>
          <mat-form-field>
            <mat-label>Image URL</mat-label>
            <input matInput type="url" formControlName="imageUrl" />
          </mat-form-field>
          <mat-slide-toggle formControlName="isActive" class="mb-3">Active</mat-slide-toggle>
          <div class="flex gap-2">
            <button mat-flat-button type="submit" [disabled]="saving()">{{ editingId() ? 'Save' : 'Create' }}</button>
            @if (editingId()) {
              <button mat-button type="button" (click)="resetForm()">Cancel</button>
            }
          </div>
        </form>
      </aside>
    </div>
  `,
})
export class AdminCategoriesPage {
  private readonly api = inject(CategoriesApi);
  private readonly notify = inject(NotificationService);
  private readonly confirm = inject(ConfirmService);

  protected readonly columns = ['name', 'parent', 'active', 'actions'];
  protected readonly categories = signal<ProductCategoryReadDto[] | null>(null);
  protected readonly editingId = signal<string | null>(null);
  protected readonly saving = signal(false);
  /** A category can't be its own parent. */
  protected readonly parentOptions = computed(() => (this.categories() ?? []).filter((c) => c.id !== this.editingId()));

  private readonly fb = inject(FormBuilder);
  protected readonly form = this.fb.group({
    name: this.fb.nonNullable.control('', [Validators.required, Validators.maxLength(156)]),
    parentCategoryId: this.fb.control<string | null>(null),
    imageUrl: this.fb.nonNullable.control(''),
    isActive: this.fb.nonNullable.control(true),
  });

  constructor() {
    this.load();
  }

  protected nameOf(id: string | null): string {
    return id ? (this.categories()?.find((c) => c.id === id)?.name ?? '—') : '—';
  }

  protected edit(category: ProductCategoryReadDto): void {
    this.editingId.set(category.id);
    this.form.setValue({
      name: category.name,
      parentCategoryId: category.parentCategoryId,
      imageUrl: category.imageUrl ?? '',
      isActive: category.isActive,
    });
  }

  protected resetForm(): void {
    this.editingId.set(null);
    this.form.reset({ name: '', parentCategoryId: null, imageUrl: '', isActive: true });
  }

  protected save(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    const raw = this.form.getRawValue();
    const payload: ProductCategoryWriteDto = {
      name: raw.name.trim(),
      parentCategoryId: raw.parentCategoryId,
      imageUrl: raw.imageUrl.trim() || null,
      isActive: raw.isActive,
    };
    const id = this.editingId();

    this.run(id ? this.api.update(id, payload) : this.api.create(payload), id ? 'Category saved.' : 'Category created.');
  }

  protected remove(category: ProductCategoryReadDto): void {
    this.confirm
      .ask({
        title: `Delete “${category.name}”?`,
        message: 'A category that still has products or subcategories cannot be deleted.',
        confirmText: 'Delete',
      })
      .pipe(
        filter(Boolean),
        switchMap(() => this.api.delete(category.id)),
      )
      .subscribe(() => {
        if (this.editingId() === category.id) this.resetForm();
        this.notify.success('Category deleted.');
        this.load();
      });
  }

  private run(action: Observable<void>, message: string): void {
    this.saving.set(true);
    action.subscribe({
      next: () => {
        this.saving.set(false);
        this.resetForm();
        this.notify.success(message);
        this.load();
      },
      error: () => this.saving.set(false),
    });
  }

  private load(): void {
    this.api.list().subscribe((list) => this.categories.set([...list].sort((a, b) => a.name.localeCompare(b.name))));
  }

}

import { DatePipe, DecimalPipe, NgTemplateOutlet } from '@angular/common';
import { Component, computed, effect, inject, input, signal, untracked } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';
import { MatInputModule } from '@angular/material/input';
import { RouterLink } from '@angular/router';
import { filter, switchMap } from 'rxjs';
import { ReviewsApi } from '../../core/api/reviews.api';
import { AuthStore } from '../../core/auth/auth.store';
import { ReviewReadDto } from '../../core/models/dtos';
import { NotificationService } from '../../core/notify/notification.service';
import { ConfirmService } from '../../shared/confirm-dialog';
import { StarRating } from '../../shared/star-rating';

/** Reviews: everyone reads; signed-in users write; author or admin edits/deletes (as the API enforces). */
@Component({
  selector: 'app-product-reviews',
  imports: [
    ReactiveFormsModule,
    DatePipe,
    DecimalPipe,
    NgTemplateOutlet,
    MatButtonModule,
    MatFormFieldModule,
    MatInputModule,
    MatIconModule,
    RouterLink,
    StarRating,
  ],
  template: `
    <section>
      <div class="mb-4 flex items-center gap-3">
        <h2 class="text-2xl font-semibold">Reviews</h2>
        @if (reviews().length) {
          <app-star-rating [value]="average()" />
          <span class="opacity-70">{{ average() | number: '1.1-1' }} · {{ reviews().length }} review(s)</span>
        }
      </div>

      @if (auth.isAuthenticated()) {
        @if (!editingId() && !myReview()) {
          <ng-container *ngTemplateOutlet="reviewForm" />
        }
      } @else {
        <p class="mb-6 opacity-70">
          <a routerLink="/login" [queryParams]="{ returnUrl: '/products/' + productId() }">Sign in</a> to write a review.
        </p>
      }

      <ng-template #reviewForm>
        <form [formGroup]="form" (ngSubmit)="save()" class="mb-6 flex flex-col gap-2 rounded-xl border border-black/10 p-4">
          <span class="font-medium">{{ editingId() ? 'Edit your review' : 'Write a review' }}</span>
          <app-star-rating [value]="form.controls.rating.value" [editable]="true" (valueChange)="form.controls.rating.setValue($event)" />
          <mat-form-field subscriptSizing="dynamic">
            <mat-label>Your review</mat-label>
            <textarea matInput rows="3" formControlName="commentBody" maxlength="1256"></textarea>
          </mat-form-field>
          <div class="flex gap-2">
            <button mat-flat-button type="submit" [disabled]="saving() || form.invalid">
              {{ editingId() ? 'Save changes' : 'Post review' }}
            </button>
            @if (editingId()) {
              <button mat-button type="button" (click)="cancelEdit()">Cancel</button>
            }
          </div>
        </form>
      </ng-template>

      @for (review of reviews(); track review.id) {
        @if (editingId() === review.id) {
          <ng-container *ngTemplateOutlet="reviewForm" />
        } @else {
          <article class="border-b border-black/10 py-4">
            <div class="flex items-center gap-2">
              <app-star-rating [value]="review.rating" />
              <span class="font-medium">{{ review.username ?? 'Customer' }}</span>
              <span class="text-sm opacity-60">{{ review.createdAt | date: 'mediumDate' }}</span>
              <span class="flex-1"></span>
              @if (auth.canEditReview(review)) {
                <button mat-icon-button aria-label="Edit review" (click)="startEdit(review)"><mat-icon>edit</mat-icon></button>
                <button mat-icon-button aria-label="Delete review" (click)="remove(review)"><mat-icon>delete</mat-icon></button>
              }
            </div>
            <p class="mt-2 whitespace-pre-line">{{ review.commentBody }}</p>
          </article>
        }
      } @empty {
        <p class="opacity-70">No reviews yet.</p>
      }
    </section>
  `,
})
export class ProductReviews {
  private readonly api = inject(ReviewsApi);
  private readonly notify = inject(NotificationService);
  private readonly confirm = inject(ConfirmService);
  protected readonly auth = inject(AuthStore);

  readonly productId = input.required<string>();

  protected readonly reviews = signal<ReviewReadDto[]>([]);
  protected readonly editingId = signal<string | null>(null);
  protected readonly saving = signal(false);
  protected readonly average = computed(() => {
    const list = this.reviews();
    return list.length ? list.reduce((sum, r) => sum + r.rating, 0) / list.length : 0;
  });
  /** One review per user keeps the page tidy; the form hides once you've written yours. */
  protected readonly myReview = computed(() => this.reviews().find((r) => r.userId === this.auth.user()?.id) ?? null);

  protected readonly form = inject(FormBuilder).nonNullable.group({
    rating: [5, [Validators.required, Validators.min(1), Validators.max(5)]],
    commentBody: ['', [Validators.required, Validators.maxLength(1256)]],
  });

  constructor() {
    effect(() => {
      const id = this.productId();
      untracked(() => this.load(id));
    });
  }

  protected startEdit(review: ReviewReadDto): void {
    this.editingId.set(review.id);
    this.form.setValue({ rating: review.rating, commentBody: review.commentBody });
  }

  protected cancelEdit(): void {
    this.editingId.set(null);
    this.form.reset();
  }

  protected save(): void {
    const user = this.auth.user();
    if (this.form.invalid || !user) return;

    const payload = { ...this.form.getRawValue(), productId: this.productId(), userId: user.id };
    const editing = this.editingId();
    this.saving.set(true);

    (editing ? this.api.update(editing, payload) : this.api.create(payload)).subscribe({
      next: () => {
        this.saving.set(false);
        this.cancelEdit();
        this.notify.success(editing ? 'Review updated.' : 'Thanks for your review!');
        this.load(this.productId());
      },
      error: () => this.saving.set(false),
    });
  }

  protected remove(review: ReviewReadDto): void {
    this.confirm
      .ask({ title: 'Delete review?', message: 'This cannot be undone.', confirmText: 'Delete' })
      .pipe(
        filter(Boolean),
        switchMap(() => this.api.delete(review.id)),
      )
      .subscribe(() => {
        this.notify.success('Review deleted.');
        this.load(this.productId());
      });
  }

  private load(productId: string): void {
    this.api.forProduct(productId).subscribe((reviews) => this.reviews.set(reviews));
  }
}

import { Component, computed, DestroyRef, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl, ReactiveFormsModule } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';
import { MatInputModule } from '@angular/material/input';
import { ActivatedRoute, Router } from '@angular/router';
import { debounceTime, distinctUntilChanged, map, Subscription } from 'rxjs';
import { ProductsApi } from '../../core/api/products.api';
import { problemMessage } from '../../core/http/problem';
import { ProductReadDto } from '../../core/models/dtos';
import { InfiniteScrollDirective } from '../../shared/infinite-scroll.directive';
import { ProductCard } from '../../shared/product-card';
import { EmptyState, Spinner } from '../../shared/states';

const PAGE_SIZE = 24;
const MAX_SEARCH = 100; // the API rejects longer searches

/**
 * Landing page: infinite-scroll catalogue. Without a search the newest products come first; with
 * one, the API's hybrid (full-text + semantic) ranking. The search lives in ?q= so results can be
 * shared and survive a reload.
 */
@Component({
  selector: 'app-catalog-page',
  imports: [
    ReactiveFormsModule,
    MatFormFieldModule,
    MatInputModule,
    MatIconModule,
    MatButtonModule,
    ProductCard,
    InfiniteScrollDirective,
    Spinner,
    EmptyState,
  ],
  template: `
    <section class="mb-6 flex flex-col gap-4 sm:flex-row sm:items-end sm:justify-between">
      <div>
        <h1 class="text-3xl font-semibold tracking-tight">{{ query() ? 'Search results' : 'New arrivals' }}</h1>
        @if (query()) {
          <p class="opacity-70">Best matches for “{{ query() }}”</p>
        }
      </div>

      <mat-form-field appearance="outline" subscriptSizing="dynamic" class="w-full sm:w-96">
        <mat-icon matPrefix>search</mat-icon>
        <input matInput [formControl]="search" placeholder="Search products" [maxlength]="maxSearch" aria-label="Search products" />
        @if (search.value) {
          <button matSuffix mat-icon-button aria-label="Clear search" (click)="search.setValue('')">
            <mat-icon>close</mat-icon>
          </button>
        }
      </mat-form-field>
    </section>

    @if (items().length) {
      <div class="grid grid-cols-2 gap-4 md:grid-cols-3 lg:grid-cols-4">
        @for (product of items(); track product.id) {
          <app-product-card [product]="product" />
        }
      </div>
    }

    @if (loading()) {
      <app-spinner />
    } @else if (error()) {
      <app-empty-state icon="cloud_off" title="Couldn't load products" [message]="error()!">
        <button mat-stroked-button (click)="loadMore()">Try again</button>
      </app-empty-state>
    } @else if (!items().length) {
      <app-empty-state
        icon="search_off"
        [title]="query() ? 'No products match your search' : 'No products yet'"
        [message]="query() ? 'Try different words, or clear the search to browse everything.' : 'Check back soon.'"
      />
    } @else if (canLoadMore()) {
      <div appInfiniteScroll (reached)="loadMore()" class="h-px"></div>
    } @else if (items().length > pageSize) {
      <p class="py-8 text-center text-sm opacity-60">You've reached the end.</p>
    }
  `,
})
export class CatalogPage {
  private readonly api = inject(ProductsApi);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly destroyRef = inject(DestroyRef);

  protected readonly pageSize = PAGE_SIZE;
  protected readonly maxSearch = MAX_SEARCH;
  protected readonly search = new FormControl('', { nonNullable: true });

  protected readonly query = signal('');
  protected readonly items = signal<ProductReadDto[]>([]);
  protected readonly loading = signal(false);
  protected readonly error = signal<string | null>(null);
  private readonly nextCursor = signal<string | null>(null);
  private readonly exhausted = signal(false);
  protected readonly canLoadMore = computed(() => !this.exhausted() && !this.loading() && !this.error());

  private pending?: Subscription;

  constructor() {
    // ?q= is the source of truth: typing updates the URL, the URL drives the results.
    this.route.queryParamMap
      .pipe(
        map((params) => (params.get('q') ?? '').trim()),
        distinctUntilChanged(),
        takeUntilDestroyed(),
      )
      .subscribe((q) => {
        this.search.setValue(q, { emitEvent: false });
        this.restart(q);
      });

    this.search.valueChanges
      .pipe(
        debounceTime(350),
        map((value) => value.trim()),
        distinctUntilChanged(),
        takeUntilDestroyed(),
      )
      .subscribe((q) => void this.router.navigate([], { queryParams: { q: q || null }, replaceUrl: true }));

    this.destroyRef.onDestroy(() => this.pending?.unsubscribe());
  }

  protected loadMore(): void {
    if (this.loading() || this.exhausted()) return;

    this.loading.set(true);
    this.error.set(null);

    this.pending = this.api.catalog(this.query(), this.nextCursor(), PAGE_SIZE).subscribe({
      next: (page) => {
        this.items.update((items) => [...items, ...page.items]);
        this.nextCursor.set(page.nextCursor);
        this.exhausted.set(page.nextCursor === null);
        this.loading.set(false);
      },
      error: (err: unknown) => {
        this.loading.set(false);
        this.error.set(problemMessage(err));
      },
    });
  }

  private restart(q: string): void {
    this.pending?.unsubscribe();
    this.query.set(q);
    this.items.set([]);
    this.nextCursor.set(null);
    this.exhausted.set(false);
    this.loading.set(false);
    this.error.set(null);
    this.loadMore();
  }
}

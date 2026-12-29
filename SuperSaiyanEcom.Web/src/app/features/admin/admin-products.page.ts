import { CurrencyPipe } from '@angular/common';
import { Component, inject, signal } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { MatTableModule } from '@angular/material/table';
import { MatTooltipModule } from '@angular/material/tooltip';
import { RouterLink } from '@angular/router';
import { filter, switchMap } from 'rxjs';
import { ProductsApi } from '../../core/api/products.api';
import { ProductReadDto } from '../../core/models/dtos';
import { NotificationService } from '../../core/notify/notification.service';
import { ConfirmService } from '../../shared/confirm-dialog';
import { ProductImage } from '../../shared/product-image';
import { EmptyState, Spinner } from '../../shared/states';

const PAGE_SIZE = 25;

@Component({
  selector: 'app-admin-products-page',
  imports: [CurrencyPipe, MatButtonModule, MatIconModule, MatTableModule, MatTooltipModule, RouterLink, ProductImage, EmptyState, Spinner],
  template: `
    <div class="mb-4 flex items-center justify-between">
      <p class="opacity-70">Every product, including inactive ones (hidden from the shop).</p>
      <a mat-flat-button routerLink="new"><mat-icon>add</mat-icon> New product</a>
    </div>

    @if (products().length) {
      <div class="overflow-x-auto rounded-xl border border-black/10">
        <table mat-table [dataSource]="products()" class="w-full">
          <ng-container matColumnDef="image">
            <th mat-header-cell *matHeaderCellDef></th>
            <td mat-cell *matCellDef="let p"><app-product-image [src]="p.imageUrls[0]" class="h-10 w-10 rounded" /></td>
          </ng-container>
          <ng-container matColumnDef="title">
            <th mat-header-cell *matHeaderCellDef>Title</th>
            <td mat-cell *matCellDef="let p">
              <a [routerLink]="['/products', p.id]" class="font-medium">{{ p.title }}</a>
            </td>
          </ng-container>
          <ng-container matColumnDef="category">
            <th mat-header-cell *matHeaderCellDef>Category</th>
            <td mat-cell *matCellDef="let p">{{ p.categoryName ?? '—' }}</td>
          </ng-container>
          <ng-container matColumnDef="price">
            <th mat-header-cell *matHeaderCellDef class="!text-right">Price</th>
            <td mat-cell *matCellDef="let p" class="!text-right tabular-nums">{{ p.price | currency }}</td>
          </ng-container>
          <ng-container matColumnDef="stock">
            <th mat-header-cell *matHeaderCellDef class="!text-right">Stock</th>
            <td mat-cell *matCellDef="let p" class="!text-right tabular-nums" [class.text-red-700]="p.quantityInStock === 0">
              {{ p.quantityInStock }}
            </td>
          </ng-container>
          <ng-container matColumnDef="active">
            <th mat-header-cell *matHeaderCellDef>Status</th>
            <td mat-cell *matCellDef="let p">
              <span class="text-sm" [class.opacity-50]="!p.isActive">{{ p.isActive ? 'Active' : 'Inactive' }}</span>
            </td>
          </ng-container>
          <ng-container matColumnDef="actions">
            <th mat-header-cell *matHeaderCellDef></th>
            <td mat-cell *matCellDef="let p" class="!text-right whitespace-nowrap">
              <a mat-icon-button [routerLink]="[p.id, 'edit']" matTooltip="Edit" aria-label="Edit"><mat-icon>edit</mat-icon></a>
              <button mat-icon-button matTooltip="Delete" aria-label="Delete" (click)="remove(p)"><mat-icon>delete</mat-icon></button>
            </td>
          </ng-container>

          <tr mat-header-row *matHeaderRowDef="columns"></tr>
          <tr mat-row *matRowDef="let row; columns: columns"></tr>
        </table>
      </div>
    }

    @if (loading()) {
      <app-spinner />
    } @else if (!products().length) {
      <app-empty-state icon="inventory_2" title="No products yet">
        <a mat-flat-button routerLink="new">Create the first product</a>
      </app-empty-state>
    } @else if (nextCursor()) {
      <div class="mt-4 flex justify-center">
        <button mat-stroked-button (click)="loadMore()">Load more</button>
      </div>
    }
  `,
})
export class AdminProductsPage {
  private readonly api = inject(ProductsApi);
  private readonly notify = inject(NotificationService);
  private readonly confirm = inject(ConfirmService);

  protected readonly columns = ['image', 'title', 'category', 'price', 'stock', 'active', 'actions'];
  protected readonly products = signal<ProductReadDto[]>([]);
  protected readonly nextCursor = signal<string | null>(null);
  protected readonly loading = signal(false);

  constructor() {
    this.loadMore();
  }

  protected loadMore(): void {
    this.loading.set(true);
    this.api.manage(this.nextCursor(), PAGE_SIZE).subscribe({
      next: (page) => {
        this.products.update((list) => [...list, ...page.items]);
        this.nextCursor.set(page.nextCursor);
        this.loading.set(false);
      },
      error: () => this.loading.set(false),
    });
  }

  protected remove(product: ProductReadDto): void {
    this.confirm
      .ask({
        title: `Delete “${product.title}”?`,
        message: 'Products that appear in orders cannot be deleted — mark them inactive instead.',
        confirmText: 'Delete',
      })
      .pipe(
        filter(Boolean),
        switchMap(() => this.api.delete(product.id)),
      )
      .subscribe(() => {
        this.products.update((list) => list.filter((p) => p.id !== product.id));
        this.notify.success('Product deleted.');
      });
  }
}

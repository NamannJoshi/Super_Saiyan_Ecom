import { CurrencyPipe } from '@angular/common';
import { Component, input } from '@angular/core';
import { MatCardModule } from '@angular/material/card';
import { RouterLink } from '@angular/router';
import { ProductReadDto } from '../core/models/dtos';
import { ProductImage } from './product-image';

@Component({
  selector: 'app-product-card',
  imports: [MatCardModule, RouterLink, CurrencyPipe, ProductImage],
  template: `
    @let p = product();
    <a [routerLink]="['/products', p.id]" class="block h-full no-underline">
      <mat-card appearance="outlined" class="h-full overflow-hidden transition-shadow hover:shadow-lg">
        <app-product-image [src]="p.imageUrls[0]" [alt]="p.title" class="aspect-square" />
        <mat-card-content class="flex flex-col gap-1 !pt-3">
          @if (p.categoryName) {
            <span class="text-xs uppercase tracking-wide opacity-60">{{ p.categoryName }}</span>
          }
          <span class="line-clamp-2 font-medium">{{ p.title }}</span>
          <div class="mt-1 flex items-center justify-between">
            <span class="text-lg font-semibold">{{ p.price | currency }}</span>
            @if (p.quantityInStock === 0) {
              <span class="text-xs font-medium text-red-700">Out of stock</span>
            } @else if (p.quantityInStock <= 5) {
              <span class="text-xs font-medium text-amber-700">Only {{ p.quantityInStock }} left</span>
            }
          </div>
        </mat-card-content>
      </mat-card>
    </a>
  `,
})
export class ProductCard {
  readonly product = input.required<ProductReadDto>();
}

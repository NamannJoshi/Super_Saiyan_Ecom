import { Component, input, linkedSignal } from '@angular/core';
import { MatIconModule } from '@angular/material/icon';

/** A product picture that degrades to a placeholder when the URL is missing or broken. */
@Component({
  selector: 'app-product-image',
  imports: [MatIconModule],
  host: { class: 'block overflow-hidden bg-neutral-100' },
  template: `
    @if (src() && !failed()) {
      <img
        [src]="src()"
        [alt]="alt()"
        loading="lazy"
        class="h-full w-full object-cover transition-opacity duration-500 ease-out motion-reduce:transition-none"
        [class.opacity-0]="!loaded()"
        (load)="loaded.set(true)"
        (error)="failed.set(true)"
      />
    } @else {
      <div class="flex h-full w-full items-center justify-center opacity-40">
        <mat-icon>image</mat-icon>
      </div>
    }
  `,
})
export class ProductImage {
  readonly src = input<string | null | undefined>();
  readonly alt = input('');
  // Resets whenever a new src comes in.
  protected readonly failed = linkedSignal({ source: this.src, computation: () => false });
  // Fades the image in once it has loaded; also resets on a new src.
  protected readonly loaded = linkedSignal({ source: this.src, computation: () => false });
}

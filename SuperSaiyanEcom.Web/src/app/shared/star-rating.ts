import { Component, input, output } from '@angular/core';
import { MatIconModule } from '@angular/material/icon';

/** Five stars. Read-only by default (half stars shown); `editable` turns them into buttons. */
@Component({
  selector: 'app-star-rating',
  imports: [MatIconModule],
  host: { class: 'inline-flex items-center text-amber-500' },
  template: `
    @for (star of stars; track star) {
      @if (editable()) {
        <button type="button" class="cursor-pointer leading-none" [attr.aria-label]="star + ' star(s)'" (click)="valueChange.emit(star)">
          <mat-icon>{{ value() >= star ? 'star' : 'star_border' }}</mat-icon>
        </button>
      } @else {
        <mat-icon class="!h-5 !w-5 !text-xl" aria-hidden="true">{{ icon(star) }}</mat-icon>
      }
    }
    @if (!editable()) {
      <span class="sr-only">{{ value() }} out of 5</span>
    }
  `,
})
export class StarRating {
  readonly value = input(0);
  readonly editable = input(false);
  readonly valueChange = output<number>();

  protected readonly stars = [1, 2, 3, 4, 5];

  protected icon(star: number): string {
    const v = this.value();
    if (v >= star) return 'star';
    if (v >= star - 0.5) return 'star_half';
    return 'star_border';
  }
}

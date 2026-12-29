import { Component, input } from '@angular/core';
import { MatIconModule } from '@angular/material/icon';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';

@Component({
  selector: 'app-spinner',
  imports: [MatProgressSpinnerModule],
  template: `<div class="flex justify-center py-10"><mat-spinner [diameter]="diameter()" /></div>`,
})
export class Spinner {
  readonly diameter = input(40);
}

/** Centered icon + message for empty lists, errors and not-found states. Projected content goes below. */
@Component({
  selector: 'app-empty-state',
  imports: [MatIconModule],
  template: `
    <div class="flex flex-col items-center gap-3 py-16 text-center">
      <mat-icon class="!h-12 !w-12 !text-5xl opacity-40">{{ icon() }}</mat-icon>
      <p class="text-lg font-medium">{{ title() }}</p>
      @if (message()) {
        <p class="max-w-md opacity-70">{{ message() }}</p>
      }
      <ng-content />
    </div>
  `,
})
export class EmptyState {
  readonly icon = input('inbox');
  readonly title = input.required<string>();
  readonly message = input<string>();
}

import { Component, input } from '@angular/core';
import { MatCardModule } from '@angular/material/card';

/** The narrow centered card every auth page sits in. */
@Component({
  selector: 'app-auth-card',
  imports: [MatCardModule],
  template: `
    <div class="flex justify-center py-8">
      <mat-card appearance="outlined" class="w-full max-w-md">
        <mat-card-header class="!pb-4">
          <mat-card-title>{{ heading() }}</mat-card-title>
          @if (subheading()) {
            <mat-card-subtitle>{{ subheading() }}</mat-card-subtitle>
          }
        </mat-card-header>
        <mat-card-content>
          <ng-content />
        </mat-card-content>
      </mat-card>
    </div>
  `,
})
export class AuthCard {
  readonly heading = input.required<string>();
  readonly subheading = input<string>();
}

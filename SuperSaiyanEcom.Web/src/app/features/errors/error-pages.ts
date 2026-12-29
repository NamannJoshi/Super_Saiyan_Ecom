import { Component } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { RouterLink } from '@angular/router';
import { EmptyState } from '../../shared/states';

@Component({
  selector: 'app-forbidden-page',
  imports: [EmptyState, MatButtonModule, RouterLink],
  template: `
    <app-empty-state icon="block" title="You don't have access to this page" message="It needs a different account role.">
      <a mat-flat-button routerLink="/">Back to the shop</a>
    </app-empty-state>
  `,
})
export class ForbiddenPage {}

@Component({
  selector: 'app-not-found-page',
  imports: [EmptyState, MatButtonModule, RouterLink],
  template: `
    <app-empty-state icon="explore_off" title="Page not found" message="The page you were looking for doesn't exist.">
      <a mat-flat-button routerLink="/">Back to the shop</a>
    </app-empty-state>
  `,
})
export class NotFoundPage {}

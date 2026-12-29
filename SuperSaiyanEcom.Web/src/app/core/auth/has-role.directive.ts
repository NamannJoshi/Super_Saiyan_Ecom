import { Directive, effect, inject, input, TemplateRef, ViewContainerRef } from '@angular/core';
import { UserRole } from '../models/dtos';
import { AuthStore } from './auth.store';

/**
 * Renders its element only for the given role(s), and reacts to sign-in/out:
 *   <a *appHasRole="'Admin'" routerLink="/admin">Admin</a>
 *   <button *appHasRole="['Admin', 'User']">…</button>
 * Presentation only: the API enforces the real rule.
 */
@Directive({ selector: '[appHasRole]' })
export class HasRoleDirective {
  private readonly template = inject(TemplateRef<unknown>);
  private readonly container = inject(ViewContainerRef);
  private readonly store = inject(AuthStore);

  readonly appHasRole = input.required<UserRole | UserRole[]>();

  private shown = false;

  constructor() {
    effect(() => {
      const roles = ([] as UserRole[]).concat(this.appHasRole());
      const allowed = this.store.hasRole(...roles);

      if (allowed && !this.shown) {
        this.container.createEmbeddedView(this.template);
        this.shown = true;
      } else if (!allowed && this.shown) {
        this.container.clear();
        this.shown = false;
      }
    });
  }
}

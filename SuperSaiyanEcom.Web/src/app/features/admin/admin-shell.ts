import { Component } from '@angular/core';
import { MatIconModule } from '@angular/material/icon';
import { MatTabsModule } from '@angular/material/tabs';
import { RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';

@Component({
  selector: 'app-admin-shell',
  imports: [RouterOutlet, RouterLink, RouterLinkActive, MatTabsModule, MatIconModule],
  template: `
    <h1 class="mb-2 text-3xl font-semibold tracking-tight">Admin</h1>

    <nav mat-tab-nav-bar [tabPanel]="panel" class="mb-6">
      @for (link of links; track link.path) {
        <a mat-tab-link [routerLink]="link.path" routerLinkActive #active="routerLinkActive" [active]="active.isActive">
          <mat-icon class="mr-2">{{ link.icon }}</mat-icon>{{ link.label }}
        </a>
      }
    </nav>

    <mat-tab-nav-panel #panel>
      <router-outlet />
    </mat-tab-nav-panel>
  `,
})
export class AdminShell {
  protected readonly links = [
    { path: 'products', label: 'Products', icon: 'inventory_2' },
    { path: 'categories', label: 'Categories', icon: 'category' },
    { path: 'orders', label: 'Orders', icon: 'local_shipping' },
    { path: 'users', label: 'Users', icon: 'group' },
  ];
}

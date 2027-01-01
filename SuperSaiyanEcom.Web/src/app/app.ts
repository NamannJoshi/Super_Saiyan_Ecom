import { Component, inject } from '@angular/core';
import { MatBadgeModule } from '@angular/material/badge';
import { MatButtonModule } from '@angular/material/button';
import { MatDividerModule } from '@angular/material/divider';
import { MatIconModule } from '@angular/material/icon';
import { MatMenuModule } from '@angular/material/menu';
import { MatToolbarModule } from '@angular/material/toolbar';
import { Router, RouterLink, RouterOutlet } from '@angular/router';
import { AuthService } from './core/auth/auth.service';
import { AuthStore } from './core/auth/auth.store';
import { HasRoleDirective } from './core/auth/has-role.directive';
import { CartStore } from './core/cart/cart.store';
import { LiveOrders } from './core/realtime/live-orders.service';

@Component({
  selector: 'app-root',
  imports: [
    RouterOutlet,
    RouterLink,
    MatToolbarModule,
    MatButtonModule,
    MatIconModule,
    MatBadgeModule,
    MatMenuModule,
    MatDividerModule,
    HasRoleDirective,
  ],
  templateUrl: './app.html',
})
export class App {
  protected readonly auth = inject(AuthStore);
  protected readonly cart = inject(CartStore);
  private readonly authService = inject(AuthService);
  private readonly router = inject(Router);
  protected readonly year = new Date().getFullYear();

  constructor() {
    inject(LiveOrders); // connects while someone is signed in
  }

  protected logout(): void {
    this.authService.logout().subscribe(() => void this.router.navigateByUrl('/'));
  }
}

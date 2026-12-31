import { Routes } from '@angular/router';
import { authGuard, guestGuard, RoleRouteData, roleGuard } from './core/auth/guards';

/*
 * Access mirrors the API's controllers:
 *   public          catalogue, product detail (with reviews), auth pages
 *   signed in       cart, checkout, orders, account          (authGuard)
 *   Admin           /admin/**                                (roleGuard + data.roles)
 * All guards use canMatch, so a lazy chunk is never downloaded by someone who may not open it.
 */
export const routes: Routes = [
  {
    path: '',
    pathMatch: 'full',
    title: 'Shop',
    loadComponent: () => import('./features/catalog/catalog.page').then((m) => m.CatalogPage),
  },
  {
    path: 'products/:id',
    title: 'Product',
    loadComponent: () => import('./features/catalog/product-detail.page').then((m) => m.ProductDetailPage),
  },

  // Auth
  {
    path: 'login',
    title: 'Sign in',
    canMatch: [guestGuard],
    loadComponent: () => import('./features/auth/login.page').then((m) => m.LoginPage),
  },
  {
    path: 'register',
    title: 'Create account',
    canMatch: [guestGuard],
    loadComponent: () => import('./features/auth/register.page').then((m) => m.RegisterPage),
  },
  {
    path: 'forgot-password',
    title: 'Forgot password',
    loadComponent: () => import('./features/auth/forgot-password.page').then((m) => m.ForgotPasswordPage),
  },
  {
    path: 'reset-password',
    title: 'Reset password',
    loadComponent: () => import('./features/auth/reset-password.page').then((m) => m.ResetPasswordPage),
  },

  // Signed-in users
  {
    path: 'cart',
    title: 'Cart',
    canMatch: [authGuard],
    loadComponent: () => import('./features/cart/cart.page').then((m) => m.CartPage),
  },
  {
    path: 'checkout',
    canMatch: [authGuard],
    children: [
      {
        path: '',
        title: 'Checkout',
        loadComponent: () => import('./features/checkout/checkout.page').then((m) => m.CheckoutPage),
      },
      {
        path: 'success',
        title: 'Payment received',
        loadComponent: () => import('./features/checkout/checkout-result.page').then((m) => m.CheckoutSuccessPage),
      },
      {
        path: 'cancel',
        title: 'Payment cancelled',
        loadComponent: () => import('./features/checkout/checkout-result.page').then((m) => m.CheckoutCancelPage),
      },
    ],
  },
  {
    path: 'orders',
    title: 'My orders',
    canMatch: [authGuard],
    loadComponent: () => import('./features/orders/my-orders.page').then((m) => m.MyOrdersPage),
  },
  {
    path: 'orders/:id',
    title: 'Track order',
    canMatch: [authGuard],
    loadComponent: () => import('./features/orders/order-tracker.page').then((m) => m.OrderTrackerPage),
  },
  {
    path: 'account',
    canMatch: [authGuard],
    children: [
      { path: '', pathMatch: 'full', redirectTo: 'profile' },
      {
        path: 'profile',
        title: 'Profile',
        loadComponent: () => import('./features/account/profile.page').then((m) => m.ProfilePage),
      },
      {
        path: 'addresses',
        title: 'Addresses',
        loadComponent: () => import('./features/account/addresses.page').then((m) => m.AddressesPage),
      },
    ],
  },

  // Admin
  {
    path: 'admin',
    canMatch: [roleGuard],
    data: { roles: ['Admin'] } satisfies RoleRouteData,
    loadChildren: () => import('./features/admin/admin.routes').then((m) => m.adminRoutes),
  },

  {
    path: 'forbidden',
    title: 'Not allowed',
    loadComponent: () => import('./features/errors/error-pages').then((m) => m.ForbiddenPage),
  },
  {
    path: '**',
    title: 'Not found',
    loadComponent: () => import('./features/errors/error-pages').then((m) => m.NotFoundPage),
  },
];

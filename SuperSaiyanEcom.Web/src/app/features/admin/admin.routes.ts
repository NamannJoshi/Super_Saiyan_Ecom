import { Routes } from '@angular/router';
import { AdminShell } from './admin-shell';

/** Mounted under /admin behind roleGuard (Admin only) in app.routes.ts. */
export const adminRoutes: Routes = [
  {
    path: '',
    component: AdminShell,
    children: [
      { path: '', pathMatch: 'full', redirectTo: 'products' },
      {
        path: 'products',
        title: 'Admin · Products',
        loadComponent: () => import('./admin-products.page').then((m) => m.AdminProductsPage),
      },
      {
        path: 'products/new',
        title: 'Admin · New product',
        loadComponent: () => import('./admin-product-form.page').then((m) => m.AdminProductFormPage),
      },
      {
        path: 'products/:id/edit',
        title: 'Admin · Edit product',
        loadComponent: () => import('./admin-product-form.page').then((m) => m.AdminProductFormPage),
      },
      {
        path: 'categories',
        title: 'Admin · Categories',
        loadComponent: () => import('./admin-categories.page').then((m) => m.AdminCategoriesPage),
      },
      {
        path: 'orders',
        title: 'Admin · Orders',
        loadComponent: () => import('./admin-orders.page').then((m) => m.AdminOrdersPage),
      },
      {
        path: 'users',
        title: 'Admin · Users',
        loadComponent: () => import('./admin-users.page').then((m) => m.AdminUsersPage),
      },
    ],
  },
];

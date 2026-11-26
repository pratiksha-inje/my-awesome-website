import { roleGuard } from './services/role.guard';
import { Routes } from '@angular/router';
import { authGuard } from './services/auth.guard';

export const routes: Routes = [
  { path: 'b2b', canActivate: [roleGuard], data: { roles: ['Buyer', 'Approver'] }, loadComponent: () => import('./b2b/b2b.component').then(m => m.B2BComponent) },
  { path: 'accounting', canActivate: [roleGuard], data: { roles: ['AccountingAdmin'] }, loadComponent: () => import('./accounting/accounting.component').then(m => m.AccountingComponent) },
	{ path: '', pathMatch: 'full', redirectTo: 'products' },
	{ path: 'products', loadComponent: () => import('./components/product-list/product-list.component').then((m) => m.ProductListComponent) },
  { path: 'products/:id', loadComponent: () => import('./components/product-list/product-detail.component').then(m => m.ProductDetailComponent) },
  { path: 'orders', canActivate: [authGuard], loadComponent: () => import('./checkout/orders.component').then(m => m.OrdersComponent) },
  { path: 'orders/:id', canActivate: [authGuard], loadComponent: () => import('./checkout/orders.component').then(m => m.OrdersComponent) },
  { path: 'cart', loadComponent: () => import('./components/cart/cart.component').then((m) => m.CartComponent) },
	{ path: 'auth', loadComponent: () => import('./auth/auth.component').then((m) => m.AuthComponent) },
	{ path: 'checkout', canActivate: [authGuard], loadComponent: () => import('./checkout/checkout.component').then((m) => m.CheckoutComponent) },
	{ path: 'about', loadComponent: () => import('./about/about.component').then((m) => m.AboutComponent) },
	{ path: 'services', loadComponent: () => import('./services/services.component').then((m) => m.ServicesComponent) },
	{ path: 'contact', loadComponent: () => import('./contact/contact.component').then((m) => m.ContactComponent) },
	{ path: '500', loadComponent: () => import('./not-found/store-error.component').then(m => m.StoreErrorComponent) },
  { path: '404', loadComponent: () => import('./not-found/not-found.component').then((m) => m.NotFoundComponent) },
	{ path: '**', redirectTo: '404' }
];

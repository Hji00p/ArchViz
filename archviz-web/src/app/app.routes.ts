import { inject } from '@angular/core';
import { CanActivateFn, Router, Routes } from '@angular/router';
import { AuthService } from './core/auth.service';
import { roleGuard, signedInGuard, signedOutGuard } from './core/guards';
import { Shell } from './layout/shell';

// Feature pages are loaded on demand, so each role downloads only the code it uses.
export const routes: Routes = [
  {
    path: 'login',
    canActivate: [signedOutGuard],
    loadComponent: () => import('./features/auth/auth-pages').then((m) => m.LoginPage),
  },
  {
    path: 'register',
    canActivate: [signedOutGuard],
    loadComponent: () => import('./features/auth/auth-pages').then((m) => m.RegisterPage),
  },
  {
    path: 'forgot-password',
    loadComponent: () => import('./features/auth/auth-pages').then((m) => m.ForgotPasswordPage),
  },
  {
    path: 'reset-password',
    loadComponent: () => import('./features/auth/auth-pages').then((m) => m.ResetPasswordPage),
  },
  {
    path: 'confirm-email',
    loadComponent: () => import('./features/auth/auth-pages').then((m) => m.ConfirmEmailPage),
  },
  {
    path: '',
    component: Shell,
    canActivate: [signedInGuard],
    children: [
      {
        path: 'client',
        canActivate: [roleGuard('Client')],
        children: [
          { path: 'orders', loadComponent: () => import('./features/client/client-orders').then((m) => m.ClientOrdersPage) },
          { path: 'orders/:orderId', loadComponent: () => import('./features/client/client-order').then((m) => m.ClientOrderPage) },
        ],
      },
      {
        path: 'manager',
        canActivate: [roleGuard('Manager')],
        children: [
          { path: 'queue', loadComponent: () => import('./features/manager/manager-lists').then((m) => m.OrderQueuePage) },
          { path: 'orders', loadComponent: () => import('./features/manager/manager-lists').then((m) => m.ManagedOrdersPage) },
          { path: 'requests', loadComponent: () => import('./features/manager/manager-lists').then((m) => m.WorkflowRequestsPage) },
          { path: 'orders/:orderId', loadComponent: () => import('./features/manager/manager-order').then((m) => m.ManagerOrderPage) },
          {
            path: 'orders/:orderId/scenes/:sceneId',
            loadComponent: () => import('./features/manager/manager-scene').then((m) => m.ManagerScenePage),
          },
        ],
      },
      {
        path: 'visualizer',
        canActivate: [roleGuard('Visualizer')],
        children: [
          { path: 'scenes', loadComponent: () => import('./features/visualizer/visualizer-pages').then((m) => m.MyScenesPage) },
          { path: 'scenes/:sceneId', loadComponent: () => import('./features/visualizer/visualizer-pages').then((m) => m.MyScenePage) },
        ],
      },
      {
        path: 'admin',
        canActivate: [roleGuard('Admin')],
        children: [
          { path: 'users', loadComponent: () => import('./features/admin/admin-pages').then((m) => m.AdminUsersPage) },
          { path: 'models', loadComponent: () => import('./features/admin/admin-pages').then((m) => m.AdminModelsPage) },
          { path: 'audit', loadComponent: () => import('./features/admin/admin-pages').then((m) => m.AdminAuditPage) },
        ],
      },
      { path: 'notifications', loadComponent: () => import('./features/notifications-page').then((m) => m.NotificationsPage) },
      { path: '', pathMatch: 'full', redirectTo: 'start' },
      { path: 'start', canActivate: [startRedirect], children: [] },
    ],
  },
  { path: '**', redirectTo: '' },
];

/** Sends the user from "/" to the start page of their role. */
function startRedirect(): ReturnType<CanActivateFn> {
  const auth = inject(AuthService);
  return inject(Router).createUrlTree([auth.homePath()]);
}

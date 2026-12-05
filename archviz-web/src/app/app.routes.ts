import { inject } from '@angular/core';
import { CanActivateFn, Router, Routes } from '@angular/router';
import { AuthService } from './core/auth.service';
import { guestOnly, roleGuard, signedInGuard, signedOutGuard } from './core/guards';
import { Shell } from './layout/shell/shell';

// Feature pages are loaded on demand, so each role downloads only the code it uses.
export const routes: Routes = [
  {
    // the public landing page for guests; a signed-in user goes on to the shell's start page below
    path: '',
    pathMatch: 'full',
    canMatch: [guestOnly],
    loadComponent: () => import('./features/landing/landing').then((m) => m.LandingPage),
  },
  {
    path: 'login',
    canActivate: [signedOutGuard],
    loadComponent: () => import('./features/auth/login/login').then((m) => m.LoginPage),
  },
  {
    path: 'register',
    canActivate: [signedOutGuard],
    loadComponent: () => import('./features/auth/register/register').then((m) => m.RegisterPage),
  },
  {
    path: 'forgot-password',
    loadComponent: () =>
      import('./features/auth/forgot-password/forgot-password').then((m) => m.ForgotPasswordPage),
  },
  {
    path: 'reset-password',
    loadComponent: () =>
      import('./features/auth/reset-password/reset-password').then((m) => m.ResetPasswordPage),
  },
  {
    path: 'confirm-email',
    loadComponent: () =>
      import('./features/auth/confirm-email/confirm-email').then((m) => m.ConfirmEmailPage),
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
          {
            path: 'orders',
            loadComponent: () =>
              import('./features/client/orders/client-orders').then((m) => m.ClientOrdersPage),
          },
          {
            path: 'orders/:orderId',
            loadComponent: () =>
              import('./features/client/order/client-order').then((m) => m.ClientOrderPage),
          },
        ],
      },
      {
        path: 'manager',
        canActivate: [roleGuard('Manager')],
        children: [
          {
            path: 'queue',
            loadComponent: () =>
              import('./features/manager/queue/order-queue').then((m) => m.OrderQueuePage),
          },
          {
            path: 'orders',
            loadComponent: () =>
              import('./features/manager/orders/managed-orders').then((m) => m.ManagedOrdersPage),
          },
          {
            path: 'requests',
            loadComponent: () =>
              import('./features/manager/requests/workflow-requests').then(
                (m) => m.WorkflowRequestsPage,
              ),
          },
          {
            path: 'orders/:orderId',
            loadComponent: () =>
              import('./features/manager/order/manager-order').then((m) => m.ManagerOrderPage),
          },
          {
            path: 'orders/:orderId/scenes/:sceneId',
            loadComponent: () =>
              import('./features/manager/scene/manager-scene').then((m) => m.ManagerScenePage),
          },
        ],
      },
      {
        path: 'visualizer',
        canActivate: [roleGuard('Visualizer')],
        children: [
          {
            path: 'scenes',
            loadComponent: () =>
              import('./features/visualizer/scenes/my-scenes').then((m) => m.MyScenesPage),
          },
          {
            path: 'scenes/:sceneId',
            loadComponent: () =>
              import('./features/visualizer/scene/my-scene').then((m) => m.MyScenePage),
          },
        ],
      },
      {
        path: 'admin',
        canActivate: [roleGuard('Admin')],
        children: [
          {
            path: 'users',
            loadComponent: () =>
              import('./features/admin/users/admin-users').then((m) => m.AdminUsersPage),
          },
          {
            path: 'models',
            loadComponent: () =>
              import('./features/admin/models/admin-models').then((m) => m.AdminModelsPage),
          },
          {
            path: 'audit',
            loadComponent: () =>
              import('./features/admin/audit/admin-audit').then((m) => m.AdminAuditPage),
          },
        ],
      },
      {
        path: 'notifications',
        loadComponent: () =>
          import('./features/notifications/notifications').then((m) => m.NotificationsPage),
      },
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

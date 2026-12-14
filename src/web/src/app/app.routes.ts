import { Routes } from '@angular/router';
import { authGuard, guestGuard, roleGuard } from './core/auth/auth.guards';

export const routes: Routes = [
  {
    path: 'login',
    canActivate: [guestGuard],
    title: 'Sign in · Helpdesk Admin',
    loadComponent: () => import('./features/auth/login.page').then((m) => m.LoginPage),
  },
  {
    path: '',
    canActivate: [authGuard],
    loadComponent: () => import('./layout/shell').then((m) => m.Shell),
    children: [
      { path: '', pathMatch: 'full', redirectTo: 'dashboard' },
      {
        path: 'dashboard',
        title: 'Dashboard · Helpdesk Admin',
        loadComponent: () => import('./features/dashboard/dashboard.page').then((m) => m.DashboardPage),
      },
      {
        path: 'tickets',
        title: 'Tickets · Helpdesk Admin',
        loadComponent: () => import('./features/tickets/tickets.page').then((m) => m.TicketsPage),
      },
      {
        path: 'tickets/:id',
        title: 'Ticket · Helpdesk Admin',
        loadComponent: () => import('./features/tickets/ticket-detail.page').then((m) => m.TicketDetailPage),
      },
      {
        path: 'customers',
        title: 'Customers · Helpdesk Admin',
        loadComponent: () => import('./features/customers/customers.page').then((m) => m.CustomersPage),
      },
      {
        path: 'customers/:id',
        title: 'Customer · Helpdesk Admin',
        loadComponent: () =>
          import('./features/customers/customer-detail.page').then((m) => m.CustomerDetailPage),
      },
      {
        path: 'users',
        title: 'Users · Helpdesk Admin',
        canActivate: [roleGuard('Admin')],
        loadComponent: () => import('./features/users/users.page').then((m) => m.UsersPage),
      },
      {
        path: '**',
        title: 'Not found · Helpdesk Admin',
        loadComponent: () => import('./features/not-found/not-found.page').then((m) => m.NotFoundPage),
      },
    ],
  },
];

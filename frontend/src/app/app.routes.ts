import { Routes } from '@angular/router';

export const routes: Routes = [
  { path: '', pathMatch: 'full', redirectTo: 'tickets' },
  {
    path: 'tickets',
    loadComponent: () => import('./features/tickets/ticket-list/ticket-list').then(m => m.TicketList),
    title: 'Tickets · Helpdesk'
  },
  {
    path: 'tickets/new',
    loadComponent: () => import('./features/tickets/ticket-create/ticket-create').then(m => m.TicketCreate),
    title: 'Nuevo ticket · Helpdesk'
  },
  {
    path: 'tickets/:id',
    loadComponent: () => import('./features/tickets/ticket-detail/ticket-detail').then(m => m.TicketDetailComponent),
    title: 'Detalle · Helpdesk'
  },
  { path: '**', redirectTo: 'tickets' }
];

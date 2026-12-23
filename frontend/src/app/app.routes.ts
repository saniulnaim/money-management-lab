import { Routes } from '@angular/router';

export const routes: Routes = [
  { path: '', pathMatch: 'full', redirectTo: 'issuing/top-ups' },
  {
    path: 'issuing/top-ups',
    title: 'Fund Issuing balance · Stripe Lab',
    loadComponent: () => import('./features/issuing/top-up-page/top-up-page').then((m) => m.TopUpPage),
  },
  { path: '**', redirectTo: 'issuing/top-ups' },
];

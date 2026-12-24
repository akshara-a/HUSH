import { Routes } from '@angular/router';

export const routes: Routes = [
  {
    path: '',
    loadComponent: () => import('./features/landing/landing.component').then((m) => m.LandingComponent),
    title: 'HUSH — Let it out. Leave it here.'
  },
  {
    path: 'write',
    loadComponent: () => import('./features/writing-room/writing-room.component').then((m) => m.WritingRoomComponent),
    title: 'Writing Room — HUSH'
  },
  {
    path: 'wall',
    loadComponent: () => import('./features/anonymous-wall/anonymous-wall.component').then((m) => m.AnonymousWallComponent),
    title: 'Anonymous Wall — HUSH'
  },
  {
    path: 'letters/:id',
    loadComponent: () => import('./features/letter-detail/letter-detail.component').then((m) => m.LetterDetailComponent),
    title: 'A Letter — HUSH'
  },
  {
    path: 'let-it-go',
    loadComponent: () => import('./features/let-it-go/let-it-go.component').then((m) => m.LetItGoComponent),
    title: 'Let It Go — HUSH'
  },
  {
    path: 'companion',
    loadComponent: () => import('./features/companion/companion.component').then((m) => m.CompanionComponent),
    title: 'Quiet Companion — HUSH'
  },
  {
    path: '**',
    redirectTo: ''
  }
];

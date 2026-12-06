import { Routes } from '@angular/router';

export const routes: Routes = [
  {
    path: '',
    pathMatch: 'full',
    title: 'People | Stargate',
    loadComponent: () => import('./people/people-page/people-page').then((m) => m.PeoplePage),
  },
  {
    path: 'people/:name',
    title: 'Astronaut duties | Stargate',
    loadComponent: () =>
      import('./astronaut-duties/astronaut-duties-page/astronaut-duties-page').then(
        (m) => m.AstronautDutiesPage,
      ),
  },
  {
    path: 'logs',
    title: 'Logs | Stargate',
    loadComponent: () => import('./process-logs/logs-page/logs-page').then((m) => m.LogsPage),
  },
];

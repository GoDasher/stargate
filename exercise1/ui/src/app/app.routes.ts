import { Routes } from '@angular/router';

export const routes: Routes = [
  {
    path: 'people/:name',
    title: 'Astronaut duties | Stargate',
    loadComponent: () =>
      import('./astronaut-duties/astronaut-duties-page/astronaut-duties-page').then(
        (m) => m.AstronautDutiesPage,
      ),
  },
];

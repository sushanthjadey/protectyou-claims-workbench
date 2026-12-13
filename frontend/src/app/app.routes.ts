import { Routes } from '@angular/router';

export const routes: Routes = [
  {
    path: '',
    loadComponent: () =>
      import('./core/app-shell/app-shell.component').then((module) => module.AppShellComponent),
    children: [
      { path: '', pathMatch: 'full', redirectTo: 'workbench' },
      {
        path: 'workbench',
        loadComponent: () =>
          import('./features/workbench/workbench-home/workbench-home.component').then(
            (module) => module.WorkbenchHomeComponent,
          ),
        data: { breadcrumb: 'My caseload' },
      },
    ],
  },
  { path: '**', redirectTo: 'workbench' },
];

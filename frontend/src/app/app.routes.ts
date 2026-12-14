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
        data: { breadcrumb: 'Claims Dashboard' },
      },
      {
        path: 'claims',
        loadComponent: () =>
          import('./features/workbench/claims-queue/claims-queue.component').then(
            (module) => module.ClaimsQueueComponent,
          ),
        data: { breadcrumb: 'Claims Work Queue' },
      },
      {
        path: 'claims/:claimId',
        loadComponent: () =>
          import('./features/claim-detail/claim-detail-page/claim-detail-page.component').then(
            (module) => module.ClaimDetailPageComponent,
          ),
        children: [
          { path: '', pathMatch: 'full', redirectTo: 'overview' },
          {
            path: 'overview',
            loadComponent: () =>
              import('./features/claim-detail/claim-overview/claim-overview.component').then(
                (module) => module.ClaimOverviewComponent,
              ),
          },
          {
            path: 'activity',
            loadComponent: () =>
              import('./features/claim-activity/claim-activity-page/claim-activity-page.component').then(
                (module) => module.ClaimActivityPageComponent,
              ),
          },
          {
            path: 'documents',
            loadComponent: () =>
              import('./features/documents/claim-documents-page/claim-documents-page.component').then(
                (module) => module.ClaimDocumentsPage,
              ),
          },
          {
            path: 'communications',
            loadComponent: () =>
              import('./features/communications/claim-communications-page/claim-communications-page.component').then(
                (module) => module.ClaimCommunicationsPage,
              ),
          },
        ],
      },
    ],
  },
  { path: '**', redirectTo: 'workbench' },
];

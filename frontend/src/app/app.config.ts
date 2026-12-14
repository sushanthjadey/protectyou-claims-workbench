import { ApplicationConfig, provideBrowserGlobalErrorListeners } from '@angular/core';
import { provideHttpClient, withInterceptors } from '@angular/common/http';
import { provideRouter, withComponentInputBinding } from '@angular/router';
import { problemDetailsInterceptor } from './core/http/problem-details.interceptor';
import { routes } from './app.routes';
import { CLAIMS_DATA_PROVIDER } from './features/claims/data-access/claims-data-provider';
import { ApiClaimsDataProvider } from './features/claims/data-access/api-claims-data-provider';
import { MockClaimsDataProvider } from './features/claims/data-access/mock-claims-data-provider';
import { environment } from '../environments/environment';

export const appConfig: ApplicationConfig = {
  providers: [
    provideBrowserGlobalErrorListeners(),
    provideRouter(routes, withComponentInputBinding()),
    provideHttpClient(withInterceptors([problemDetailsInterceptor])),
    {
      provide: CLAIMS_DATA_PROVIDER,
      useClass: environment.useMockData ? MockClaimsDataProvider : ApiClaimsDataProvider,
    },
  ],
};

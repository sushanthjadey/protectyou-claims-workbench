import { HttpClient, provideHttpClient, withInterceptors } from '@angular/common/http';
import { provideHttpClientTesting, HttpTestingController } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { firstValueFrom } from 'rxjs';
import { ApiProblemError, problemDetailsInterceptor } from './problem-details.interceptor';

describe('problemDetailsInterceptor', () => {
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(withInterceptors([problemDetailsInterceptor])),
        provideHttpClientTesting(),
      ],
    });
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('normalizes RFC Problem Details responses without losing field errors', async () => {
    const request = firstValueFrom(TestBed.inject(HttpClient).get('/api/v1/claims'));
    http.expectOne('/api/v1/claims').flush(
      {
        title: 'Validation failed',
        detail: 'Correct the highlighted values.',
        traceId: 'trace-123',
        errors: { pageSize: ['Page size must be between 1 and 100.'] },
      },
      { status: 400, statusText: 'Bad Request' },
    );

    const error = await request.catch((reason: unknown) => reason as ApiProblemError);
    expect(error).toBeInstanceOf(ApiProblemError);
    expect(error).toMatchObject({
      status: 400,
      title: 'Validation failed',
      detail: 'Correct the highlighted values.',
      traceId: 'trace-123',
      fieldErrors: { pageSize: ['Page size must be between 1 and 100.'] },
    });
  });

  it('uses safe fallback text for non-Problem Details errors', async () => {
    const request = firstValueFrom(TestBed.inject(HttpClient).get('/api/v1/claims'));
    http.expectOne('/api/v1/claims').flush('internal error', {
      status: 500,
      statusText: 'Server Error',
    });

    const error = await request.catch((reason: unknown) => reason as ApiProblemError);
    expect(error).toBeInstanceOf(ApiProblemError);
    expect(error).toMatchObject({
      status: 500,
      title: 'Request failed',
      detail: 'The request could not be completed. Try again.',
    });
  });
});

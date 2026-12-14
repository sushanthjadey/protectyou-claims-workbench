import { HttpErrorResponse, HttpInterceptorFn } from '@angular/common/http';
import { catchError, from, map, Observable, of, switchMap, throwError } from 'rxjs';

export interface ProblemDetails {
  readonly type?: string;
  readonly title?: string;
  readonly status?: number;
  readonly detail?: string;
  readonly instance?: string;
  readonly traceId?: string;
  readonly errors?: Readonly<Record<string, readonly string[]>>;
}

export class ApiProblemError extends Error {
  constructor(
    readonly status: number,
    readonly title: string,
    readonly detail: string,
    readonly traceId?: string,
    readonly fieldErrors: Readonly<Record<string, readonly string[]>> = {},
  ) {
    super(detail || title);
    this.name = 'ApiProblemError';
  }
}

export const problemDetailsInterceptor: HttpInterceptorFn = (request, next) =>
  next(request).pipe(
    catchError((error: unknown) => {
      if (!(error instanceof HttpErrorResponse)) {
        return throwError(() => error);
      }

      return readProblemDetails(error).pipe(
        catchError(() => of(undefined)),
        switchMap((problem) =>
          throwError(
            () =>
              new ApiProblemError(
                error.status,
                problem?.title ?? 'Request failed',
                problem?.detail ?? 'The request could not be completed. Try again.',
                problem?.traceId,
                problem?.errors,
              ),
          ),
        ),
      );
    }),
  );

function readProblemDetails(error: HttpErrorResponse): Observable<ProblemDetails | undefined> {
  if (isProblemDetails(error.error)) return of(error.error);

  // Angular exposes non-2xx responses to responseType='blob' calls as Blob.
  // Only parse recognized JSON problem media types; never display or log raw body text.
  if (!(error.error instanceof Blob)) return of(undefined);

  const contentType = (
    error.headers.get('Content-Type') ||
    error.error.type ||
    ''
  )
    .split(';', 1)[0]
    .trim()
    .toLowerCase();

  if (contentType !== 'application/problem+json' && contentType !== 'application/json') {
    return of(undefined);
  }

  return from(error.error.text()).pipe(
    map((body) => {
      if (!body) return undefined;
      try {
        const parsed: unknown = JSON.parse(body);
        return isProblemDetails(parsed) ? parsed : undefined;
      } catch {
        return undefined;
      }
    }),
  );
}

function isProblemDetails(value: unknown): value is ProblemDetails {
  return typeof value === 'object' && value !== null && !Array.isArray(value);
}

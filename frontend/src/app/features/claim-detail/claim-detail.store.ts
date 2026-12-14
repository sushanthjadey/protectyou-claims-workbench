import { DestroyRef, Injectable, inject, signal } from '@angular/core';
import { catchError, map, Observable, of, Subject, switchMap, tap } from 'rxjs';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { ApiProblemError } from '../../core/http/problem-details.interceptor';
import {
  CLAIMS_DATA_PROVIDER,
  ClaimsDataProvider,
} from '../claims/data-access/claims-data-provider';
import { ClaimDetailResponse, UpdateClaimStatusRequest } from '../claims/data-access/claims.models';

@Injectable()
export class ClaimDetailStore {
  private readonly data = inject<ClaimsDataProvider>(CLAIMS_DATA_PROVIDER);
  private readonly destroyRef = inject(DestroyRef);
  private readonly requests = new Subject<string>();

  readonly claimId = signal('');
  readonly response = signal<ClaimDetailResponse | null>(null);
  readonly loading = signal(true);
  readonly error = signal<ApiProblemError | null>(null);

  constructor() {
    this.requests
      .pipe(
        tap(() => {
          this.loading.set(true);
          this.error.set(null);
          this.response.set(null);
        }),
        switchMap((claimId) =>
          this.data.getClaim(claimId).pipe(
            map((response) => ({ response, error: null as ApiProblemError | null })),
            catchError((error: unknown) => of({ response: null, error: this.asProblem(error) })),
          ),
        ),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe(({ response, error }) => {
        this.response.set(response);
        this.error.set(error);
        this.loading.set(false);
      });
  }

  load(claimId: string): void {
    this.claimId.set(claimId);
    this.requests.next(claimId);
  }

  retry(): void {
    if (this.claimId()) this.load(this.claimId());
  }

  updateStatus(request: UpdateClaimStatusRequest): Observable<ClaimDetailResponse> {
    const current = this.response();
    if (!current?.etag) {
      return new Observable((subscriber) => {
        subscriber.error(
          new ApiProblemError(
            409,
            'Claim version unavailable',
            'Reload this claim before updating its status.',
          ),
        );
      });
    }
    return this.data
      .updateStatus(this.claimId(), current.etag, request)
      .pipe(tap((response) => this.response.set(response)));
  }

  private asProblem(error: unknown): ApiProblemError {
    return error instanceof ApiProblemError
      ? error
      : new ApiProblemError(
          500,
          'Claim unavailable',
          'Claim details could not be loaded. Try again.',
        );
  }
}

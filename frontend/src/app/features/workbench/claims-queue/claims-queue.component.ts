import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  computed,
  inject,
  signal,
} from '@angular/core';
import { DatePipe, DecimalPipe } from '@angular/common';
import { FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import {
  catchError,
  distinctUntilChanged,
  map,
  of,
  startWith,
  Subject,
  switchMap,
  tap,
} from 'rxjs';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { AlertComponent } from '../../../shared/ui/alert/alert.component';
import { IconComponent } from '../../../shared/ui/icon/icon.component';
import { StatusBadgeComponent } from '../../../shared/ui/status-badge/status-badge.component';
import { EmptyStateComponent } from '../../../shared/ui/empty-state/empty-state.component';
import { ErrorStateComponent } from '../../../shared/ui/error-state/error-state.component';
import { LoadingIndicatorComponent } from '../../../shared/ui/loading-indicator/loading-indicator.component';
import { claimTypeIcon } from '../../../shared/ui/icon/claim-type-icon';
import { ApiProblemError } from '../../../core/http/problem-details.interceptor';
import {
  CLAIMS_DATA_PROVIDER,
  ClaimsDataProvider,
} from '../../claims/data-access/claims-data-provider';
import {
  ClaimListItem,
  ClaimQuery,
  ClaimSort,
  ClaimStatus,
  Market,
  PagedClaims,
  SortDirection,
} from '../../claims/data-access/claims.models';

const DEFAULT_QUERY: ClaimQuery = {
  search: '',
  status: '',
  claimType: '',
  marketCode: '',
  page: 1,
  pageSize: 5,
  sort: 'lastActivityAt',
  direction: 'desc',
};

const CLAIM_STATUSES: readonly ClaimStatus[] = [
  'Reported',
  'UnderReview',
  'AwaitingInformation',
  'Approved',
  'Declined',
  'Settled',
  'Closed',
];

@Component({
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [
    AlertComponent,
    DatePipe,
    DecimalPipe,
    EmptyStateComponent,
    ErrorStateComponent,
    IconComponent,
    LoadingIndicatorComponent,
    ReactiveFormsModule,
    RouterLink,
    StatusBadgeComponent,
  ],
  selector: 'py-claims-queue',
  styleUrl: './claims-queue.component.scss',
  templateUrl: './claims-queue.component.html',
})
export class ClaimsQueueComponent {
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly destroyRef = inject(DestroyRef);
  private readonly data = inject<ClaimsDataProvider>(CLAIMS_DATA_PROVIDER);
  private readonly requests = new Subject<ClaimQuery>();

  readonly query = signal(DEFAULT_QUERY);
  readonly result = signal<PagedClaims | null>(null);
  readonly loading = signal(true);
  readonly error = signal<ApiProblemError | null>(null);
  readonly markets = signal<readonly Market[]>([]);
  readonly marketsError = signal<ApiProblemError | null>(null);
  readonly statuses = CLAIM_STATUSES;
  protected readonly claimIcon = claimTypeIcon;
  readonly claimQueryParams = computed(() => this.toParams(this.query()));
  readonly pageCount = computed(() =>
    Math.max(1, Math.ceil((this.result()?.totalCount ?? 0) / this.query().pageSize)),
  );
  readonly pageNumbers = computed(() => {
    const current = this.query().page;
    const start = Math.max(1, Math.min(current - 2, this.pageCount() - 4));
    return Array.from({ length: Math.min(5, this.pageCount()) }, (_, index) => start + index);
  });
  readonly form = new FormGroup({
    search: new FormControl('', { nonNullable: true, validators: [Validators.maxLength(100)] }),
    status: new FormControl('', { nonNullable: true }),
    claimType: new FormControl('', { nonNullable: true, validators: [Validators.maxLength(100)] }),
    marketCode: new FormControl('', { nonNullable: true, validators: [Validators.maxLength(10)] }),
  });

  constructor() {
    this.requests
      .pipe(
        tap(() => {
          this.loading.set(true);
          this.error.set(null);
        }),
        switchMap((query) =>
          this.data.searchClaims(query).pipe(
            map((result) => ({ result, error: null as ApiProblemError | null })),
            catchError((error: unknown) => of({ result: null, error: this.asProblem(error) })),
          ),
        ),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe(({ result, error }) => {
        this.loading.set(false);
        this.result.set(result);
        this.error.set(error);
      });

    this.route.queryParamMap
      .pipe(
        startWith(this.route.snapshot.queryParamMap),
        map((params) => this.queryFromParams(params)),
        distinctUntilChanged((left, right) => JSON.stringify(left) === JSON.stringify(right)),
        tap((query) => {
          this.query.set(query);
          this.form.setValue(
            {
              search: query.search,
              status: query.status,
              claimType: query.claimType,
              marketCode: query.marketCode,
            },
            { emitEvent: false },
          );
          this.requests.next(query);
        }),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe();

    this.data
      .getMarkets()
      .pipe(
        tap(() => this.marketsError.set(null)),
        catchError((error: unknown) => {
          this.marketsError.set(
            error instanceof ApiProblemError
              ? error
              : new ApiProblemError(
                  500,
                  'Market filter options unavailable',
                  'Market filtering is temporarily unavailable. You can still search claims without it.',
                ),
          );
          return of([] as readonly Market[]);
        }),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((markets) => this.markets.set(markets));
  }

  applyFilters(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }
    const value = this.form.getRawValue();
    this.navigate({ ...this.query(), ...value, page: 1 });
  }

  resetFilters(): void {
    this.form.reset({ search: '', status: '', claimType: '', marketCode: '' });
    this.navigate({ ...DEFAULT_QUERY, pageSize: this.query().pageSize });
  }

  sortBy(sort: ClaimSort): void {
    const current = this.query();
    const direction: SortDirection =
      current.sort === sort && current.direction === 'desc' ? 'asc' : 'desc';
    this.navigate({ ...current, sort, direction, page: 1 });
  }

  setPage(page: number): void {
    if (page >= 1 && page <= this.pageCount()) this.navigate({ ...this.query(), page });
  }

  retry(): void {
    this.requests.next(this.query());
  }

  sortLabel(sort: ClaimSort): string {
    if (this.query().sort !== sort) return 'Sort by ' + this.labelForSort(sort);
    return `Sorted ${this.query().direction === 'asc' ? 'ascending' : 'descending'} by ${this.labelForSort(sort)}`;
  }

  labelForSort(sort: ClaimSort): string {
    return sort === 'claimReference'
      ? 'claim reference'
      : sort === 'reportedAt'
        ? 'reported date'
        : 'last activity';
  }

  labelForStatus(status: string): string {
    return status.replace(/([a-z])([A-Z])/g, '$1 $2');
  }

  trackClaim(_index: number, claim: ClaimListItem): string {
    return claim.claimId;
  }

  private navigate(query: ClaimQuery): void {
    this.router.navigate([], { relativeTo: this.route, queryParams: this.toParams(query) });
  }

  private toParams(query: ClaimQuery): Record<string, string | number | null> {
    return {
      search: query.search || null,
      status: query.status || null,
      claimType: query.claimType || null,
      marketCode: query.marketCode || null,
      page: query.page === 1 ? null : query.page,
      pageSize: query.pageSize === DEFAULT_QUERY.pageSize ? null : query.pageSize,
      sort: query.sort === DEFAULT_QUERY.sort ? null : query.sort,
      direction: query.direction === DEFAULT_QUERY.direction ? null : query.direction,
    };
  }

  private queryFromParams(params: import('@angular/router').ParamMap): ClaimQuery {
    const page = Number(params.get('page'));
    const pageSize = Number(params.get('pageSize'));
    const sort = params.get('sort');
    const direction = params.get('direction');
    return {
      search: (params.get('search') ?? '').slice(0, 100),
      status: CLAIM_STATUSES.includes(params.get('status') as ClaimStatus)
        ? (params.get('status') as ClaimStatus)
        : '',
      claimType: (params.get('claimType') ?? '').slice(0, 100),
      marketCode: (params.get('marketCode') ?? '').slice(0, 10),
      page: Number.isInteger(page) && page > 0 ? page : 1,
      pageSize:
        Number.isInteger(pageSize) && pageSize >= 1 && pageSize <= 100
          ? pageSize
          : DEFAULT_QUERY.pageSize,
      sort: sort === 'reportedAt' || sort === 'claimReference' ? sort : DEFAULT_QUERY.sort,
      direction: direction === 'asc' ? 'asc' : 'desc',
    };
  }

  private asProblem(error: unknown): ApiProblemError {
    return error instanceof ApiProblemError
      ? error
      : new ApiProblemError(
          500,
          'Claims unavailable',
          'The claims list could not be loaded. Try again.',
        );
  }
}

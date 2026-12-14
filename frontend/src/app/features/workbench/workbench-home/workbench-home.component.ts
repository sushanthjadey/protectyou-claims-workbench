import { ChangeDetectionStrategy, Component, DestroyRef, inject, signal } from '@angular/core';
import { EMPTY, catchError, finalize, forkJoin, of, tap } from 'rxjs';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { environment } from '../../../../environments/environment';
import { ErrorStateComponent } from '../../../shared/ui/error-state/error-state.component';
import { LoadingIndicatorComponent } from '../../../shared/ui/loading-indicator/loading-indicator.component';
import { ApiProblemError } from '../../../core/http/problem-details.interceptor';
import {
  CLAIMS_DATA_PROVIDER,
  ClaimsDataProvider,
} from '../../claims/data-access/claims-data-provider';
import {
  ClaimQuery,
  ClaimListItem,
  WorkbenchSummary,
} from '../../claims/data-access/claims.models';
import {
  ClaimsDashboardComponent,
  MarketClaimCount,
} from '../claims-dashboard/claims-dashboard.component';

const RECENT_CLAIMS_QUERY: ClaimQuery = {
  search: '',
  status: '',
  claimType: '',
  marketCode: '',
  page: 1,
  pageSize: 5,
  sort: 'lastActivityAt',
  direction: 'desc',
};

const COMPLETE_DEMO_MARKETS_QUERY: ClaimQuery = {
  ...RECENT_CLAIMS_QUERY,
  pageSize: 100,
};

@Component({
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [ClaimsDashboardComponent, ErrorStateComponent, LoadingIndicatorComponent],
  selector: 'py-workbench-home',
  styleUrl: './workbench-home.component.scss',
  templateUrl: './workbench-home.component.html',
})
export class WorkbenchHomeComponent {
  private readonly data = inject<ClaimsDataProvider>(CLAIMS_DATA_PROVIDER);
  private readonly destroyRef = inject(DestroyRef);

  protected readonly summary = signal<WorkbenchSummary | null>(null);
  protected readonly recentClaims = signal<readonly ClaimListItem[]>([]);
  protected readonly marketCounts = signal<readonly MarketClaimCount[]>([]);
  protected readonly summaryLoading = signal(true);
  protected readonly summaryError = signal<ApiProblemError | null>(null);

  constructor() {
    this.loadDashboard();
  }

  protected retryDashboard(): void {
    this.loadDashboard();
  }

  private loadDashboard(): void {
    this.summaryLoading.set(true);
    this.summaryError.set(null);
    this.marketCounts.set([]);
    forkJoin({
      summary: this.data.getSummary(),
      recentClaims: this.data.searchClaims(RECENT_CLAIMS_QUERY),
      marketClaims: environment.useMockData
        ? this.data.searchClaims(COMPLETE_DEMO_MARKETS_QUERY)
        : of(null),
    })
      .pipe(
        tap(({ summary, recentClaims, marketClaims }) => {
          this.summary.set(summary);
          this.recentClaims.set(recentClaims.items);
          this.marketCounts.set(
            marketClaims && marketClaims.items.length === marketClaims.totalCount
              ? this.summarizeMarkets(marketClaims.items, marketClaims.totalCount)
              : [],
          );
        }),
        catchError((error: unknown) => {
          this.summaryError.set(this.asProblem(error));
          return EMPTY;
        }),
        finalize(() => this.summaryLoading.set(false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe();
  }

  private summarizeMarkets(
    claims: readonly ClaimListItem[],
    totalCount: number,
  ): readonly MarketClaimCount[] {
    if (totalCount === 0 || claims.length !== totalCount) return [];

    const counts = new Map<string, number>();
    for (const claim of claims) {
      counts.set(claim.marketCode, (counts.get(claim.marketCode) ?? 0) + 1);
    }

    return [...counts.entries()]
      .sort(([left], [right]) => left.localeCompare(right))
      .map(([marketCode, count]) => ({
        marketCode,
        count,
        percentage: (count / totalCount) * 100,
      }));
  }

  private asProblem(error: unknown): ApiProblemError {
    return error instanceof ApiProblemError
      ? error
      : new ApiProblemError(
          500,
          'Dashboard unavailable',
          'Claims dashboard data could not be loaded. Try again.',
        );
  }
}

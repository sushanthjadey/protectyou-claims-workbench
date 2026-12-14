import { ChangeDetectionStrategy, Component, DestroyRef, inject, signal } from '@angular/core';
import { EMPTY, catchError, finalize, forkJoin, tap } from 'rxjs';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { ErrorStateComponent } from '../../../shared/ui/error-state/error-state.component';
import { LoadingIndicatorComponent } from '../../../shared/ui/loading-indicator/loading-indicator.component';
import { ApiProblemError } from '../../../core/http/problem-details.interceptor';
import {
  CLAIMS_DATA_PROVIDER,
  ClaimsDataProvider,
} from '../../claims/data-access/claims-data-provider';
import { ClaimListItem, ClaimQuery, WorkbenchSummary } from '../../claims/data-access/claims.models';
import { ClaimsDashboardComponent } from '../claims-dashboard/claims-dashboard.component';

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
    forkJoin({
      summary: this.data.getSummary(),
      recentClaims: this.data.searchClaims(RECENT_CLAIMS_QUERY),
    })
      .pipe(
        tap(({ summary, recentClaims }) => {
          this.summary.set(summary);
          this.recentClaims.set(recentClaims.items);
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

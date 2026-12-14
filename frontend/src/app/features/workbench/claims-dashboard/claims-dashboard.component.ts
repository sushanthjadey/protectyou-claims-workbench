import { DecimalPipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';
import { claimTypeIcon } from '../../../shared/ui/icon/claim-type-icon';
import { RouterLink } from '@angular/router';
import { IconComponent } from '../../../shared/ui/icon/icon.component';
import { StatusBadgeComponent } from '../../../shared/ui/status-badge/status-badge.component';
import {
  ClaimListItem,
  ClaimStatus,
  WorkbenchSummary,
} from '../../claims/data-access/claims.models';

export interface MarketClaimCount {
  readonly marketCode: string;
  readonly count: number;
  readonly percentage: number;
}

const STATUS_COLORS: Readonly<Record<ClaimStatus, string>> = {
  Reported: 'var(--color-primary)',
  UnderReview: 'var(--color-warning)',
  AwaitingInformation: 'var(--color-warning)',
  Approved: 'var(--color-success)',
  Declined: 'var(--color-danger)',
  Settled: 'var(--color-success)',
  Closed: 'var(--color-text-muted)',
};

@Component({
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [DecimalPipe, IconComponent, RouterLink, StatusBadgeComponent],
  selector: 'py-claims-dashboard',
  styleUrl: './claims-dashboard.component.scss',
  templateUrl: './claims-dashboard.component.html',
})
export class ClaimsDashboardComponent {
  readonly summary = input.required<WorkbenchSummary>();
  readonly recentClaims = input<readonly ClaimListItem[]>([]);
  readonly marketCounts = input<readonly MarketClaimCount[]>([]);
  protected readonly claimIcon = claimTypeIcon;

  protected readonly headlineStatuses: readonly ClaimStatus[] = [
    'Reported',
    'UnderReview',
    'AwaitingInformation',
  ];

  protected readonly statusCounts = computed(() => {
    const counts = this.summary().countsByStatus ?? {};
    return (Object.keys(counts) as ClaimStatus[]).map((status) => ({
      status,
      count: counts[status] ?? 0,
    }));
  });
  protected readonly statusChartTotal = computed(() =>
    this.statusCounts().reduce((total, entry) => total + entry.count, 0),
  );
  protected readonly statusChartLabel = computed(() => {
    const total = this.statusChartTotal();
    return `${total} ${total === 1 ? 'claim' : 'claims'} by status`;
  });
  protected readonly statusChartGradient = computed(() => {
    const total = this.statusChartTotal();
    if (!total) return 'conic-gradient(var(--color-border-strong) 0% 100%)';

    let start = 0;
    const segments = this.statusCounts()
      .filter((entry) => entry.count > 0)
      .map((entry) => {
        const end = start + (entry.count / total) * 100;
        const segment = `${STATUS_COLORS[entry.status] ?? 'var(--color-text-muted)'} ${start}% ${end}%`;
        start = end;
        return segment;
      });

    return `conic-gradient(${segments.join(', ')})`;
  });

  protected countFor(status: ClaimStatus): number {
    return this.summary().countsByStatus?.[status] ?? 0;
  }

  protected labelFor(status: string): string {
    return status.replace(/([a-z])([A-Z])/g, '$1 $2');
  }
}

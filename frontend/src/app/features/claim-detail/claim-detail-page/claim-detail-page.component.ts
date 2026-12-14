import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  computed,
  inject,
  signal,
} from '@angular/core';
import { DatePipe } from '@angular/common';
import {
  ActivatedRoute,
  NavigationEnd,
  ParamMap,
  Router,
  RouterLink,
  RouterLinkActive,
  RouterOutlet,
} from '@angular/router';
import { distinctUntilChanged, filter, map } from 'rxjs';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { AlertComponent } from '../../../shared/ui/alert/alert.component';
import { BreadcrumbsComponent } from '../../../shared/ui/breadcrumbs/breadcrumbs.component';
import { ErrorStateComponent } from '../../../shared/ui/error-state/error-state.component';
import { IconComponent } from '../../../shared/ui/icon/icon.component';
import { claimTypeIcon } from '../../../shared/ui/icon/claim-type-icon';
import { LoadingIndicatorComponent } from '../../../shared/ui/loading-indicator/loading-indicator.component';
import { StatusBadgeComponent } from '../../../shared/ui/status-badge/status-badge.component';
import { StatusChangeDialogComponent } from '../../status-change/status-change-dialog/status-change-dialog.component';
import { ClaimDetailStore } from '../claim-detail.store';
import { ClaimDetailResponse } from '../../claims/data-access/claims.models';

type ClaimSection = 'overview' | 'activity' | 'documents' | 'communications';

@Component({
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [
    AlertComponent,
    BreadcrumbsComponent,
    DatePipe,
    ErrorStateComponent,
    IconComponent,
    LoadingIndicatorComponent,
    RouterLink,
    RouterLinkActive,
    RouterOutlet,
    StatusChangeDialogComponent,
    StatusBadgeComponent,
  ],
  providers: [ClaimDetailStore],
  selector: 'py-claim-detail-page',
  styleUrl: './claim-detail-page.component.scss',
  templateUrl: './claim-detail-page.component.html',
})
export class ClaimDetailPageComponent {
  private readonly route = inject(ActivatedRoute);
  private readonly destroyRef = inject(DestroyRef);
  private readonly router = inject(Router);
  readonly store = inject(ClaimDetailStore);
  readonly queueParams = signal<Record<string, string>>({});
  readonly statusSaved = signal(false);
  readonly activeSection = signal<ClaimSection>(this.sectionFromUrl(this.router.url));
  protected readonly claimIcon = claimTypeIcon;
  readonly breadcrumbs = computed(() => {
    const claim = this.store.response()?.claim;
    const section = this.activeSection();
    return [
      { label: 'Claims', route: '/claims' },
      {
        label: claim?.claimReference ?? 'Claim details',
        ...(claim ? { route: `/claims/${encodeURIComponent(claim.claimId)}/overview` } : {}),
      },
      ...(section === 'overview' ? [] : [{ label: this.sectionLabel(section) }]),
    ];
  });

  constructor() {
    this.router.events
      .pipe(
        filter((event): event is NavigationEnd => event instanceof NavigationEnd),
        map((event) => this.sectionFromUrl(event.urlAfterRedirects)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((section) => this.activeSection.set(section));

    this.route.paramMap
      .pipe(
        map((params) => params.get('claimId') ?? ''),
        distinctUntilChanged(),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((claimId) => {
        this.statusSaved.set(false);
        this.store.load(claimId);
      });
    this.route.queryParamMap.pipe(takeUntilDestroyed(this.destroyRef)).subscribe((params) => {
      this.queueParams.set(this.safeQueueParams(params));
    });
  }

  retry(): void {
    this.store.retry();
  }

  onStatusSaved(_response: ClaimDetailResponse): void {
    this.store.response.set(_response);
    this.statusSaved.set(true);
  }

  private safeQueueParams(params: ParamMap): Record<string, string> {
    const allowed = [
      'search',
      'status',
      'claimType',
      'marketCode',
      'page',
      'pageSize',
      'sort',
      'direction',
    ];
    return Object.fromEntries(
      allowed.flatMap((key) => {
        const value = params.get(key);
        return value ? [[key, value]] : [];
      }),
    );
  }

  private sectionFromUrl(url: string): ClaimSection {
    const segments = this.router.parseUrl(url).root.children['primary']?.segments ?? [];
    switch (segments[2]?.path) {
      case 'activity':
        return 'activity';
      case 'documents':
        return 'documents';
      case 'communications':
        return 'communications';
      default:
        return 'overview';
    }
  }

  private sectionLabel(section: ClaimSection): string {
    switch (section) {
      case 'activity':
        return 'Activity';
      case 'documents':
        return 'Documents';
      case 'communications':
        return 'Communications';
      default:
        return 'Overview';
    }
  }
}

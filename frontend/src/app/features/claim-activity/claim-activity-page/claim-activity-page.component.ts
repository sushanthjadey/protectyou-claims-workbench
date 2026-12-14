import { DatePipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, DestroyRef, inject, signal } from '@angular/core';
import { ActivatedRoute } from '@angular/router';
import { catchError, forkJoin, map, of, switchMap, tap } from 'rxjs';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { ApiProblemError } from '../../../core/http/problem-details.interceptor';
import { ErrorStateComponent } from '../../../shared/ui/error-state/error-state.component';
import { EmptyStateComponent } from '../../../shared/ui/empty-state/empty-state.component';
import { IconComponent } from '../../../shared/ui/icon/icon.component';
import { LoadingIndicatorComponent } from '../../../shared/ui/loading-indicator/loading-indicator.component';
import {
  CLAIMS_DATA_PROVIDER,
  ClaimsDataProvider,
} from '../../claims/data-access/claims-data-provider';
import { ClaimCommunication, ClaimEvent } from '../../claims/data-access/claims.models';

export interface TimelineEntry {
  readonly id: string;
  readonly title: string;
  readonly summary: string;
  readonly occurredAt: string;
  readonly actor: string;
  readonly kind: 'event' | 'document' | 'communication';
}

@Component({
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [
    DatePipe,
    EmptyStateComponent,
    ErrorStateComponent,
    IconComponent,
    LoadingIndicatorComponent,
  ],
  selector: 'py-claim-activity-page',
  styleUrl: './claim-activity-page.component.scss',
  templateUrl: './claim-activity-page.component.html',
})
export class ClaimActivityPageComponent {
  private readonly route = inject(ActivatedRoute);
  private readonly destroyRef = inject(DestroyRef);
  private readonly data = inject<ClaimsDataProvider>(CLAIMS_DATA_PROVIDER);

  protected readonly entries = signal<readonly TimelineEntry[]>([]);
  protected readonly loading = signal(true);
  protected readonly error = signal<ApiProblemError | null>(null);
  private claimId = '';

  constructor() {
    this.route.parent?.paramMap
      .pipe(
        map((params) => params.get('claimId') ?? ''),
        tap((claimId) => {
          this.claimId = claimId;
        }),
        switchMap((claimId) => this.loadEntries(claimId)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe();
  }

  retry(): void {
    if (this.claimId)
      this.loadEntries(this.claimId).pipe(takeUntilDestroyed(this.destroyRef)).subscribe();
  }

  private loadEntries(claimId: string) {
    this.loading.set(true);
    this.error.set(null);
    return forkJoin({
      events: this.data.getEvents(claimId),
      communications: this.data.getCommunications(claimId),
    }).pipe(
      map(({ events, communications }) => ({
        entries: this.mergeTimeline(events, communications),
        error: null as ApiProblemError | null,
      })),
      catchError((error: unknown) =>
        of({ entries: [] as readonly TimelineEntry[], error: this.asProblem(error) }),
      ),
      tap(({ entries, error }) => {
        this.entries.set(entries);
        this.error.set(error);
        this.loading.set(false);
      }),
    );
  }

  private mergeTimeline(
    events: readonly ClaimEvent[],
    communications: readonly ClaimCommunication[],
  ): readonly TimelineEntry[] {
    const eventEntries: TimelineEntry[] = events.map((event) => ({
      id: `event-${event.eventId}`,
      title: this.titleForEvent(event.eventType),
      summary: event.summary || 'No additional details supplied.',
      occurredAt: event.occurredAt,
      actor: event.actorDisplay || 'Actor not supplied',
      kind: event.eventType.toLowerCase().includes('document') ? 'document' : 'event',
    }));
    const communicationEntries: TimelineEntry[] = communications.map((communication) => ({
      id: `communication-${communication.communicationId}`,
      title: 'Repairer communication recorded',
      summary: [communication.repairerReference, communication.channel, communication.summary]
        .filter(Boolean)
        .join(' · '),
      occurredAt: communication.occurredAt || communication.recordedAt,
      actor: communication.recordedBy || 'Actor not supplied',
      kind: 'communication',
    }));

    return [...eventEntries, ...communicationEntries].sort((left, right) => {
      const timeOrder = Date.parse(right.occurredAt) - Date.parse(left.occurredAt);
      return timeOrder || left.id.localeCompare(right.id);
    });
  }

  private titleForEvent(eventType: string): string {
    return eventType.replace(/([a-z])([A-Z])/g, '$1 $2').replace(/([A-Z])([A-Z][a-z])/g, '$1 $2');
  }

  private asProblem(error: unknown): ApiProblemError {
    return error instanceof ApiProblemError
      ? error
      : new ApiProblemError(
          500,
          'Activity unavailable',
          'Claim activity could not be loaded. Try again.',
        );
  }
}

import { DatePipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, DestroyRef, inject, signal } from '@angular/core';
import { FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { ActivatedRoute } from '@angular/router';
import { catchError, EMPTY, finalize, map, of, switchMap, take, tap } from 'rxjs';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { ApiProblemError } from '../../../core/http/problem-details.interceptor';
import { AlertComponent } from '../../../shared/ui/alert/alert.component';
import { EmptyStateComponent } from '../../../shared/ui/empty-state/empty-state.component';
import { ErrorStateComponent } from '../../../shared/ui/error-state/error-state.component';
import { IconComponent } from '../../../shared/ui/icon/icon.component';
import { LoadingIndicatorComponent } from '../../../shared/ui/loading-indicator/loading-indicator.component';
import {
  CLAIMS_DATA_PROVIDER,
  ClaimsDataProvider,
} from '../../claims/data-access/claims-data-provider';
import {
  ClaimCommunication,
  CreateCommunicationRequest,
} from '../../claims/data-access/claims.models';

@Component({
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [
    AlertComponent,
    DatePipe,
    EmptyStateComponent,
    ErrorStateComponent,
    IconComponent,
    LoadingIndicatorComponent,
    ReactiveFormsModule,
  ],
  selector: 'py-claim-communications-page',
  styleUrl: './claim-communications-page.component.scss',
  templateUrl: './claim-communications-page.component.html',
})
export class ClaimCommunicationsPage {
  private readonly route = inject(ActivatedRoute);
  private readonly destroyRef = inject(DestroyRef);
  private readonly data = inject<ClaimsDataProvider>(CLAIMS_DATA_PROVIDER);
  private claimId = '';

  protected readonly communications = signal<readonly ClaimCommunication[]>([]);
  protected readonly loading = signal(true);
  protected readonly error = signal<ApiProblemError | null>(null);
  protected readonly formOpen = signal(false);
  protected readonly saving = signal(false);
  protected readonly saveError = signal<ApiProblemError | null>(null);
  protected readonly saveNotice = signal<string | null>(null);
  protected readonly form = new FormGroup({
    repairerReference: new FormControl('', { nonNullable: true }),
    channel: new FormControl('', {
      nonNullable: true,
      validators: [Validators.required, Validators.pattern(/\S/)],
    }),
    direction: new FormControl<'inbound' | 'outbound'>('outbound', { nonNullable: true }),
    occurredAt: new FormControl('', { nonNullable: true }),
    subject: new FormControl('', { nonNullable: true, validators: [Validators.maxLength(200)] }),
    summary: new FormControl('', {
      nonNullable: true,
      validators: [Validators.required, Validators.pattern(/\S/), Validators.maxLength(5000)],
    }),
  });

  constructor() {
    this.route.parent?.paramMap
      .pipe(
        map((params) => params.get('claimId') ?? ''),
        tap((claimId) => {
          this.claimId = claimId;
          this.saveError.set(null);
          this.saveNotice.set(null);
          this.form.reset({
            repairerReference: '',
            channel: '',
            direction: 'outbound',
            occurredAt: '',
            subject: '',
            summary: '',
          });
        }),
        switchMap((claimId) => this.loadCommunications(claimId)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe();
  }

  toggleForm(): void {
    this.formOpen.update((open) => !open);
    this.saveError.set(null);
    this.saveNotice.set(null);
  }

  retry(): void {
    this.loadCommunications(this.claimId).pipe(takeUntilDestroyed(this.destroyRef)).subscribe();
  }

  recordCommunication(): void {
    if (this.saving()) return;

    this.form.controls.channel.setValue(this.form.controls.channel.value.trim());
    this.form.controls.repairerReference.setValue(
      this.form.controls.repairerReference.value.trim(),
    );
    this.form.controls.subject.setValue(this.form.controls.subject.value.trim());
    this.form.controls.summary.setValue(this.form.controls.summary.value.trim());
    const localOccurredAt = this.form.controls.occurredAt.value;
    if (localOccurredAt && Number.isNaN(new Date(localOccurredAt).getTime())) {
      this.form.controls.occurredAt.setErrors({ invalidDateTime: true });
    }
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    const request: CreateCommunicationRequest = {
      channel: this.form.controls.channel.value,
      direction: this.form.controls.direction.value,
      summary: this.form.controls.summary.value,
      ...(this.form.controls.occurredAt.value
        ? { occurredAt: this.toUtcIso(this.form.controls.occurredAt.value) }
        : {}),
      ...(this.form.controls.repairerReference.value
        ? { repairerReference: this.form.controls.repairerReference.value }
        : {}),
      ...(this.form.controls.subject.value ? { subject: this.form.controls.subject.value } : {}),
    };

    this.saving.set(true);
    this.saveError.set(null);
    this.saveNotice.set(null);
    this.data
      .createCommunication(this.claimId, request)
      .pipe(
        take(1),
        tap((communication) => {
          this.communications.update((items) => this.sortCommunications([...items, communication]));
          this.form.reset({
            repairerReference: '',
            channel: '',
            direction: 'outbound',
            occurredAt: '',
            subject: '',
            summary: '',
          });
          this.formOpen.set(false);
          this.saveNotice.set('Communication record created. This does not confirm delivery.');
        }),
        catchError((error: unknown) => {
          this.saveError.set(
            this.asProblem(
              error,
              'Communication unavailable',
              'The communication record could not be created.',
            ),
          );
          return EMPTY;
        }),
        finalize(() => this.saving.set(false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe();
  }

  private toUtcIso(localDateTime: string): string {
    const parsed = new Date(localDateTime);
    if (Number.isNaN(parsed.getTime())) {
      throw new RangeError('The communication date is invalid.');
    }
    return parsed.toISOString();
  }

  occurredAt(communication: ClaimCommunication): string {
    return communication.occurredAt || communication.recordedAt;
  }

  private loadCommunications(claimId: string) {
    this.loading.set(true);
    this.error.set(null);
    if (!claimId) {
      this.communications.set([]);
      this.error.set(
        new ApiProblemError(
          404,
          'Claim not found',
          'A claim identifier is required to list communications.',
        ),
      );
      this.loading.set(false);
      return of([]);
    }

    return this.data.getCommunications(claimId).pipe(
      take(1),
      tap((items) => {
        this.communications.set(this.sortCommunications(items));
        this.loading.set(false);
      }),
      catchError((error: unknown) => {
        this.communications.set([]);
        this.error.set(
          this.asProblem(
            error,
            'Communications unavailable',
            'Claim communication records could not be loaded.',
          ),
        );
        this.loading.set(false);
        return of([]);
      }),
    );
  }

  private sortCommunications(items: readonly ClaimCommunication[]): readonly ClaimCommunication[] {
    return [...items].sort((left, right) => {
      const timeOrder = Date.parse(this.occurredAt(left)) - Date.parse(this.occurredAt(right));
      return timeOrder || left.communicationId.localeCompare(right.communicationId);
    });
  }

  private asProblem(error: unknown, title: string, detail: string): ApiProblemError {
    return error instanceof ApiProblemError ? error : new ApiProblemError(500, title, detail);
  }
}

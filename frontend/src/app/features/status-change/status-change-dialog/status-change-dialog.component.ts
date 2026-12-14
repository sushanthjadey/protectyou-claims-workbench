import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  ElementRef,
  inject,
  input,
  output,
  signal,
  ViewChild,
} from '@angular/core';
import { FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { catchError, EMPTY, take, tap } from 'rxjs';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { AlertComponent } from '../../../shared/ui/alert/alert.component';
import { IconComponent } from '../../../shared/ui/icon/icon.component';
import { ApiProblemError } from '../../../core/http/problem-details.interceptor';
import { ClaimDetailResponse, ClaimStatus } from '../../claims/data-access/claims.models';
import { ClaimDetailStore } from '../../claim-detail/claim-detail.store';

@Component({
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [AlertComponent, IconComponent, ReactiveFormsModule],
  selector: 'py-status-change-dialog',
  styleUrl: './status-change-dialog.component.scss',
  templateUrl: './status-change-dialog.component.html',
})
export class StatusChangeDialogComponent {
  private readonly store = inject(ClaimDetailStore);
  private readonly destroyRef = inject(DestroyRef);
  private readonly host = inject(ElementRef<HTMLElement>);

  @ViewChild('dialog') private dialog?: ElementRef<HTMLDialogElement>;
  @ViewChild('trigger') private trigger?: ElementRef<HTMLButtonElement>;

  readonly claim = input.required<ClaimDetailResponse>();
  readonly saved = output<ClaimDetailResponse>();
  readonly isOpen = signal(false);
  readonly saving = signal(false);
  readonly error = signal<ApiProblemError | null>(null);
  readonly refreshRequired = signal(false);
  readonly form = new FormGroup({
    targetStatus: new FormControl<ClaimStatus | ''>('', {
      nonNullable: true,
      validators: [Validators.required],
    }),
    reason: new FormControl('', { nonNullable: true, validators: [Validators.maxLength(1000)] }),
  });

  openDialog(): void {
    this.error.set(null);
    this.refreshRequired.set(false);
    this.form.reset({ targetStatus: '', reason: '' });
    this.isOpen.set(true);
    const dialog = this.dialog?.nativeElement;
    if (dialog && !dialog.open) {
      if (typeof dialog.showModal === 'function') dialog.showModal();
      else dialog.setAttribute('open', '');
    }
    queueMicrotask(() => {
      const select = this.host.nativeElement.querySelector('#target-status');
      if (select instanceof HTMLSelectElement) select.focus();
    });
  }

  closeDialog(): void {
    this.dialog?.nativeElement.close();
    this.isOpen.set(false);
    this.trigger?.nativeElement.focus();
  }

  onClose(): void {
    this.isOpen.set(false);
    this.trigger?.nativeElement.focus();
  }

  refreshClaim(): void {
    this.store.retry();
    this.closeDialog();
  }

  labelForStatus(status: string): string {
    return status.replace(/([a-z])([A-Z])/g, '$1 $2');
  }

  submit(): void {
    if (this.form.invalid || this.saving()) {
      this.form.markAllAsTouched();
      return;
    }
    const targetStatus = this.form.controls.targetStatus.value;
    const allowed = this.claim().claim.allowedTransitions ?? [];
    if (!targetStatus || !allowed.includes(targetStatus)) {
      this.error.set(
        new ApiProblemError(
          409,
          'Transition unavailable',
          'Refresh the claim to see the latest permitted status changes.',
        ),
      );
      return;
    }

    this.saving.set(true);
    this.error.set(null);
    this.store
      .updateStatus({ targetStatus, reason: this.form.controls.reason.value || undefined })
      .pipe(
        take(1),
        tap((response) => {
          this.saved.emit(response);
          this.closeDialog();
        }),
        catchError((error: unknown) => {
          const problem =
            error instanceof ApiProblemError
              ? error
              : new ApiProblemError(
                  500,
                  'Status not updated',
                  'The status could not be updated. Try again.',
                );
          this.error.set(problem);
          this.refreshRequired.set(problem.status === 412);
          return EMPTY;
        }),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe({ complete: () => this.saving.set(false) });
  }
}

import { ComponentFixture, TestBed } from '@angular/core/testing';
import { throwError } from 'rxjs';
import { ApiProblemError } from '../../../core/http/problem-details.interceptor';
import { ClaimDetailResponse } from '../../claims/data-access/claims.models';
import { ClaimDetailStore } from '../../claim-detail/claim-detail.store';
import { StatusChangeDialogComponent } from './status-change-dialog.component';

const claim: ClaimDetailResponse = {
  claim: {
    claimId: 'sample-claim',
    claimReference: 'DEMO-1004588',
    claimType: 'Property',
    status: 'UnderReview',
    marketCode: 'SAMPLE-B',
    allowedTransitions: ['Approved'],
  },
  etag: 'W/"sample-3"',
};

describe('StatusChangeDialogComponent', () => {
  let fixture: ComponentFixture<StatusChangeDialogComponent>;
  let updateCalls: number;
  let refreshCalls: number;
  let updateError: ApiProblemError;

  beforeEach(async () => {
    updateCalls = 0;
    refreshCalls = 0;
    updateError = new ApiProblemError(503, 'Backend unavailable', 'Sample data is read-only.');

    await TestBed.configureTestingModule({
      imports: [StatusChangeDialogComponent],
      providers: [
        {
          provide: ClaimDetailStore,
          useValue: {
            updateStatus: () => {
              updateCalls += 1;
              return throwError(() => updateError);
            },
            retry: () => {
              refreshCalls += 1;
            },
          },
        },
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(StatusChangeDialogComponent);
    fixture.componentRef.setInput('claim', claim);
    fixture.detectChanges();
    await fixture.whenStable();
  });

  it('offers only transitions allowed by the claim', () => {
    openDialog();
    const select = fixture.nativeElement.querySelector('#target-status') as HTMLSelectElement;
    const options = Array.from(select.options).map((option) => option.textContent?.trim());

    expect(options).toEqual(['Choose a status', 'Approved']);
  });

  it('requires a target status before making a status update request', () => {
    openDialog();
    (fixture.nativeElement.querySelector('form') as HTMLFormElement).dispatchEvent(
      new Event('submit', { bubbles: true, cancelable: true }),
    );
    fixture.detectChanges();

    expect(fixture.nativeElement.textContent).toContain('Choose a new status.');
    expect(updateCalls).toBe(0);
  });

  it('surfaces sample-mode update errors without announcing a successful change', async () => {
    openDialog();
    selectApprovedStatus();
    submitForm();
    await fixture.whenStable();
    fixture.detectChanges();

    expect(fixture.nativeElement.textContent).toContain('Sample data is read-only.');
    expect(fixture.nativeElement.textContent).not.toContain('Status updated');
    expect(updateCalls).toBe(1);
  });

  it('requires a claim refresh after an optimistic concurrency conflict', async () => {
    updateError = new ApiProblemError(
      412,
      'Precondition failed',
      'The claim has changed since it was loaded.',
    );
    openDialog();
    selectApprovedStatus();
    submitForm();
    await fixture.whenStable();
    fixture.detectChanges();

    expect(fixture.nativeElement.textContent).toContain('Refresh claim');
    expect(fixture.nativeElement.textContent).toContain('The claim has changed since it was loaded.');
    (fixture.nativeElement.querySelector('.conflict-refresh button') as HTMLButtonElement).click();

    expect(refreshCalls).toBe(1);
    expect(fixture.componentInstance.isOpen()).toBe(false);
  });

  function openDialog(): void {
    (fixture.nativeElement.querySelector('button') as HTMLButtonElement).click();
    fixture.detectChanges();
  }

  function selectApprovedStatus(): void {
    const select = fixture.nativeElement.querySelector('#target-status') as HTMLSelectElement;
    select.value = 'Approved';
    select.dispatchEvent(new Event('change'));
    fixture.detectChanges();
  }

  function submitForm(): void {
    (fixture.nativeElement.querySelector('form') as HTMLFormElement).dispatchEvent(
      new Event('submit', { bubbles: true, cancelable: true }),
    );
    fixture.detectChanges();
  }
});

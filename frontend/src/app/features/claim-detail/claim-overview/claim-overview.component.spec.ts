import { signal } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { ClaimDetailResponse } from '../../claims/data-access/claims.models';
import { ClaimDetailStore } from '../claim-detail.store';
import { ClaimOverviewComponent } from './claim-overview.component';

describe('ClaimOverviewComponent', () => {
  let fixture: ComponentFixture<ClaimOverviewComponent>;
  const sampleResponse: ClaimDetailResponse = {
    claim: {
      claimId: 'sample-claim',
      claimReference: 'DEMO-1004588',
      claimType: 'Property',
      status: 'UnderReview',
      marketCode: 'SAMPLE-B',
      reportedAt: '2026-11-20T10:10:00Z',
      lossDate: '2026-11-19T08:00:00Z',
      policyReference: 'SAMPLE-POLICY-02',
      claimant: { displayName: 'Sample property claimant' },
      description: 'Synthetic property claim record for interface review.',
      exposure: {
        currencyCode: 'USD',
        reserveAmount: 125000.12345678,
        paidAmount: 0,
        recoveryAmount: 0,
        asOf: '2026-11-25T14:10:00Z',
      },
    },
    etag: 'W/"sample-3"',
  };
  const response = signal<ClaimDetailResponse | null>(sampleResponse);

  beforeEach(async () => {
    response.set(sampleResponse);
    await TestBed.configureTestingModule({
      imports: [ClaimOverviewComponent],
      providers: [{ provide: ClaimDetailStore, useValue: { response } }],
    }).compileComponents();

    fixture = TestBed.createComponent(ClaimOverviewComponent);
    await fixture.whenStable();
  });

  it('shows claim context and currency-aware exposure', () => {
    fixture.detectChanges();
    const text = fixture.nativeElement.textContent as string;

    expect(text).toContain('Claimant');
    expect(text).toContain('Sample property claimant');
    expect(text).toContain('SAMPLE-POLICY-02');
    expect(text).toContain('USD');
    expect(text).toContain('125,000');
    expect(text).toContain('125,000.12345678');
    expect(text).toContain('USD');
  });

  it('does not present missing values as zero', () => {
    response.set({
      claim: {
        claimId: 'sample-claim',
        claimReference: 'DEMO-UNKNOWN',
        claimType: 'Property',
        status: 'Reported',
        marketCode: 'SAMPLE-A',
      },
    });
    fixture.detectChanges();
    const text = fixture.nativeElement.textContent as string;

    expect(text).toContain('Not supplied');
    expect(text).not.toContain('USD 0');
  });
});

import { Component } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { ActivatedRoute, Router, convertToParamMap, provideRouter } from '@angular/router';
import { of } from 'rxjs';
import { CLAIMS_DATA_PROVIDER } from '../../claims/data-access/claims-data-provider';
import { MockClaimsDataProvider } from '../../claims/data-access/mock-claims-data-provider';
import { ClaimDetailPageComponent } from './claim-detail-page.component';

@Component({ template: '' })
class TestSectionRouteComponent {}

describe('ClaimDetailPageComponent', () => {
  let fixture: ComponentFixture<ClaimDetailPageComponent>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [ClaimDetailPageComponent],
      providers: [
        provideRouter([{ path: 'claims/:claimId/:section', component: TestSectionRouteComponent }]),
        {
          provide: ActivatedRoute,
          useValue: {
            paramMap: of(convertToParamMap({ claimId: 'DEMO-1004588' })),
            queryParamMap: of(
              convertToParamMap({
                search: 'DEMO-10045',
                status: 'UnderReview',
                page: '2',
                internalToken: 'do-not-copy',
              }),
            ),
          },
        },
        { provide: CLAIMS_DATA_PROVIDER, useClass: MockClaimsDataProvider },
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(ClaimDetailPageComponent);
    fixture.detectChanges();
    await fixture.whenStable();
    fixture.detectChanges();
  });

  it('renders the selected claim context and its supported sections', () => {
    const text = fixture.nativeElement.textContent as string;

    expect(text).toContain('DEMO-1004588');
    expect(text).toContain('Overview');
    expect(text).toContain('Activity');
    expect(text).toContain('Documents');
    expect(text).toContain('Communications');
    expect(
      fixture.nativeElement.querySelector('.claim-header py-status-change-dialog'),
    ).not.toBeNull();
  });

  it('returns to the standalone work queue and preserves only safe queue filters', () => {
    const queueLinks = Array.from(
      (fixture.nativeElement as HTMLElement).querySelectorAll('.claim-header a'),
    );

    expect(queueLinks).toHaveLength(1);
    expect(fixture.nativeElement.querySelector('.detail-back-row')).toBeNull();
    for (const link of queueLinks) {
      const url = new URL((link as HTMLAnchorElement).href, 'http://localhost');
      expect(url.pathname).toBe('/claims');
      expect(url.searchParams.get('search')).toBe('DEMO-10045');
      expect(url.searchParams.get('status')).toBe('UnderReview');
      expect(url.searchParams.get('page')).toBe('2');
      expect(url.searchParams.has('internalToken')).toBe(false);
      expect(url.hash).toBe('');
    }

    const breadcrumb = fixture.nativeElement.querySelector('py-breadcrumbs a') as HTMLAnchorElement;
    expect(new URL(breadcrumb.href, 'http://localhost').pathname).toBe('/claims');
  });

  it('adds the current section after the claim reference in breadcrumbs', async () => {
    await TestBed.inject(Router).navigateByUrl(
      '/claims/8ac37960-16a6-4b77-b1d7-01189c700001/documents',
    );
    await fixture.whenStable();
    fixture.detectChanges();

    expect(fixture.componentInstance.breadcrumbs().map((item) => item.label)).toEqual([
      'Claims',
      'DEMO-1004588',
      'Documents',
    ]);
  });

  it('shows only the section view and breadcrumb outside the claim overview', async () => {
    await TestBed.inject(Router).navigateByUrl(
      '/claims/8ac37960-16a6-4b77-b1d7-01189c700001/documents',
    );
    await fixture.whenStable();
    fixture.detectChanges();

    expect(fixture.nativeElement.querySelector('.claim-header')).toBeNull();
    expect(fixture.nativeElement.querySelector('.detail-tabs')).toBeNull();
    expect(fixture.nativeElement.querySelector('py-breadcrumbs')?.textContent).toContain(
      'Documents',
    );
  });
});

import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { ClaimsDashboardComponent } from './claims-dashboard.component';

describe('ClaimsDashboardComponent', () => {
  let component: ClaimsDashboardComponent;
  let fixture: ComponentFixture<ClaimsDashboardComponent>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [ClaimsDashboardComponent],
      providers: [provideRouter([])],
    }).compileComponents();

    fixture = TestBed.createComponent(ClaimsDashboardComponent);
    component = fixture.componentInstance;
    fixture.componentRef.setInput('summary', {
      totalClaims: 3,
      countsByStatus: { Reported: 1, UnderReview: 1, Closed: 1 },
    });
    await fixture.whenStable();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });

  it('uses the supplied status totals without implying unsupported aggregates', () => {
    fixture.detectChanges();
    const text = fixture.nativeElement.textContent as string;

    expect(text).toContain('3');
    expect(text).toContain('Reported');
    expect(text).toContain('Under Review');
    expect(text).toContain('Closed');
    expect(text).not.toContain('Outstanding Liability');
    expect(text).toContain('Claims by Market');
    expect(text).toContain('Market counts are not available for this data source.');
    expect(text).toContain('Recent Claims');
    expect(text).not.toContain('statuses');
  });

  it('shows a status distribution diagram using the supplied counts', () => {
    fixture.detectChanges();
    const chart = fixture.nativeElement.querySelector('.status-chart') as HTMLElement | null;

    expect(chart).not.toBeNull();
    expect(chart?.getAttribute('aria-label')).toBe('3 claims by status');
  });

  it('displays market percentages precisely enough to total 100 percent', () => {
    fixture.componentRef.setInput('marketCounts', [
      { marketCode: 'SAMPLE-A', count: 3, percentage: 37.5 },
      { marketCode: 'SAMPLE-B', count: 3, percentage: 37.5 },
      { marketCode: 'SAMPLE-C', count: 2, percentage: 25 },
    ]);
    fixture.detectChanges();
    const percentageElements = fixture.nativeElement.querySelectorAll(
      '.market-list__percentage',
    ) as NodeListOf<HTMLElement>;
    const percentages = Array.from(percentageElements, (element) => element.textContent?.trim());

    expect(percentages).toEqual(['37.5%', '37.5%', '25.0%']);
  });

  it('links to the standalone work queue', () => {
    fixture.detectChanges();

    expect(fixture.nativeElement.querySelector('.text-link')?.getAttribute('href')).toBe('/claims');
  });
});

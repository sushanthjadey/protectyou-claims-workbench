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

  it('uses only summary totals and status counts supplied by the API', () => {
    fixture.detectChanges();
    const text = fixture.nativeElement.textContent as string;

    expect(text).toContain('3');
    expect(text).toContain('Reported');
    expect(text).toContain('Under Review');
    expect(text).toContain('Closed');
    expect(text).not.toContain('Outstanding Liability');
    expect(text).not.toContain('Claims by Market');
    expect(text).toContain('Recent Claims');
  });

  it('does not present an omitted status count as zero', () => {
    fixture.componentRef.setInput('summary', { totalClaims: 8, countsByStatus: { Reported: 2 } });
    fixture.detectChanges();

    const metrics = Array.from(
      (fixture.nativeElement as HTMLElement).querySelectorAll('.metric'),
    );
    expect(metrics[1].textContent).toContain('2');
    expect(metrics[2].textContent).toContain('Not supplied');
  });

  it('shows a status distribution diagram using the supplied counts', () => {
    fixture.detectChanges();
    const chart = fixture.nativeElement.querySelector('.status-chart') as HTMLElement | null;

    expect(chart).not.toBeNull();
    expect(chart?.getAttribute('aria-label')).toBe('3 claims by status');
  });

  it('links to the standalone work queue', () => {
    fixture.detectChanges();

    expect(fixture.nativeElement.querySelector('.text-link')?.getAttribute('href')).toBe('/claims');
  });
});

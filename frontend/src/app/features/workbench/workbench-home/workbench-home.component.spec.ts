import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { WorkbenchHomeComponent } from './workbench-home.component';
import { CLAIMS_DATA_PROVIDER } from '../../claims/data-access/claims-data-provider';
import { MockClaimsDataProvider } from '../../claims/data-access/mock-claims-data-provider';

describe('WorkbenchHome', () => {
  let component: WorkbenchHomeComponent;
  let fixture: ComponentFixture<WorkbenchHomeComponent>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [WorkbenchHomeComponent],
      providers: [
        provideRouter([]),
        { provide: CLAIMS_DATA_PROVIDER, useClass: MockClaimsDataProvider },
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(WorkbenchHomeComponent);
    component = fixture.componentInstance;
    await fixture.whenStable();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });

  it('keeps the dashboard separate from the work queue', () => {
    fixture.detectChanges();

    expect(fixture.nativeElement.textContent).toContain('Claims Dashboard');
    expect(fixture.nativeElement.querySelector('py-claims-queue')).toBeNull();
  });

  it('uses a single page heading for the dashboard', () => {
    fixture.detectChanges();
    const titles = Array.from(
      (fixture.nativeElement as HTMLElement).querySelectorAll('h1, h2'),
    ).filter((heading) => heading.textContent?.trim() === 'Claims Dashboard');

    expect(titles).toHaveLength(1);
    expect(titles[0].tagName).toBe('H1');
  });

  it('does not repeat the dashboard title as a breadcrumb', () => {
    fixture.detectChanges();

    expect(fixture.nativeElement.querySelector('py-breadcrumbs')).toBeNull();
  });

  it('shows market counts for the complete synthetic sample dataset', () => {
    fixture.detectChanges();
    const marketPanel = fixture.nativeElement.querySelector('.market-panel') as HTMLElement;
    const marketRows = Array.from(marketPanel.querySelectorAll('.market-list li')).map((row) => ({
      market: row.querySelector('.market-list__name')?.textContent?.trim(),
      percentage: row.querySelector('.market-list__percentage')?.textContent?.trim(),
      count: row.querySelector('strong')?.textContent?.trim(),
    }));

    expect(marketRows).toEqual([
      { market: 'SAMPLE-A', percentage: '37.5%', count: '3' },
      { market: 'SAMPLE-B', percentage: '37.5%', count: '3' },
      { market: 'SAMPLE-C', percentage: '25.0%', count: '2' },
    ]);
  });
});

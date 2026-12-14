import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { Observable, of, throwError } from 'rxjs';
import { ApiProblemError } from '../../../core/http/problem-details.interceptor';
import { WorkbenchHomeComponent } from './workbench-home.component';
import {
  CLAIMS_DATA_PROVIDER,
  ClaimsDataProvider,
} from '../../claims/data-access/claims-data-provider';
import { MockClaimsDataProvider } from '../../claims/data-access/mock-claims-data-provider';
import { ClaimQuery, PagedClaims, WorkbenchSummary } from '../../claims/data-access/claims.models';

class RecordingClaimsDataProvider extends MockClaimsDataProvider {
  readonly queries: ClaimQuery[] = [];

  override searchClaims(query: ClaimQuery): Observable<PagedClaims> {
    this.queries.push(query);
    return super.searchClaims(query);
  }
}

class FailingClaimsDataProvider extends MockClaimsDataProvider {
  override getSummary(): Observable<WorkbenchSummary> {
    return throwError(
      () => new ApiProblemError(503, 'Claims service unavailable', 'Try again later.'),
    );
  }
}

class PendingClaimsDataProvider extends MockClaimsDataProvider {
  readonly cancelledSources: string[] = [];

  override getSummary(): Observable<WorkbenchSummary> {
    return new Observable(() => () => this.cancelledSources.push('summary'));
  }

  override searchClaims(query: ClaimQuery): Observable<PagedClaims> {
    return new Observable(() => () => this.cancelledSources.push(`claims-${query.pageSize}`));
  }
}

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
  });

  async function render(dataProvider?: ClaimsDataProvider): Promise<void> {
    if (dataProvider) TestBed.overrideProvider(CLAIMS_DATA_PROVIDER, { useValue: dataProvider });
    fixture = TestBed.createComponent(WorkbenchHomeComponent);
    component = fixture.componentInstance;
    await fixture.whenStable();
  }

  it('should create', async () => {
    await render();
    expect(component).toBeTruthy();
  });

  it('keeps the dashboard separate from the work queue', async () => {
    await render();
    fixture.detectChanges();

    expect(fixture.nativeElement.textContent).toContain('Claims Dashboard');
    expect(fixture.nativeElement.querySelector('py-claims-queue')).toBeNull();
  });

  it('uses a single page heading for the dashboard', async () => {
    await render();
    fixture.detectChanges();
    const titles = Array.from(
      (fixture.nativeElement as HTMLElement).querySelectorAll('h1, h2'),
    ).filter((heading) => heading.textContent?.trim() === 'Claims Dashboard');

    expect(titles).toHaveLength(1);
    expect(titles[0].tagName).toBe('H1');
  });

  it('does not repeat the dashboard title as a breadcrumb', async () => {
    await render();
    fixture.detectChanges();

    expect(fixture.nativeElement.querySelector('py-breadcrumbs')).toBeNull();
  });

  it('loads only the supported recent-claims page instead of deriving portfolio market totals', async () => {
    const provider = new RecordingClaimsDataProvider();
    await render(provider);
    fixture.detectChanges();

    expect(provider.queries).toHaveLength(1);
    expect(provider.queries[0]).toMatchObject({
      page: 1,
      pageSize: 5,
      sort: 'lastActivityAt',
      direction: 'desc',
    });
    expect(fixture.nativeElement.textContent).not.toContain('Claims by Market');
  });

  it('shows the API error state when dashboard data cannot be loaded', async () => {
    await render(new FailingClaimsDataProvider());
    fixture.detectChanges();

    expect(fixture.nativeElement.querySelector('py-error-state')?.textContent).toContain(
      'Claims service unavailable',
    );
  });

  it('cancels pending summary and recent-claims requests when destroyed', async () => {
    const provider = new PendingClaimsDataProvider();
    await render(provider);

    fixture.destroy();

    expect(provider.cancelledSources.sort()).toEqual(['claims-5', 'summary']);
  });
});

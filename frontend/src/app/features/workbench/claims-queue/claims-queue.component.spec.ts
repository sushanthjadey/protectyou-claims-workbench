import { ComponentFixture, TestBed } from '@angular/core/testing';
import { By } from '@angular/platform-browser';
import { provideRouter } from '@angular/router';
import { throwError } from 'rxjs';
import { CLAIMS_DATA_PROVIDER } from '../../claims/data-access/claims-data-provider';
import { MockClaimsDataProvider } from '../../claims/data-access/mock-claims-data-provider';
import { IconComponent } from '../../../shared/ui/icon/icon.component';
import { ClaimsQueueComponent } from './claims-queue.component';

describe('ClaimsQueueComponent', () => {
  let component: ClaimsQueueComponent;
  let fixture: ComponentFixture<ClaimsQueueComponent>;
  let provider: MockClaimsDataProvider;

  beforeEach(async () => {
    provider = new MockClaimsDataProvider();
    await TestBed.configureTestingModule({
      imports: [ClaimsQueueComponent],
      providers: [provideRouter([]), { provide: CLAIMS_DATA_PROVIDER, useValue: provider }],
    }).compileComponents();
  });

  async function mount(): Promise<void> {
    fixture = TestBed.createComponent(ClaimsQueueComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
    await fixture.whenStable();
    fixture.detectChanges();
  }

  it('renders the searchable claims table and assigned claim records', async () => {
    await mount();

    expect(fixture.nativeElement.querySelector('h1')?.textContent).toContain('Claims Work Queue');
    expect(fixture.nativeElement.querySelector('input[type="search"]')).not.toBeNull();
    expect(fixture.nativeElement.textContent).toContain('DEMO-1004589');
  });

  it('does not repeat the work queue title as a breadcrumb', async () => {
    await mount();

    expect(fixture.nativeElement.querySelector('py-breadcrumbs')).toBeNull();
  });

  it('uses the right icons for motor and property claim types', async () => {
    await mount();
    const rows = fixture.debugElement.queryAll(By.css('tbody tr'));
    const iconForType = (type: string) =>
      rows
        .find((row) => row.nativeElement.textContent.includes(type))
        ?.queryAll(By.css('td'))[1]
        .query(By.directive(IconComponent))
        ?.componentInstance.name();

    expect(iconForType('Motor')).toBe('car');
    expect(iconForType('Property')).toBe('home');
  });

  it('shows each reserve with its exact displayed decimal precision and currency code', async () => {
    await mount();
    const rowFor = (reference: string) =>
      Array.from((fixture.nativeElement as HTMLElement).querySelectorAll('tbody tr')).find((row) =>
        row.textContent?.includes(reference),
      );

    expect(rowFor('DEMO-1004589')?.querySelector('.currency-amount')?.textContent?.trim()).toBe(
      '18,500 USD',
    );
    expect(rowFor('DEMO-1004587')?.querySelector('.currency-amount')?.textContent?.trim()).toBe(
      '76,400 EUR',
    );
    expect(rowFor('DEMO-1004586')?.querySelector('.currency-amount')?.textContent?.trim()).toBe(
      '9,800 GBP',
    );
  });


  it('provides a keyboard-accessible named region for horizontally scrollable claim results', async () => {
    await mount();
    const scrollRegion = fixture.nativeElement.querySelector('.table-scroll') as HTMLElement;

    expect(scrollRegion.getAttribute('role')).toBe('region');
    expect(scrollRegion.getAttribute('aria-label')).toBe('Claims results');
    expect(scrollRegion.getAttribute('tabindex')).toBe('0');
  });

  it('applies search and structured filters to the claims list', async () => {
    await mount();
    setFieldValue('input[type="search"]', 'DEMO-1004588');
    setFieldValue('input[formControlName="claimType"]', 'Property');
    setFieldValue('select[formControlName="marketCode"]', 'SAMPLE-B');
    setFieldValue('select[formControlName="status"]', 'UnderReview');
    submitFilters();
    await fixture.whenStable();
    fixture.detectChanges();

    expect(component.query()).toMatchObject({
      search: 'DEMO-1004588',
      claimType: 'Property',
      marketCode: 'SAMPLE-B',
      status: 'UnderReview',
      page: 1,
    });
    expect(fixture.nativeElement.querySelectorAll('tbody tr')).toHaveLength(1);
    expect(fixture.nativeElement.textContent).toContain('DEMO-1004588');
    const claimLink = fixture.nativeElement.querySelector('.claim-link') as HTMLAnchorElement;
    const url = new URL(claimLink.href, 'http://localhost');
    expect(url.searchParams.get('search')).toBe('DEMO-1004588');
    expect(url.searchParams.get('status')).toBe('UnderReview');
    expect(url.searchParams.get('claimType')).toBe('Property');
    expect(url.searchParams.get('marketCode')).toBe('SAMPLE-B');
    expect(url.searchParams.has('page')).toBe(false);
    expect(url.searchParams.has('pageSize')).toBe(false);
  });

  it('omits default queue values from claim detail links', async () => {
    await mount();
    const claimLink = fixture.nativeElement.querySelector('.claim-link') as HTMLAnchorElement;
    const url = new URL(claimLink.href, 'http://localhost');

    expect(url.search).toBe('');
  });

  it('toggles sort direction and paginates through the results', async () => {
    await mount();
    let sortButton = fixture.nativeElement.querySelector(
      'th[aria-sort="none"] button[aria-label="Sort by claim reference"]',
    ) as HTMLButtonElement;
    sortButton.click();
    await fixture.whenStable();
    fixture.detectChanges();
    expect(component.query()).toMatchObject({ sort: 'claimReference', direction: 'desc' });

    sortButton = fixture.nativeElement.querySelector(
      'th[aria-sort="descending"] button[aria-label="Sorted descending by claim reference"]',
    ) as HTMLButtonElement;
    sortButton.click();
    await fixture.whenStable();
    fixture.detectChanges();
    expect(component.query()).toMatchObject({ sort: 'claimReference', direction: 'asc' });

    const nextPage = fixture.nativeElement.querySelector(
      '[aria-label="Next page"]',
    ) as HTMLButtonElement;
    nextPage.click();
    await fixture.whenStable();
    fixture.detectChanges();
    expect(component.query().page).toBe(2);
    expect(fixture.nativeElement.textContent).toContain('Showing 6');
  });

  it('renders an empty state when no claim matches the search', async () => {
    await mount();
    setFieldValue('input[type="search"]', 'NO-SUCH-CLAIM');
    submitFilters();
    await fixture.whenStable();
    fixture.detectChanges();

    expect(fixture.nativeElement.textContent).toContain('No claims match these filters');
  });

  it('reports filter reference-data errors instead of silently hiding them', async () => {
    provider.getMarkets = () => throwError(() => new Error('market service unavailable'));
    await mount();

    expect(fixture.nativeElement.textContent).toContain('Market filter options unavailable');
  });

  function setFieldValue(selector: string, value: string): void {
    const field = fixture.nativeElement.querySelector(selector) as
      HTMLInputElement | HTMLSelectElement;
    field.value = value;
    field.dispatchEvent(new Event(field instanceof HTMLSelectElement ? 'change' : 'input'));
    fixture.detectChanges();
  }

  function submitFilters(): void {
    (fixture.nativeElement.querySelector('form') as HTMLFormElement).dispatchEvent(
      new Event('submit', { bubbles: true, cancelable: true }),
    );
    fixture.detectChanges();
  }
});

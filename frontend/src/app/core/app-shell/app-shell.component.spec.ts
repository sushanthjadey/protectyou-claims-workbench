import { Component } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { Router, provideRouter } from '@angular/router';
import { AppShellComponent } from './app-shell.component';

@Component({ template: '' })
class TestClaimRouteComponent {}

describe('AppShell', () => {
  let component: AppShellComponent;
  let fixture: ComponentFixture<AppShellComponent>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [AppShellComponent],
      providers: [
        provideRouter([{ path: 'claims/:claimId/:section', component: TestClaimRouteComponent }]),
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(AppShellComponent);
    component = fixture.componentInstance;
    await fixture.whenStable();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });

  it('does not label the API-backed Development environment as demo mode', () => {
    fixture.detectChanges();

    expect(fixture.nativeElement.querySelector('.demo-badge')).toBeNull();
    expect(fixture.nativeElement.querySelector('py-alert')).toBeNull();
  });

  it('provides a keyboard skip link to the main content landmark', () => {
    fixture.detectChanges();
    const skipLink = fixture.nativeElement.querySelector('.skip-link') as HTMLAnchorElement;
    const main = fixture.nativeElement.querySelector('#main-content') as HTMLElement;

    expect(skipLink.getAttribute('href')).toBe('#main-content');
    expect(main.getAttribute('tabindex')).toBe('-1');
  });

  it('shows the reference navigation items without exposing unapproved routes', () => {
    fixture.detectChanges();
    const navigation = fixture.nativeElement.querySelector('.primary-nav') as HTMLElement;

    for (const label of ['Claims', 'Documents', 'Communications', 'Reports', 'Settings']) {
      expect(navigation.textContent).toContain(label);
    }

    for (const label of ['Reports', 'Settings']) {
      const item = Array.from(navigation.querySelectorAll('[aria-disabled="true"]')).find(
        (candidate) => candidate.textContent?.trim() === label,
      );
      expect(item).toBeDefined();
    }
  });

  it('links contextual claim navigation to the claim currently being viewed', async () => {
    fixture.detectChanges();
    await TestBed.inject(Router).navigateByUrl(
      '/claims/sample-claim/documents?search=sample&status=UnderReview&internalToken=private',
    );
    await fixture.whenStable();
    fixture.detectChanges();

    const links = Array.from(
      fixture.nativeElement.querySelectorAll('.primary-nav a'),
    ) as HTMLAnchorElement[];
    const linkFor = (label: string) => links.find((link) => link.textContent?.trim() === label);

    expect(new URL(linkFor('Claims')!.href).pathname).toBe('/claims/sample-claim/overview');
    expect(new URL(linkFor('Documents')!.href).pathname).toBe('/claims/sample-claim/documents');
    expect(new URL(linkFor('Communications')!.href).pathname).toBe(
      '/claims/sample-claim/communications',
    );
    const navigationUrl = new URL(linkFor('Communications')!.href);
    expect(navigationUrl.searchParams.get('search')).toBe('sample');
    expect(navigationUrl.searchParams.get('status')).toBe('UnderReview');
    expect(navigationUrl.searchParams.has('internalToken')).toBe(false);
  });

  it('toggles the responsive primary navigation with an accessible state', () => {
    fixture.detectChanges();
    const toggle = fixture.nativeElement.querySelector('.navigation-toggle') as HTMLButtonElement;
    toggle.click();
    fixture.detectChanges();

    expect(toggle.getAttribute('aria-expanded')).toBe('true');
    expect(fixture.nativeElement.querySelector('.sidebar').classList).toContain('sidebar--open');
  });


  it('closes mobile navigation with Escape and restores focus to the toggle', () => {
    fixture.detectChanges();
    const toggle = fixture.nativeElement.querySelector('.navigation-toggle') as HTMLButtonElement;
    toggle.click();
    fixture.detectChanges();

    document.dispatchEvent(new KeyboardEvent('keydown', { key: 'Escape', bubbles: true }));
    fixture.detectChanges();

    expect(toggle.getAttribute('aria-expanded')).toBe('false');
    expect(fixture.nativeElement.querySelector('.sidebar').classList).not.toContain(
      'sidebar--open',
    );
    expect(document.activeElement).toBe(toggle);
  });

  it('keeps the local identity avatar and labels in a readable layout', () => {
    const rootStyle = document.documentElement.style;
    rootStyle.setProperty('--color-sidebar', '#06284b');
    rootStyle.setProperty('--color-text-primary', '#15253a');
    rootStyle.setProperty('--color-text-secondary', '#435468');
    fixture.detectChanges();
    const identity = fixture.nativeElement.querySelector('.user-chip') as HTMLElement;
    const identityCopy = fixture.nativeElement.querySelector('.user-chip__copy') as HTMLElement;
    const sidebar = fixture.nativeElement.querySelector('.sidebar') as HTMLElement;

    expect(getComputedStyle(sidebar).backgroundColor).toBe('rgb(6, 40, 75)');
    expect(getComputedStyle(identity).display).toBe('flex');
    expect(getComputedStyle(identityCopy).display).toBe('grid');
    expect(fixture.nativeElement.textContent).toContain('Claims Adjuster');
    expect(getComputedStyle(identityCopy.querySelector('strong')!).color).toBe('rgb(21, 37, 58)');
    expect(getComputedStyle(identityCopy.querySelector('small')!).color).toBe('rgb(67, 84, 104)');
    rootStyle.removeProperty('--color-sidebar');
    rootStyle.removeProperty('--color-text-primary');
    rootStyle.removeProperty('--color-text-secondary');
  });
});

import { ChangeDetectionStrategy, Component, DestroyRef, ElementRef, HostListener, ViewChild, inject, signal } from '@angular/core';
import {
  NavigationEnd,
  Params,
  Router,
  RouterLink,
  RouterLinkActive,
  RouterOutlet,
} from '@angular/router';
import { filter } from 'rxjs';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { environment } from '../../../environments/environment';
import { IconComponent } from '../../shared/ui/icon/icon.component';

@Component({
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [IconComponent, RouterLink, RouterLinkActive, RouterOutlet],
  selector: 'py-app-shell',
  styleUrl: './app-shell.component.scss',
  templateUrl: './app-shell.component.html',
})
export class AppShellComponent {
  private readonly router = inject(Router);
  private readonly destroyRef = inject(DestroyRef);
  protected readonly isMockData = environment.useMockData;
  protected readonly navigationOpen = signal(false);
  @ViewChild('navigationToggle') private navigationToggle?: ElementRef<HTMLButtonElement>;
  protected readonly claimId = signal(this.claimIdFromUrl(this.router.url));
  protected readonly claimNavigationParams = signal(
    this.safeClaimParams(this.router.parseUrl(this.router.url).queryParams),
  );

  constructor() {
    this.router.events
      .pipe(
        filter((event): event is NavigationEnd => event instanceof NavigationEnd),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((event) => {
        this.claimId.set(this.claimIdFromUrl(event.urlAfterRedirects));
        this.claimNavigationParams.set(
          this.safeClaimParams(this.router.parseUrl(event.urlAfterRedirects).queryParams),
        );
      });
  }

  protected toggleNavigation(): void {
    this.navigationOpen.update((isOpen) => !isOpen);
  }

  protected closeNavigation(restoreFocus = false): void {
    this.navigationOpen.set(false);
    if (restoreFocus) {
      this.navigationToggle?.nativeElement.focus();
    }
  }

  @HostListener('document:keydown', ['$event'])
  protected onDocumentKeydown(event: KeyboardEvent): void {
    if (event.key === 'Escape' && this.navigationOpen()) {
      event.preventDefault();
      this.closeNavigation(true);
    }
  }

  private claimIdFromUrl(url: string): string | null {
    const segments = this.router.parseUrl(url).root.children['primary']?.segments ?? [];
    return segments[0]?.path === 'claims' ? (segments[1]?.path ?? null) : null;
  }

  private safeClaimParams(params: Params): Record<string, string> {
    const allowed = [
      'search',
      'status',
      'claimType',
      'marketCode',
      'page',
      'pageSize',
      'sort',
      'direction',
    ];
    return Object.fromEntries(
      allowed.flatMap((key) => {
        const value = params[key];
        return typeof value === 'string' && value ? [[key, value]] : [];
      }),
    );
  }
}

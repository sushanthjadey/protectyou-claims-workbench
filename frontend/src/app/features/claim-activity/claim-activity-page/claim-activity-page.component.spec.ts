import { ComponentFixture, TestBed } from '@angular/core/testing';
import { ActivatedRoute, convertToParamMap } from '@angular/router';
import { Observable, of, Subject, throwError } from 'rxjs';
import { CLAIMS_DATA_PROVIDER } from '../../claims/data-access/claims-data-provider';
import { MockClaimsDataProvider } from '../../claims/data-access/mock-claims-data-provider';
import { ClaimCommunication, ClaimEvent } from '../../claims/data-access/claims.models';
import { ClaimActivityPageComponent } from './claim-activity-page.component';

const sampleEvent: ClaimEvent = {
  eventId: 'event-1',
  eventType: 'StatusChanged',
  occurredAt: '2026-11-25T14:10:00Z',
  actorDisplay: 'Sample adjuster',
  summary: 'Synthetic status change.',
};

const sampleCommunication: ClaimCommunication = {
  communicationId: 'communication-1',
  channel: 'Email',
  direction: 'inbound',
  summary: 'Synthetic estimate note.',
  occurredAt: '2026-11-25T14:05:00Z',
  recordedAt: '2026-11-25T14:06:00Z',
  recordedBy: 'Sample adjuster',
};

class ActivityProvider extends MockClaimsDataProvider {
  constructor(
    public events: Observable<readonly ClaimEvent[]>,
    public communications: Observable<readonly ClaimCommunication[]>,
  ) {
    super();
  }

  override getEvents(): Observable<readonly ClaimEvent[]> {
    return this.events;
  }

  override getCommunications(): Observable<readonly ClaimCommunication[]> {
    return this.communications;
  }
}

describe('ClaimActivityPageComponent', () => {
  let fixture: ComponentFixture<ClaimActivityPageComponent>;

  async function createFixture(provider: ActivityProvider): Promise<void> {
    await TestBed.configureTestingModule({
      imports: [ClaimActivityPageComponent],
      providers: [
        {
          provide: ActivatedRoute,
          useValue: { parent: { paramMap: of(convertToParamMap({ claimId: 'DEMO-1004588' })) } },
        },
        { provide: CLAIMS_DATA_PROVIDER, useValue: provider },
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(ClaimActivityPageComponent);
    fixture.detectChanges();
    await fixture.whenStable();
    fixture.detectChanges();
  }

  it('merges claim events and communication records in reverse chronological order', async () => {
    await createFixture(new ActivityProvider(of([sampleEvent]), of([sampleCommunication])));
    const text = fixture.nativeElement.textContent as string;

    expect(text).toContain('Activity Timeline');
    expect(fixture.nativeElement.querySelector('h1')?.textContent?.trim()).toBe(
      'Activity Timeline',
    );
    expect(text).toContain('Synthetic status change.');
    expect(text).toContain('Synthetic estimate note.');
    expect(text.indexOf('Synthetic status change.')).toBeLessThan(
      text.indexOf('Synthetic estimate note.'),
    );
  });

  it('shows an empty state when the claim has no events or communication records', async () => {
    await createFixture(new ActivityProvider(of([]), of([])));

    expect(fixture.nativeElement.textContent).toContain('No activity yet');
  });

  it('shows a retryable error and reloads activity after failure', async () => {
    const provider = new ActivityProvider(
      throwError(() => new Error('unavailable')),
      of([]),
    );
    await createFixture(provider);

    expect(fixture.nativeElement.textContent).toContain('Activity unavailable');

    provider.events = of([sampleEvent]);
    const retry = fixture.nativeElement.querySelector('button') as HTMLButtonElement;
    retry.click();
    fixture.detectChanges();
    await fixture.whenStable();
    fixture.detectChanges();

    expect(fixture.nativeElement.textContent).toContain('Synthetic status change.');
  });

  it('cancels a pending retry when the page is destroyed', async () => {
    const pending = new Subject<readonly ClaimEvent[]>();
    const provider = new ActivityProvider(of([sampleEvent]), of([]));
    let requests = 0;
    provider.getEvents = () => (++requests === 1 ? of([sampleEvent]) : pending);
    await createFixture(provider);

    fixture.componentInstance.retry();
    expect(pending.observed).toBe(true);

    fixture.destroy();

    expect(pending.observed).toBe(false);
  });
});

import { ComponentFixture, TestBed } from '@angular/core/testing';
import { ActivatedRoute, convertToParamMap } from '@angular/router';
import { of, throwError } from 'rxjs';
import { CLAIMS_DATA_PROVIDER } from '../../claims/data-access/claims-data-provider';
import { MockClaimsDataProvider } from '../../claims/data-access/mock-claims-data-provider';
import { ClaimCommunicationsPage } from './claim-communications-page.component';

describe('ClaimCommunicationsPage', () => {
  let fixture: ComponentFixture<ClaimCommunicationsPage>;
  let provider: MockClaimsDataProvider;

  beforeEach(async () => {
    provider = new MockClaimsDataProvider();
    await TestBed.configureTestingModule({
      imports: [ClaimCommunicationsPage],
      providers: [
        {
          provide: ActivatedRoute,
          useValue: { parent: { paramMap: of(convertToParamMap({ claimId: 'DEMO-1004588' })) } },
        },
        { provide: CLAIMS_DATA_PROVIDER, useValue: provider },
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(ClaimCommunicationsPage);
    fixture.detectChanges();
    await fixture.whenStable();
    fixture.detectChanges();
  });

  it('shows claim-scoped communication records without implying delivery', () => {
    const text = fixture.nativeElement.textContent as string;

    expect(text).toContain('Repairer Communications');
    expect(fixture.nativeElement.querySelector('h1')?.textContent?.trim()).toBe(
      'Repairer Communications',
    );
    expect(text).toContain('Synthetic repair estimate received for review.');
    expect(text).toContain('This records a communication; it does not send a message.');
    expect(text).not.toContain('Message sent');
  });

  it('presents the conversation from oldest to newest', () => {
    const records = Array.from(
      (fixture.nativeElement as HTMLElement).querySelectorAll('.communication-card'),
    );

    expect(records[0].textContent).toContain('Synthetic repair estimate received for review.');
    expect(records[1].textContent).toContain('inspection timing was discussed.');
  });

  it('identifies repairer and adjuster messages with conversation avatars', () => {
    const records = Array.from(
      (fixture.nativeElement as HTMLElement).querySelectorAll('.communication-card'),
    );

    expect(records[0].querySelector('.communication-avatar')?.textContent?.trim()).toBe('RP');
    expect(
      records[0]
        .querySelector('.communication-card__sender')
        ?.textContent?.replace(/\s+/g, ' ')
        .trim(),
    ).toBe('Repairer SAMPLE-REPAIRER-01');
    expect(records[1].querySelector('.communication-avatar')?.textContent?.trim()).toBe('DA');
    expect(records[1].querySelector('.communication-card__sender')?.textContent?.trim()).toBe(
      'Sample adjuster',
    );
  });

  it('keeps message sending unavailable while offering record-only communication', () => {
    const composer = (fixture.nativeElement as HTMLElement).querySelector('.message-composer');

    expect(composer?.textContent).toContain(
      'Sending is unavailable. Use Record communication to log an interaction.',
    );
    expect(composer?.querySelector('input')).toHaveProperty('disabled', true);
    expect(composer?.querySelector('button')).toHaveProperty('disabled', true);
  });

  it('validates required fields before attempting to record a communication', () => {
    openCommunicationForm();
    (fixture.nativeElement.querySelector('form') as HTMLFormElement).dispatchEvent(
      new Event('submit', { bubbles: true, cancelable: true }),
    );
    fixture.detectChanges();

    expect(fixture.nativeElement.textContent).toContain('Enter a communication channel.');
    expect(fixture.nativeElement.textContent).toContain('Enter a summary.');
  });

  it('surfaces sample-mode write failure without adding a successful record', async () => {
    openCommunicationForm();
    setFieldValue('input[formControlName="channel"]', 'Email');
    setFieldValue('textarea[formControlName="summary"]', 'Synthetic note for a test.');
    (fixture.nativeElement.querySelector('form') as HTMLFormElement).dispatchEvent(
      new Event('submit', { bubbles: true, cancelable: true }),
    );
    fixture.detectChanges();
    await fixture.whenStable();
    fixture.detectChanges();

    expect(fixture.nativeElement.textContent).toContain('Sample data is read-only');
    expect(fixture.nativeElement.textContent).not.toContain('Communication record created');
    expect(fixture.nativeElement.querySelectorAll('.communication-card')).toHaveLength(2);
  });

  it('rejects a summary that exceeds the API contract limit', () => {
    openCommunicationForm();
    setFieldValue('input[formControlName="channel"]', 'Email');
    setFieldValue('textarea[formControlName="summary"]', 'x'.repeat(5001));
    (fixture.nativeElement.querySelector('form') as HTMLFormElement).dispatchEvent(
      new Event('submit', { bubbles: true, cancelable: true }),
    );
    fixture.detectChanges();

    expect(fixture.nativeElement.textContent).toContain(
      'Summary must be 5,000 characters or fewer.',
    );
    expect(fixture.nativeElement.textContent).not.toContain('Sample data is read-only');
  });


  it('includes an explicitly entered interaction date as an ISO UTC timestamp', async () => {
    let capturedRequest: import('../../claims/data-access/claims.models').CreateCommunicationRequest | undefined;
    const response = {
      communicationId: 'communication-created',
      channel: 'Phone',
      direction: 'outbound' as const,
      summary: 'Repairer confirmed inspection.',
      occurredAt: '2026-12-14T12:00:00.000Z',
      recordedAt: '2026-12-14T12:05:00.000Z',
    };
    provider.createCommunication = (_claimId, request) => {
      capturedRequest = request;
      return of(response);
    };
    openCommunicationForm();
    setFieldValue('input[formControlName="channel"]', 'Phone');
    setFieldValue('textarea[formControlName="summary"]', 'Repairer confirmed inspection.');
    const dateField = fixture.nativeElement.querySelector(
      '#communication-occurred-at',
    ) as HTMLInputElement;
    const localDateTime = '2026-12-14T12:00';
    const expectedUtc = new Date(localDateTime).toISOString();
    dateField.value = localDateTime;
    dateField.dispatchEvent(new Event('input'));
    fixture.detectChanges();
    (fixture.nativeElement.querySelector('form') as HTMLFormElement).dispatchEvent(
      new Event('submit', { bubbles: true, cancelable: true }),
    );
    await fixture.whenStable();
    fixture.detectChanges();

    expect(capturedRequest?.occurredAt).toBe(expectedUtc);
    expect(fixture.nativeElement.textContent).toContain('Communication record created.');
  });

  it('shows an empty state when no communication records exist', async () => {
    provider.getCommunications = () => of([]);
    fixture.componentInstance.retry();
    await fixture.whenStable();
    fixture.detectChanges();

    expect(fixture.nativeElement.textContent).toContain('No communications recorded');
  });

  it('shows a retryable error state when communication records cannot be loaded', async () => {
    provider.getCommunications = () => throwError(() => new Error('communications unavailable'));
    fixture.componentInstance.retry();
    await fixture.whenStable();
    fixture.detectChanges();

    expect(fixture.nativeElement.textContent).toContain('Communications unavailable');
    expect(fixture.nativeElement.textContent).toContain(
      'Claim communication records could not be loaded.',
    );
  });

  function openCommunicationForm(): void {
    const buttons = (fixture.nativeElement as HTMLElement).querySelectorAll('button');
    const button = Array.from(buttons).find((candidate) =>
      candidate.textContent?.includes('Record communication'),
    ) as HTMLButtonElement;
    button.click();
    fixture.detectChanges();
  }

  function setFieldValue(selector: string, value: string): void {
    const field = fixture.nativeElement.querySelector(selector) as
      HTMLInputElement | HTMLTextAreaElement;
    field.value = value;
    field.dispatchEvent(new Event(field instanceof HTMLSelectElement ? 'change' : 'input'));
    fixture.detectChanges();
  }
});

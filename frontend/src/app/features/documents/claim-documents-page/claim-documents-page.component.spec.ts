import { ComponentFixture, TestBed } from '@angular/core/testing';
import { ActivatedRoute, convertToParamMap } from '@angular/router';
import { of, throwError } from 'rxjs';
import { CLAIMS_DATA_PROVIDER } from '../../claims/data-access/claims-data-provider';
import { MockClaimsDataProvider } from '../../claims/data-access/mock-claims-data-provider';
import { ClaimDocumentsPage } from './claim-documents-page.component';

describe('ClaimDocumentsPage', () => {
  let fixture: ComponentFixture<ClaimDocumentsPage>;
  let provider: MockClaimsDataProvider;

  beforeEach(async () => {
    provider = new MockClaimsDataProvider();
    await TestBed.configureTestingModule({
      imports: [ClaimDocumentsPage],
      providers: [
        {
          provide: ActivatedRoute,
          useValue: { parent: { paramMap: of(convertToParamMap({ claimId: 'DEMO-1004588' })) } },
        },
        { provide: CLAIMS_DATA_PROVIDER, useValue: provider },
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(ClaimDocumentsPage);
    fixture.detectChanges();
    await fixture.whenStable();
    fixture.detectChanges();
  });

  it('lists claim-scoped synthetic document metadata', () => {
    const text = fixture.nativeElement.textContent as string;

    expect(text).toContain('Documents');
    expect(fixture.nativeElement.querySelector('h1')?.textContent?.trim()).toBe('Documents');
    expect(text).toContain('sample-loss-report.pdf');
    expect(text).toContain('Sample adjuster');
  });

  it('keeps the document table scroll region constrained within narrow layouts', () => {
    const scrollRegion = fixture.nativeElement.querySelector(
      '.document-table__scroll',
    ) as HTMLElement;

    expect(getComputedStyle(scrollRegion).minWidth).toBe('0px');
    expect(getComputedStyle(scrollRegion).contain).toBe('paint');
  });

  it('rejects a file that exceeds the 10 MiB limit before upload', () => {
    openUploadForm();
    const input = fixture.nativeElement.querySelector('input[type="file"]') as HTMLInputElement;
    const oversizedFile = new File([new Uint8Array(10 * 1024 * 1024 + 1)], 'large.pdf', {
      type: 'application/pdf',
    });
    Object.defineProperty(input, 'files', { configurable: true, value: [oversizedFile] });
    input.dispatchEvent(new Event('change'));
    fixture.detectChanges();
    (fixture.nativeElement.querySelector('form') as HTMLFormElement).dispatchEvent(
      new Event('submit', { bubbles: true, cancelable: true }),
    );
    fixture.detectChanges();

    expect(fixture.nativeElement.textContent).toContain('10 MiB');
    expect(fixture.nativeElement.textContent).not.toContain('Document uploaded');
  });

  it('rejects a file when its extension and media type do not match the allowlist', () => {
    openUploadForm();
    const input = fixture.nativeElement.querySelector('input[type="file"]') as HTMLInputElement;
    const mismatchedFile = new File(['not a PDF'], 'report.exe', { type: 'application/pdf' });
    Object.defineProperty(input, 'files', { configurable: true, value: [mismatchedFile] });
    input.dispatchEvent(new Event('change'));
    fixture.detectChanges();
    (fixture.nativeElement.querySelector('form') as HTMLFormElement).dispatchEvent(
      new Event('submit', { bubbles: true, cancelable: true }),
    );
    fixture.detectChanges();

    expect(fixture.nativeElement.textContent).toContain('Choose a PDF, PNG or JPEG file');
    expect(fixture.nativeElement.textContent).not.toContain('Sample data is read-only');
  });

  it('does not claim a sample document upload succeeded', async () => {
    openUploadForm();
    const input = fixture.nativeElement.querySelector('input[type="file"]') as HTMLInputElement;
    const file = new File(['%PDF-1.7'], 'new-report.pdf', { type: 'application/pdf' });
    Object.defineProperty(input, 'files', { configurable: true, value: [file] });
    Object.defineProperty(input, 'value', {
      configurable: true,
      writable: true,
      value: 'C:\\fakepath\\new-report.pdf',
    });
    input.dispatchEvent(new Event('change'));
    fixture.detectChanges();
    (fixture.nativeElement.querySelector('form') as HTMLFormElement).dispatchEvent(
      new Event('submit', { bubbles: true, cancelable: true }),
    );
    fixture.detectChanges();
    await fixture.whenStable();
    fixture.detectChanges();

    expect(fixture.nativeElement.textContent).toContain('Sample data is read-only');
    expect(fixture.nativeElement.textContent).not.toContain('Document uploaded');
    expect(fixture.nativeElement.querySelectorAll('tbody tr')).toHaveLength(2);
  });

  it('surfaces unavailable downloads instead of offering a fake file', async () => {
    const download = fixture.nativeElement.querySelector(
      'button[aria-label^="Download"]',
    ) as HTMLButtonElement;
    download.click();
    fixture.detectChanges();
    await fixture.whenStable();
    fixture.detectChanges();

    expect(fixture.nativeElement.textContent).toContain(
      'Synthetic document content is not available',
    );
  });

  it('shows an empty state when the claim has no documents', async () => {
    provider.getDocuments = () => of([]);
    fixture.componentInstance.retry();
    await fixture.whenStable();
    fixture.detectChanges();

    expect(fixture.nativeElement.textContent).toContain('No documents yet');
  });

  it('shows an actionable error state when documents cannot be loaded', async () => {
    provider.getDocuments = () => throwError(() => new Error('document service unavailable'));
    fixture.componentInstance.retry();
    await fixture.whenStable();
    fixture.detectChanges();

    expect(fixture.nativeElement.textContent).toContain('Documents unavailable');
    expect(fixture.nativeElement.textContent).toContain('Claim documents could not be loaded.');
  });


  it('resets the native file picker after a successful upload so the same file can be selected again', async () => {
    const uploaded = {
      documentId: 'document-new',
      fileName: 'new-report.pdf',
      mediaType: 'application/pdf',
      sizeBytes: 8,
      uploadedAt: '2026-12-14T12:00:00Z',
    };
    provider.uploadDocument = () => of(uploaded);
    openUploadForm();
    const input = fixture.nativeElement.querySelector('input[type="file"]') as HTMLInputElement;
    const file = new File(['%PDF-1.7'], 'new-report.pdf', { type: 'application/pdf' });
    Object.defineProperty(input, 'files', { configurable: true, value: [file] });
    Object.defineProperty(input, 'value', {
      configurable: true,
      writable: true,
      value: 'C:\\fakepath\\new-report.pdf',
    });
    input.dispatchEvent(new Event('change'));
    fixture.detectChanges();
    (fixture.nativeElement.querySelector('form') as HTMLFormElement).dispatchEvent(
      new Event('submit', { bubbles: true, cancelable: true }),
    );
    await fixture.whenStable();
    fixture.detectChanges();

    expect(input.value).toBe('');
    expect(fixture.nativeElement.textContent).toContain('Document uploaded.');
  });

  function openUploadForm(): void {
    const buttons = (fixture.nativeElement as HTMLElement).querySelectorAll('button');
    const button = Array.from(buttons).find((candidate) =>
      candidate.textContent?.includes('Upload document'),
    ) as HTMLButtonElement;
    button.click();
    fixture.detectChanges();
  }
});

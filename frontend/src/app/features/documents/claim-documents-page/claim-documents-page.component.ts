import { DatePipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, DestroyRef, ElementRef, ViewChild, inject, signal } from '@angular/core';
import { FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { ActivatedRoute } from '@angular/router';
import { catchError, EMPTY, finalize, map, of, switchMap, take, tap } from 'rxjs';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { ApiProblemError } from '../../../core/http/problem-details.interceptor';
import { AlertComponent } from '../../../shared/ui/alert/alert.component';
import { EmptyStateComponent } from '../../../shared/ui/empty-state/empty-state.component';
import { ErrorStateComponent } from '../../../shared/ui/error-state/error-state.component';
import { IconComponent } from '../../../shared/ui/icon/icon.component';
import { LoadingIndicatorComponent } from '../../../shared/ui/loading-indicator/loading-indicator.component';
import {
  CLAIMS_DATA_PROVIDER,
  ClaimsDataProvider,
} from '../../claims/data-access/claims-data-provider';
import { ClaimDocument } from '../../claims/data-access/claims.models';

const MAX_FILE_BYTES = 10 * 1024 * 1024;
const ALLOWED_DOCUMENT_TYPES: Readonly<Record<string, string>> = {
  '.jpeg': 'image/jpeg',
  '.jpg': 'image/jpeg',
  '.pdf': 'application/pdf',
  '.png': 'image/png',
};

@Component({
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [
    AlertComponent,
    DatePipe,
    EmptyStateComponent,
    ErrorStateComponent,
    IconComponent,
    LoadingIndicatorComponent,
    ReactiveFormsModule,
  ],
  selector: 'py-claim-documents-page',
  styleUrl: './claim-documents-page.component.scss',
  templateUrl: './claim-documents-page.component.html',
})
export class ClaimDocumentsPage {
  private readonly route = inject(ActivatedRoute);
  private readonly destroyRef = inject(DestroyRef);
  private readonly data = inject<ClaimsDataProvider>(CLAIMS_DATA_PROVIDER);
  private claimId = '';

  @ViewChild('documentFileInput') private documentFileInput?: ElementRef<HTMLInputElement>;

  protected readonly documents = signal<readonly ClaimDocument[]>([]);
  protected readonly loading = signal(true);
  protected readonly error = signal<ApiProblemError | null>(null);
  protected readonly uploadOpen = signal(false);
  protected readonly selectedFile = signal<File | null>(null);
  protected readonly fileError = signal<string | null>(null);
  protected readonly uploading = signal(false);
  protected readonly uploadError = signal<ApiProblemError | null>(null);
  protected readonly uploadNotice = signal<string | null>(null);
  protected readonly downloadError = signal<ApiProblemError | null>(null);
  protected readonly downloadingDocumentId = signal<string | null>(null);
  protected readonly form = new FormGroup({
    description: new FormControl('', {
      nonNullable: true,
      validators: [Validators.maxLength(500)],
    }),
  });

  constructor() {
    this.route.parent?.paramMap
      .pipe(
        map((params) => params.get('claimId') ?? ''),
        tap((claimId) => {
          this.claimId = claimId;
          this.selectedFile.set(null);
          if (this.documentFileInput) this.documentFileInput.nativeElement.value = '';
          this.fileError.set(null);
          this.uploadError.set(null);
          this.uploadNotice.set(null);
          this.downloadError.set(null);
          this.form.reset({ description: '' });
        }),
        switchMap((claimId) => this.loadDocuments(claimId)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe();
  }

  toggleUploadForm(): void {
    this.uploadOpen.update((open) => !open);
    this.uploadError.set(null);
    this.uploadNotice.set(null);
  }

  onFileSelected(event: Event): void {
    const target = event.target;
    if (!(target instanceof HTMLInputElement)) return;

    const file = target.files?.[0] ?? null;
    this.selectedFile.set(file);
    this.fileError.set(file ? this.validateFile(file) : 'Select a document to upload.');
    this.uploadError.set(null);
    this.uploadNotice.set(null);
  }

  retry(): void {
    this.loadDocuments(this.claimId).pipe(takeUntilDestroyed(this.destroyRef)).subscribe();
  }

  upload(): void {
    if (this.uploading()) return;

    const file = this.selectedFile();
    if (!file) {
      this.fileError.set('Select a document to upload.');
      return;
    }

    const fileError = this.validateFile(file);
    if (fileError) {
      this.fileError.set(fileError);
      return;
    }

    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    this.uploadError.set(null);
    this.uploadNotice.set(null);
    this.uploading.set(true);
    const description = this.form.controls.description.value.trim();
    this.data
      .uploadDocument(this.claimId, file, description)
      .pipe(
        take(1),
        tap((document) => {
          this.documents.update((documents) => [document, ...documents]);
          this.selectedFile.set(null);
          if (this.documentFileInput) this.documentFileInput.nativeElement.value = '';
          this.fileError.set(null);
          this.form.reset({ description: '' });
          this.uploadOpen.set(false);
          this.uploadNotice.set('Document uploaded.');
        }),
        catchError((error: unknown) => {
          this.uploadError.set(
            this.asProblem(error, 'Upload unavailable', 'The document could not be uploaded.'),
          );
          return EMPTY;
        }),
        finalize(() => this.uploading.set(false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe();
  }

  download(document: ClaimDocument): void {
    if (this.downloadingDocumentId()) return;

    this.downloadError.set(null);
    this.downloadingDocumentId.set(document.documentId);
    this.data
      .downloadDocument(this.claimId, document.documentId)
      .pipe(
        take(1),
        tap((blob) => this.saveFile(blob, document.fileName)),
        catchError((error: unknown) => {
          this.downloadError.set(
            this.asProblem(error, 'Download unavailable', 'The document could not be downloaded.'),
          );
          return EMPTY;
        }),
        finalize(() => this.downloadingDocumentId.set(null)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe();
  }

  formatBytes(sizeBytes: number): string {
    if (sizeBytes < 1024) return `${sizeBytes} B`;
    if (sizeBytes < 1024 * 1024) return `${(sizeBytes / 1024).toFixed(1)} KB`;
    return `${(sizeBytes / (1024 * 1024)).toFixed(1)} MB`;
  }

  private loadDocuments(claimId: string) {
    this.loading.set(true);
    this.error.set(null);
    if (!claimId) {
      this.documents.set([]);
      this.error.set(
        new ApiProblemError(
          404,
          'Claim not found',
          'A claim identifier is required to list documents.',
        ),
      );
      this.loading.set(false);
      return of([]);
    }

    return this.data.getDocuments(claimId).pipe(
      take(1),
      tap((documents) => {
        this.documents.set(documents);
        this.loading.set(false);
      }),
      catchError((error: unknown) => {
        this.documents.set([]);
        this.error.set(
          this.asProblem(error, 'Documents unavailable', 'Claim documents could not be loaded.'),
        );
        this.loading.set(false);
        return of([]);
      }),
    );
  }

  private validateFile(file: File): string | null {
    if (file.size > MAX_FILE_BYTES) return 'Files must be 10 MiB or smaller.';

    const extension = file.name.slice(file.name.lastIndexOf('.')).toLowerCase();
    if (!ALLOWED_DOCUMENT_TYPES[extension] || ALLOWED_DOCUMENT_TYPES[extension] !== file.type) {
      return 'Choose a PDF, PNG or JPEG file. The server verifies the file content before storage.';
    }

    return null;
  }

  private saveFile(blob: Blob, fileName: string): void {
    const url = URL.createObjectURL(blob);
    const anchor = document.createElement('a');
    const safeName = fileName
      .normalize('NFKC')
      .replace(/[\\/:*?"<>|\u0000-\u001f\u007f]/g, '_')
      .replace(/^\.+/, '')
      .trim();
    anchor.href = url;
    anchor.download = safeName || 'claim-document';
    anchor.rel = 'noopener';
    anchor.hidden = true;
    document.body.append(anchor);
    anchor.click();
    anchor.remove();
    // Revoke after the browser has had an opportunity to consume the object URL.
    window.setTimeout(() => URL.revokeObjectURL(url), 1_000);
  }

  private asProblem(error: unknown, title: string, detail: string): ApiProblemError {
    return error instanceof ApiProblemError ? error : new ApiProblemError(500, title, detail);
  }
}

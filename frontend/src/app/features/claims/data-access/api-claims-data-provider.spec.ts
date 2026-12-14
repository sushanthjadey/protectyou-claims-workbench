import { HttpHeaders, provideHttpClient, withInterceptors } from '@angular/common/http';
import { provideHttpClientTesting, HttpTestingController } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { firstValueFrom } from 'rxjs';
import {
  ApiProblemError,
  problemDetailsInterceptor,
} from '../../../core/http/problem-details.interceptor';
import {
  ClaimCommunication,
  ClaimDetail,
  ClaimDocument,
  ClaimEvent,
  ClaimQuery,
  PagedClaims,
  WorkbenchSummary,
} from './claims.models';
import { ApiClaimsDataProvider } from './api-claims-data-provider';

const query: ClaimQuery = {
  search: 'CLM-1042',
  status: 'UnderReview',
  claimType: 'Property',
  marketCode: 'GB',
  page: 2,
  pageSize: 10,
  sort: 'claimReference',
  direction: 'asc',
};

const claim: ClaimDetail = {
  claimId: 'claim-1042',
  claimReference: 'CLM-1042',
  claimType: 'Property',
  status: 'UnderReview',
  marketCode: 'GB',
  version: 3,
};

describe('ApiClaimsDataProvider', () => {
  let provider: ApiClaimsDataProvider;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(withInterceptors([problemDetailsInterceptor])),
        provideHttpClientTesting(),
      ],
    });

    provider = TestBed.inject(ApiClaimsDataProvider);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('loads the workbench summary from the API', async () => {
    const summary: WorkbenchSummary = { totalClaims: 12 };
    const response = firstValueFrom(provider.getSummary());

    const request = http.expectOne('/api/v1/workbench/summary');
    expect(request.request.method).toBe('GET');
    request.flush(summary);

    await expect(response).resolves.toEqual(summary);
  });

  it('sends search, filters, sorting, and pagination to the claims endpoint', async () => {
    const page: PagedClaims = { items: [claim], page: 2, pageSize: 10, totalCount: 21 };
    const response = firstValueFrom(provider.searchClaims(query));

    const request = http.expectOne((candidate) => candidate.url === '/api/v1/claims');
    expect(request.request.method).toBe('GET');
    expect(request.request.params.keys().sort()).toEqual([
      'claimType',
      'direction',
      'marketCode',
      'page',
      'pageSize',
      'search',
      'sort',
      'status',
    ]);
    expect(request.request.params.get('search')).toBe('CLM-1042');
    expect(request.request.params.get('status')).toBe('UnderReview');
    expect(request.request.params.get('claimType')).toBe('Property');
    expect(request.request.params.get('marketCode')).toBe('GB');
    expect(request.request.params.get('page')).toBe('2');
    expect(request.request.params.get('pageSize')).toBe('10');
    expect(request.request.params.get('sort')).toBe('claimReference');
    expect(request.request.params.get('direction')).toBe('asc');
    request.flush(page);

    await expect(response).resolves.toEqual(page);
  });

  it('retains the response ETag when loading a claim', async () => {
    const response = firstValueFrom(provider.getClaim(claim.claimId));

    const request = http.expectOne('/api/v1/claims/claim-1042');
    expect(request.request.method).toBe('GET');
    request.flush(claim, { headers: new HttpHeaders({ ETag: '"claim-v3"' }) });

    await expect(response).resolves.toEqual({ claim, etag: '"claim-v3"' });
  });

  it('rejects a successful claim response with an empty body', async () => {
    const response = firstValueFrom(provider.getClaim(claim.claimId));

    http.expectOne('/api/v1/claims/claim-1042').flush(null);

    await expect(response).rejects.toThrow('The claims API returned an empty response body.');
  });

  it('rejects a successful status update response with an empty body', async () => {
    const response = firstValueFrom(
      provider.updateStatus(claim.claimId, '"claim-v3"', { targetStatus: 'Approved' }),
    );

    http.expectOne('/api/v1/claims/claim-1042/status').flush(null);

    await expect(response).rejects.toThrow('The claims API returned an empty response body.');
  });

  it('loads market definitions from the markets endpoint', async () => {
    const markets = [{ code: 'GB', displayName: 'GB' }];
    const response = firstValueFrom(provider.getMarkets());

    const request = http.expectOne('/api/v1/markets');
    expect(request.request.method).toBe('GET');
    request.flush(markets);

    await expect(response).resolves.toEqual(markets);
  });

  it('loads claim events, documents, and communications from their claim routes', async () => {
    const events: ClaimEvent[] = [
      { eventId: 'event-1', eventType: 'ClaimReported', occurredAt: '2026-01-02T03:04:05Z' },
    ];
    const documents: ClaimDocument[] = [
      {
        documentId: 'document-1',
        fileName: 'estimate.pdf',
        mediaType: 'application/pdf',
        sizeBytes: 1200,
        uploadedAt: '2026-01-02T03:04:05Z',
      },
    ];
    const communications: ClaimCommunication[] = [
      {
        communicationId: 'communication-1',
        channel: 'Email',
        direction: 'outbound',
        summary: 'Repairer contacted',
        recordedAt: '2026-01-02T03:04:05Z',
      },
    ];
    const eventResponse = firstValueFrom(provider.getEvents('claim-1042'));
    const documentResponse = firstValueFrom(provider.getDocuments('claim-1042'));
    const communicationResponse = firstValueFrom(provider.getCommunications('claim-1042'));

    const eventRequest = http.expectOne('/api/v1/claims/claim-1042/events');
    const documentRequest = http.expectOne('/api/v1/claims/claim-1042/documents');
    const communicationRequest = http.expectOne('/api/v1/claims/claim-1042/communications');
    expect(eventRequest.request.method).toBe('GET');
    expect(documentRequest.request.method).toBe('GET');
    expect(communicationRequest.request.method).toBe('GET');
    eventRequest.flush(events);
    documentRequest.flush(documents);
    communicationRequest.flush(communications);

    await expect(eventResponse).resolves.toEqual(events);
    await expect(documentResponse).resolves.toEqual(documents);
    await expect(communicationResponse).resolves.toEqual(communications);
  });

  it('posts documents as multipart form data without setting a content type', async () => {
    const file = new File(['estimate'], 'estimate.pdf', { type: 'application/pdf' });
    const document: ClaimDocument = {
      documentId: 'document-2',
      fileName: file.name,
      mediaType: file.type,
      sizeBytes: file.size,
      uploadedAt: '2026-01-02T03:04:05Z',
    };
    const response = firstValueFrom(provider.uploadDocument('claim-1042', file, 'Repair estimate'));

    const request = http.expectOne('/api/v1/claims/claim-1042/documents');
    expect(request.request.method).toBe('POST');
    expect(request.request.headers.has('Content-Type')).toBe(false);
    expect(request.request.body).toBeInstanceOf(FormData);
    expect((request.request.body as FormData).get('file')).toBe(file);
    expect((request.request.body as FormData).get('description')).toBe('Repair estimate');
    request.flush(document);

    await expect(response).resolves.toEqual(document);
  });

  it('downloads document content as a blob', async () => {
    const content = new Blob(['estimate'], { type: 'application/pdf' });
    const response = firstValueFrom(provider.downloadDocument('claim-1042', 'document-1'));

    const request = http.expectOne('/api/v1/claims/claim-1042/documents/document-1');
    expect(request.request.method).toBe('GET');
    expect(request.request.responseType).toBe('blob');
    request.flush(content);

    await expect(response).resolves.toBe(content);
  });

  it('updates claim status using the current ETag', async () => {
    const response = firstValueFrom(
      provider.updateStatus(claim.claimId, '"claim-v3"', {
        targetStatus: 'Approved',
        reason: 'Coverage confirmed',
      }),
    );

    const request = http.expectOne('/api/v1/claims/claim-1042/status');
    expect(request.request.method).toBe('PATCH');
    expect(request.request.headers.get('If-Match')).toBe('"claim-v3"');
    expect(request.request.body).toEqual({
      targetStatus: 'Approved',
      reason: 'Coverage confirmed',
    });
    request.flush(
      { ...claim, status: 'Approved' },
      { headers: new HttpHeaders({ ETag: '"claim-v4"' }) },
    );

    await expect(response).resolves.toEqual({
      claim: { ...claim, status: 'Approved' },
      etag: '"claim-v4"',
    });
  });

  it('creates repairer communication records without implying delivery or idempotency guarantees', async () => {
    const requestBody = {
      channel: 'Email',
      direction: 'outbound' as const,
      summary: 'Repairer contacted',
    };
    const response = firstValueFrom(provider.createCommunication('claim-1042', requestBody));

    const request = http.expectOne('/api/v1/claims/claim-1042/communications');
    expect(request.request.method).toBe('POST');
    expect(request.request.headers.has('Idempotency-Key')).toBe(false);
    expect(request.request.body).toEqual(requestBody);
    const communication: ClaimCommunication = {
      ...requestBody,
      communicationId: 'communication-2',
      recordedAt: '2026-01-02T03:04:05Z',
    };
    request.flush(communication);

    await expect(response).resolves.toEqual(communication);
  });

  it('maps API Problem Details responses to ApiProblemError', async () => {
    const response = firstValueFrom(provider.getMarkets());

    http.expectOne('/api/v1/markets').flush(
      { title: 'Market service unavailable', detail: 'Try again later.', traceId: 'trace-123' },
      {
        status: 503,
        statusText: 'Service Unavailable',
        headers: new HttpHeaders({ 'Content-Type': 'application/problem+json' }),
      },
    );

    await expect(response).rejects.toBeInstanceOf(ApiProblemError);
    await expect(response).rejects.toMatchObject({
      name: 'ApiProblemError',
      status: 503,
      title: 'Market service unavailable',
      detail: 'Try again later.',
      traceId: 'trace-123',
    });
  });
});

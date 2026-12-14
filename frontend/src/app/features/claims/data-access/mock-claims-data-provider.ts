import { Injectable } from '@angular/core';
import { Observable, of, throwError } from 'rxjs';
import { ApiProblemError } from '../../../core/http/problem-details.interceptor';
import {
  ClaimCommunication,
  ClaimDetail,
  ClaimDetailResponse,
  ClaimDocument,
  ClaimEvent,
  ClaimQuery,
  CreateCommunicationRequest,
  Market,
  PagedClaims,
  UpdateClaimStatusRequest,
  WorkbenchSummary,
} from './claims.models';
import { ClaimsDataProvider } from './claims-data-provider';

const sampleClaims: readonly ClaimDetail[] = [
  {
    claimId: '8ac37960-16a6-4b77-b1d7-01189c700001',
    claimReference: 'DEMO-1004589',
    claimType: 'Motor',
    status: 'Reported',
    marketCode: 'SAMPLE-A',
    reportedAt: '2026-11-24T09:20:00Z',
    lastActivityAt: '2026-11-24T09:20:00Z',
    exposure: {
      currencyCode: 'USD',
      reserveAmount: 18500,
      paidAmount: 0,
      recoveryAmount: 0,
      asOf: '2026-11-24T09:20:00Z',
    },
    version: 1,
    policyReference: 'SAMPLE-POLICY-01',
    claimant: { displayName: 'Sample claimant A' },
    allowedTransitions: ['UnderReview'],
    lossDate: '2026-11-23T15:00:00Z',
    description: 'Synthetic motor claim for interface review.',
  },
  {
    claimId: '8ac37960-16a6-4b77-b1d7-01189c700002',
    claimReference: 'DEMO-1004588',
    claimType: 'Property',
    status: 'UnderReview',
    marketCode: 'SAMPLE-B',
    reportedAt: '2026-11-20T10:10:00Z',
    lastActivityAt: '2026-11-25T14:10:00Z',
    exposure: {
      currencyCode: 'USD',
      reserveAmount: 125000,
      paidAmount: 0,
      recoveryAmount: 0,
      asOf: '2026-11-25T14:10:00Z',
    },
    version: 3,
    policyReference: 'SAMPLE-POLICY-02',
    claimant: { displayName: 'Sample property claimant' },
    allowedTransitions: ['AwaitingInformation', 'Approved', 'Declined'],
    lossDate: '2026-11-19T08:00:00Z',
    description: 'Synthetic property claim record for interface review.',
  },
  {
    claimId: '8ac37960-16a6-4b77-b1d7-01189c700003',
    claimReference: 'DEMO-1004587',
    claimType: 'Motor',
    status: 'AwaitingInformation',
    marketCode: 'SAMPLE-A',
    reportedAt: '2026-11-18T12:35:00Z',
    lastActivityAt: '2026-11-23T16:45:00Z',
    exposure: {
      currencyCode: 'EUR',
      reserveAmount: 76400,
      paidAmount: 0,
      recoveryAmount: 0,
      asOf: '2026-11-23T16:45:00Z',
    },
    version: 2,
    policyReference: 'SAMPLE-POLICY-03',
    claimant: { displayName: 'Sample claimant C' },
    allowedTransitions: ['UnderReview'],
    lossDate: '2026-11-17T06:00:00Z',
    description: 'Synthetic claim awaiting additional information.',
  },
  {
    claimId: '8ac37960-16a6-4b77-b1d7-01189c700004',
    claimReference: 'DEMO-1004586',
    claimType: 'Property',
    status: 'Approved',
    marketCode: 'SAMPLE-C',
    reportedAt: '2026-11-12T08:00:00Z',
    lastActivityAt: '2026-11-24T11:30:00Z',
    exposure: {
      currencyCode: 'GBP',
      reserveAmount: 9800,
      paidAmount: 1200,
      recoveryAmount: 0,
      asOf: '2026-11-24T11:30:00Z',
    },
    version: 4,
    policyReference: 'SAMPLE-POLICY-04',
    claimant: { displayName: 'Sample claimant D' },
    allowedTransitions: ['Settled'],
    lossDate: '2026-11-10T11:00:00Z',
    description: 'Synthetic property claim with an approved status.',
  },
  {
    claimId: '8ac37960-16a6-4b77-b1d7-01189c700005',
    claimReference: 'DEMO-1004585',
    claimType: 'Motor',
    status: 'Declined',
    marketCode: 'SAMPLE-B',
    reportedAt: '2026-11-10T10:00:00Z',
    lastActivityAt: '2026-11-21T09:00:00Z',
    exposure: {
      currencyCode: 'USD',
      reserveAmount: 42000,
      paidAmount: 0,
      recoveryAmount: 0,
      asOf: '2026-11-21T09:00:00Z',
    },
    version: 2,
    policyReference: 'SAMPLE-POLICY-05',
    claimant: { displayName: 'Sample claimant E' },
    allowedTransitions: [],
    lossDate: '2026-11-09T17:00:00Z',
    description: 'Synthetic claim record in a final decision state.',
  },
  {
    claimId: '8ac37960-16a6-4b77-b1d7-01189c700006',
    claimReference: 'DEMO-1004584',
    claimType: 'Property',
    status: 'Settled',
    marketCode: 'SAMPLE-C',
    reportedAt: '2026-11-05T07:00:00Z',
    lastActivityAt: '2026-11-19T12:00:00Z',
    exposure: {
      currencyCode: 'GBP',
      reserveAmount: 24000,
      paidAmount: 24000,
      recoveryAmount: 0,
      asOf: '2026-11-19T12:00:00Z',
    },
    version: 5,
    policyReference: 'SAMPLE-POLICY-06',
    claimant: { displayName: 'Sample claimant F' },
    allowedTransitions: ['Closed'],
    lossDate: '2026-11-04T12:00:00Z',
    description: 'Synthetic settled claim record.',
  },
  {
    claimId: '8ac37960-16a6-4b77-b1d7-01189c700007',
    claimReference: 'DEMO-1004583',
    claimType: 'Motor',
    status: 'Closed',
    marketCode: 'SAMPLE-A',
    reportedAt: '2026-10-28T13:00:00Z',
    lastActivityAt: '2026-11-15T09:10:00Z',
    exposure: {
      currencyCode: 'USD',
      reserveAmount: 7600,
      paidAmount: 7600,
      recoveryAmount: 0,
      asOf: '2026-11-15T09:10:00Z',
    },
    version: 6,
    policyReference: 'SAMPLE-POLICY-07',
    claimant: { displayName: 'Sample claimant G' },
    allowedTransitions: [],
    lossDate: '2026-10-26T18:00:00Z',
    description: 'Synthetic closed claim record.',
  },
  {
    claimId: '8ac37960-16a6-4b77-b1d7-01189c700008',
    claimReference: 'DEMO-1004582',
    claimType: 'Property',
    status: 'UnderReview',
    marketCode: 'SAMPLE-B',
    reportedAt: '2026-10-21T08:10:00Z',
    lastActivityAt: '2026-11-12T15:20:00Z',
    exposure: {
      currencyCode: 'EUR',
      reserveAmount: 31000,
      paidAmount: 0,
      recoveryAmount: 0,
      asOf: '2026-11-12T15:20:00Z',
    },
    version: 1,
    policyReference: 'SAMPLE-POLICY-08',
    claimant: { displayName: 'Sample claimant H' },
    allowedTransitions: ['AwaitingInformation', 'Approved', 'Declined'],
    lossDate: '2026-10-20T07:00:00Z',
    description: 'Synthetic claim record for queue pagination.',
  },
];

const sampleMarkets: readonly Market[] = [
  { code: 'SAMPLE-A', displayName: 'Sample market A', currencyCode: 'USD' },
  { code: 'SAMPLE-B', displayName: 'Sample market B', currencyCode: 'EUR' },
  { code: 'SAMPLE-C', displayName: 'Sample market C', currencyCode: 'GBP' },
];

const sampleEvents: readonly ClaimEvent[] = [
  {
    eventId: 'sample-event-created',
    eventType: 'ClaimCreated',
    occurredAt: '2026-11-20T10:10:00Z',
    actorDisplay: 'Sample system',
    summary: 'Synthetic claim record created.',
  },
  {
    eventId: 'sample-event-review',
    eventType: 'StatusChanged',
    occurredAt: '2026-11-25T14:10:00Z',
    actorDisplay: 'Sample adjuster',
    summary: 'Synthetic claim moved to Under Review.',
  },
];

const sampleDocuments: readonly ClaimDocument[] = [
  {
    documentId: '8ac37960-16a6-4b77-b1d7-01189c701001',
    fileName: 'sample-loss-report.pdf',
    mediaType: 'application/pdf',
    sizeBytes: 482120,
    description: 'Synthetic loss report metadata.',
    uploadedAt: '2026-11-23T14:05:00Z',
    uploadedBy: 'Sample adjuster',
  },
  {
    documentId: '8ac37960-16a6-4b77-b1d7-01189c701002',
    fileName: 'sample-repair-estimate.pdf',
    mediaType: 'application/pdf',
    sizeBytes: 814300,
    description: 'Synthetic repair estimate metadata.',
    uploadedAt: '2026-11-25T14:02:00Z',
    uploadedBy: 'Sample repairer',
  },
];

const sampleCommunications: readonly ClaimCommunication[] = [
  {
    communicationId: '8ac37960-16a6-4b77-b1d7-01189c702001',
    repairerReference: 'SAMPLE-REPAIRER-01',
    channel: 'Email',
    direction: 'inbound',
    subject: 'Estimate received',
    summary: 'Synthetic repair estimate received for review.',
    occurredAt: '2026-11-25T14:05:00Z',
    recordedAt: '2026-11-25T14:06:00Z',
    recordedBy: 'Sample adjuster',
  },
  {
    communicationId: '8ac37960-16a6-4b77-b1d7-01189c702002',
    repairerReference: 'SAMPLE-REPAIRER-01',
    channel: 'Phone',
    direction: 'outbound',
    subject: 'Inspection follow-up',
    summary: 'Synthetic note: inspection timing was discussed.',
    occurredAt: '2026-11-25T14:10:00Z',
    recordedAt: '2026-11-25T14:12:00Z',
    recordedBy: 'Sample adjuster',
  },
];

@Injectable({ providedIn: 'root' })
export class MockClaimsDataProvider implements ClaimsDataProvider {
  getSummary(): Observable<WorkbenchSummary> {
    const countsByStatus: Record<string, number> = {};
    for (const claim of sampleClaims)
      countsByStatus[claim.status] = (countsByStatus[claim.status] ?? 0) + 1;
    return of({ totalClaims: sampleClaims.length, countsByStatus });
  }

  searchClaims(query: ClaimQuery): Observable<PagedClaims> {
    const filtered = sampleClaims.filter((claim) => {
      const matchesSearch =
        !query.search || claim.claimReference.toLowerCase().includes(query.search.toLowerCase());
      return (
        matchesSearch &&
        (!query.status || claim.status === query.status) &&
        (!query.claimType || claim.claimType === query.claimType) &&
        (!query.marketCode || claim.marketCode === query.marketCode)
      );
    });
    const sorted = [...filtered].sort((left, right) => {
      const leftValue = left[query.sort] ?? '';
      const rightValue = right[query.sort] ?? '';
      const comparison = String(leftValue).localeCompare(String(rightValue));
      return query.direction === 'asc' ? comparison : -comparison;
    });
    const start = (query.page - 1) * query.pageSize;
    return of({
      items: sorted.slice(start, start + query.pageSize),
      page: query.page,
      pageSize: query.pageSize,
      totalCount: filtered.length,
    });
  }

  getClaim(claimId: string): Observable<ClaimDetailResponse> {
    const claim = sampleClaims.find(
      (item) => item.claimId === claimId || item.claimReference === claimId,
    );
    return claim
      ? of({ claim, etag: `W/"sample-${claim.version ?? 1}"` })
      : throwError(
          () => new ApiProblemError(404, 'Claim not found', 'This sample claim is not available.'),
        );
  }

  getMarkets(): Observable<readonly Market[]> {
    return of(sampleMarkets);
  }

  getEvents(claimId: string): Observable<readonly ClaimEvent[]> {
    return this.hasClaim(claimId) ? of(sampleEvents) : this.notFound();
  }

  getDocuments(claimId: string): Observable<readonly ClaimDocument[]> {
    return this.hasClaim(claimId) ? of(sampleDocuments) : this.notFound();
  }

  uploadDocument(claimId: string, file: File, description: string): Observable<ClaimDocument> {
    if (!this.hasClaim(claimId)) return this.notFound();
    void file;
    void description;
    return this.writeUnavailable();
  }

  downloadDocument(claimId: string, documentId: string): Observable<Blob> {
    if (
      !this.hasClaim(claimId) ||
      !sampleDocuments.some((document) => document.documentId === documentId)
    ) {
      return this.notFound();
    }

    return throwError(
      () =>
        new ApiProblemError(
          503,
          'Sample document unavailable',
          'Synthetic document content is not available. Connect the claims API to download this document.',
        ),
    );
  }

  getCommunications(claimId: string): Observable<readonly ClaimCommunication[]> {
    return this.hasClaim(claimId) ? of(sampleCommunications) : this.notFound();
  }

  createCommunication(
    claimId: string,
    request: CreateCommunicationRequest,
  ): Observable<ClaimCommunication> {
    if (!this.hasClaim(claimId)) return this.notFound();
    void request;
    return this.writeUnavailable();
  }

  updateStatus(
    claimId: string,
    etag: string,
    request: UpdateClaimStatusRequest,
  ): Observable<ClaimDetailResponse> {
    if (!this.hasClaim(claimId)) return this.notFound();
    void etag;
    void request;
    return this.writeUnavailable();
  }

  private hasClaim(claimId: string): boolean {
    return sampleClaims.some(
      (claim) => claim.claimId === claimId || claim.claimReference === claimId,
    );
  }

  private notFound<T>(): Observable<T> {
    return throwError(
      () => new ApiProblemError(404, 'Claim not found', 'This sample claim is not available.'),
    );
  }

  private writeUnavailable<T>(): Observable<T> {
    return throwError(
      () =>
        new ApiProblemError(
          503,
          'Backend unavailable',
          'Sample data is read-only. Connect the claims API to save this change.',
        ),
    );
  }
}

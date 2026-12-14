import { InjectionToken } from '@angular/core';
import { Observable } from 'rxjs';
import {
  ClaimCommunication,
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

export interface ClaimsDataProvider {
  getSummary(): Observable<WorkbenchSummary>;
  searchClaims(query: ClaimQuery): Observable<PagedClaims>;
  getClaim(claimId: string): Observable<ClaimDetailResponse>;
  getMarkets(): Observable<readonly Market[]>;
  getEvents(claimId: string): Observable<readonly ClaimEvent[]>;
  getDocuments(claimId: string): Observable<readonly ClaimDocument[]>;
  uploadDocument(claimId: string, file: File, description: string): Observable<ClaimDocument>;
  downloadDocument(claimId: string, documentId: string): Observable<Blob>;
  getCommunications(claimId: string): Observable<readonly ClaimCommunication[]>;
  createCommunication(
    claimId: string,
    request: CreateCommunicationRequest,
  ): Observable<ClaimCommunication>;
  updateStatus(
    claimId: string,
    etag: string,
    request: UpdateClaimStatusRequest,
  ): Observable<ClaimDetailResponse>;
}

export const CLAIMS_DATA_PROVIDER = new InjectionToken<ClaimsDataProvider>('CLAIMS_DATA_PROVIDER');

import { HttpClient, HttpHeaders, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { map, Observable } from 'rxjs';
import { environment } from '../../../../environments/environment';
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

@Injectable({ providedIn: 'root' })
export class ApiClaimsDataProvider implements ClaimsDataProvider {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = environment.apiBaseUrl;

  getSummary(): Observable<WorkbenchSummary> {
    return this.http.get<WorkbenchSummary>(`${this.baseUrl}/workbench/summary`);
  }

  searchClaims(query: ClaimQuery): Observable<PagedClaims> {
    let params = new HttpParams()
      .set('page', query.page)
      .set('pageSize', query.pageSize)
      .set('sort', query.sort)
      .set('direction', query.direction);
    if (query.search) params = params.set('search', query.search);
    if (query.status) params = params.set('status', query.status);
    if (query.claimType) params = params.set('claimType', query.claimType);
    if (query.marketCode) params = params.set('marketCode', query.marketCode);

    return this.http.get<PagedClaims>(`${this.baseUrl}/claims`, { params });
  }

  getClaim(claimId: string): Observable<ClaimDetailResponse> {
    return this.http
      .get<ClaimDetail>(`${this.baseUrl}/claims/${encodeURIComponent(claimId)}`, {
        observe: 'response',
      })
      .pipe(
        map((response) => ({
          claim: requireResponseBody(response.body),
          etag: response.headers.get('ETag') ?? undefined,
        })),
      );
  }

  getMarkets(): Observable<readonly Market[]> {
    return this.http.get<readonly Market[]>(`${this.baseUrl}/markets`);
  }

  getEvents(claimId: string): Observable<readonly ClaimEvent[]> {
    return this.http.get<readonly ClaimEvent[]>(
      `${this.baseUrl}/claims/${encodeURIComponent(claimId)}/events`,
    );
  }

  getDocuments(claimId: string): Observable<readonly ClaimDocument[]> {
    return this.http.get<readonly ClaimDocument[]>(
      `${this.baseUrl}/claims/${encodeURIComponent(claimId)}/documents`,
    );
  }

  uploadDocument(claimId: string, file: File, description: string): Observable<ClaimDocument> {
    const body = new FormData();
    body.append('file', file);
    if (description) body.append('description', description);
    return this.http.post<ClaimDocument>(
      `${this.baseUrl}/claims/${encodeURIComponent(claimId)}/documents`,
      body,
    );
  }

  downloadDocument(claimId: string, documentId: string): Observable<Blob> {
    return this.http.get(
      `${this.baseUrl}/claims/${encodeURIComponent(claimId)}/documents/${encodeURIComponent(documentId)}`,
      { responseType: 'blob' },
    );
  }

  getCommunications(claimId: string): Observable<readonly ClaimCommunication[]> {
    return this.http.get<readonly ClaimCommunication[]>(
      `${this.baseUrl}/claims/${encodeURIComponent(claimId)}/communications`,
    );
  }

  createCommunication(
    claimId: string,
    request: CreateCommunicationRequest,
  ): Observable<ClaimCommunication> {
    return this.http.post<ClaimCommunication>(
      `${this.baseUrl}/claims/${encodeURIComponent(claimId)}/communications`,
      request,
    );
  }

  updateStatus(
    claimId: string,
    etag: string,
    request: UpdateClaimStatusRequest,
  ): Observable<ClaimDetailResponse> {
    return this.http
      .patch<ClaimDetail>(`${this.baseUrl}/claims/${encodeURIComponent(claimId)}/status`, request, {
        headers: new HttpHeaders({ 'If-Match': etag }),
        observe: 'response',
      })
      .pipe(
        map((response) => ({
          claim: requireResponseBody(response.body),
          etag: response.headers.get('ETag') ?? undefined,
        })),
      );
  }
}

function requireResponseBody<T>(body: T | null): T {
  if (body === null) {
    throw new Error('The claims API returned an empty response body.');
  }

  return body;
}

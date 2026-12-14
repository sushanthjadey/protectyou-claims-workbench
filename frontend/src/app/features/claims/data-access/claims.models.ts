export type ClaimStatus =
  | 'Reported'
  | 'UnderReview'
  | 'AwaitingInformation'
  | 'Approved'
  | 'Declined'
  | 'Settled'
  | 'Closed';

export type ClaimSort = 'reportedAt' | 'lastActivityAt' | 'claimReference';
export type SortDirection = 'asc' | 'desc';

export interface ExposureSummary {
  readonly currencyCode?: string;
  readonly reserveAmount?: number;
  readonly paidAmount?: number;
  readonly recoveryAmount?: number;
  readonly outstandingAmount?: number;
  readonly asOf?: string;
  readonly isStale?: boolean;
}

export interface ClaimListItem {
  readonly claimId: string;
  readonly claimReference: string;
  readonly claimType: string;
  readonly status: ClaimStatus;
  readonly marketCode: string;
  readonly reportedAt?: string;
  readonly lastActivityAt?: string;
  readonly exposure?: ExposureSummary;
}

export interface PagedClaims {
  readonly items: readonly ClaimListItem[];
  readonly page: number;
  readonly pageSize: number;
  readonly totalCount: number;
}

export interface ClaimDetail extends ClaimListItem {
  readonly lossDate?: string;
  readonly description?: string;
  readonly version?: number;
  readonly policyReference?: string;
  readonly claimant?: { readonly displayName?: string };
  readonly allowedTransitions?: readonly ClaimStatus[];
}

export interface ClaimDetailResponse {
  readonly claim: ClaimDetail;
  readonly etag?: string;
}

export interface ClaimQuery {
  readonly search: string;
  readonly status: string;
  readonly claimType: string;
  readonly marketCode: string;
  readonly page: number;
  readonly pageSize: number;
  readonly sort: ClaimSort;
  readonly direction: SortDirection;
}

export interface WorkbenchSummary {
  readonly totalClaims: number;
  readonly countsByStatus?: Readonly<Record<string, number>>;
  readonly exposure?: ExposureSummary;
}

export interface ClaimEvent {
  readonly eventId: string;
  readonly eventType: string;
  readonly occurredAt: string;
  readonly actorDisplay?: string;
  readonly summary?: string;
}

export interface ClaimDocument {
  readonly documentId: string;
  readonly fileName: string;
  readonly mediaType: string;
  readonly sizeBytes: number;
  readonly description?: string;
  readonly uploadedAt: string;
  readonly uploadedBy?: string;
}

export interface CreateCommunicationRequest {
  readonly repairerReference?: string;
  readonly channel: string;
  readonly direction: 'inbound' | 'outbound';
  readonly subject?: string;
  readonly summary: string;
  readonly occurredAt?: string;
}

export interface ClaimCommunication extends CreateCommunicationRequest {
  readonly communicationId: string;
  readonly recordedAt: string;
  readonly recordedBy?: string;
  readonly deliveryStatus?: string;
}

export interface Market {
  readonly code: string;
  readonly displayName: string;
  readonly currencyCode?: string;
  readonly locale?: string;
}

export interface UpdateClaimStatusRequest {
  readonly targetStatus: ClaimStatus;
  readonly reason?: string;
}

import { firstValueFrom } from 'rxjs';
import { MockClaimsDataProvider } from './mock-claims-data-provider';
import { ClaimQuery } from './claims.models';

const defaultQuery: ClaimQuery = {
  search: '',
  status: '',
  claimType: '',
  marketCode: '',
  page: 1,
  pageSize: 20,
  sort: 'lastActivityAt',
  direction: 'desc',
};

describe('MockClaimsDataProvider', () => {
  const provider = new MockClaimsDataProvider();

  it('provides clearly synthetic summary and paged claim fixtures', async () => {
    const [summary, page] = await Promise.all([
      firstValueFrom(provider.getSummary()),
      firstValueFrom(provider.searchClaims(defaultQuery)),
    ]);

    expect(summary.totalClaims).toBe(8);
    expect(page.items[0].claimReference).toMatch(/^DEMO-/);
    expect(page.items).toHaveLength(8);
  });

  it('applies status, type, market, search, sort, and page filters', async () => {
    const result = await firstValueFrom(
      provider.searchClaims({
        ...defaultQuery,
        search: 'DEMO-1004588',
        status: 'UnderReview',
        claimType: 'Property',
        marketCode: 'SAMPLE-B',
        pageSize: 1,
        sort: 'claimReference',
        direction: 'asc',
      }),
    );

    expect(result.totalCount).toBe(1);
    expect(result.items[0].claimReference).toBe('DEMO-1004588');
  });

  it('never returns successful writes in sample mode', async () => {
    await expect(
      firstValueFrom(
        provider.createCommunication('DEMO-1004588', {
          channel: 'Phone',
          direction: 'outbound',
          summary: 'Synthetic test record',
        }),
      ),
    ).rejects.toMatchObject({ status: 503, title: 'Backend unavailable' });
  });

  it('does not treat synthetic document metadata as downloadable file content', async () => {
    await expect(
      firstValueFrom(
        provider.downloadDocument('DEMO-1004588', '8ac37960-16a6-4b77-b1d7-01189c701001'),
      ),
    ).rejects.toMatchObject({
      status: 503,
      title: 'Sample document unavailable',
      detail:
        'Synthetic document content is not available. Connect the claims API to download this document.',
    });
  });
});

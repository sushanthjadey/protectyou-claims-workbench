using System.Data;
using Microsoft.EntityFrameworkCore;
using ProtectYou.Claims.Application.Claims.Communications;
using ProtectYou.Claims.Domain.Claims;

namespace ProtectYou.Claims.Infrastructure.Persistence;

/// <summary>Stores and reads communication history within the assigned-claim boundary.</summary>
internal sealed class ClaimCommunicationService(ClaimsDbContext db, TimeProvider timeProvider)
    : IClaimCommunicationService
{
    public async Task<ClaimCommunicationResponse?> CreateAsync(
        Guid claimId,
        string adjusterId,
        CreateCommunicationRequest request,
        CancellationToken cancellationToken = default
    )
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(adjusterId);
        ArgumentNullException.ThrowIfNull(request);

        await using var transaction = await db
            .Database.BeginTransactionAsync(IsolationLevel.RepeatableRead, cancellationToken)
            .ConfigureAwait(false);

        var owner = new AdjusterId(adjusterId);
        var claim = await db
            .Claims.SingleOrDefaultAsync(
                item => item.Id == new ClaimId(claimId) && item.AssignedAdjuster == owner,
                cancellationToken
            )
            .ConfigureAwait(false);

        if (claim is null)
        {
            await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
            return null;
        }

        var occurredAt = request.OccurredAt ?? timeProvider.GetUtcNow();
        if (occurredAt.Offset != TimeSpan.Zero)
        {
            occurredAt = occurredAt.ToUniversalTime();
        }
        var recordedAt = timeProvider.GetUtcNow();
        var direction = request.Direction switch
        {
            "inbound" => CommunicationDirection.Inbound,
            "outbound" => CommunicationDirection.Outbound,
            _ => throw new ArgumentOutOfRangeException(nameof(request), "Direction is invalid."),
        };
        var communication = new ClaimCommunication(
            Guid.NewGuid(),
            claim.Id,
            direction,
            request.Channel,
            occurredAt,
            null,
            request.RepairerReference,
            request.Subject,
            request.Summary,
            recordedAt,
            adjusterId
        );

        claim.AddCommunication(communication, claim.Version);
        await db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);

        return ToResponse(communication);
    }

    public async Task<IReadOnlyList<ClaimCommunicationResponse>?> ListAsync(
        Guid claimId,
        string adjusterId,
        CancellationToken cancellationToken = default
    )
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(adjusterId);
        var requestedClaimId = new ClaimId(claimId);
        var requestedAdjusterId = new AdjusterId(adjusterId);

        await using var transaction = await db
            .Database.BeginTransactionAsync(IsolationLevel.RepeatableRead, cancellationToken)
            .ConfigureAwait(false);

        var assigned = await db
            .Claims.AsNoTracking()
            .AnyAsync(
                item => item.Id == requestedClaimId && item.AssignedAdjuster == requestedAdjusterId,
                cancellationToken
            )
            .ConfigureAwait(false);

        if (!assigned)
        {
            await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
            return null;
        }

        var history = await db
            .ClaimCommunications.AsNoTracking()
            .Where(item => item.ClaimId == requestedClaimId)
            .OrderBy(item => item.OccurredAt)
            .ThenBy(item => item.Id)
            .Select(item => new ClaimCommunicationResponse(
                item.Id,
                item.RepairerReference,
                item.Channel,
                item.Direction == CommunicationDirection.Inbound ? "inbound" : "outbound",
                item.Subject,
                item.Summary,
                item.OccurredAt,
                item.RecordedAt,
                item.RecordedBy
            ))
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
        return history;
    }

    private static ClaimCommunicationResponse ToResponse(ClaimCommunication item) =>
        new(
            item.Id,
            item.RepairerReference,
            item.Channel,
            item.Direction == CommunicationDirection.Inbound ? "inbound" : "outbound",
            item.Subject,
            item.Summary,
            item.OccurredAt,
            item.RecordedAt,
            item.RecordedBy
        );
}

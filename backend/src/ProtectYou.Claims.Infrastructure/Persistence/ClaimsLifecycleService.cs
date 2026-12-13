using System.Data;
using Microsoft.EntityFrameworkCore;
using ProtectYou.Claims.Application.Claims.Lifecycle;
using ProtectYou.Claims.Application.Claims.Queries;
using ProtectYou.Claims.Domain.Claims;

namespace ProtectYou.Claims.Infrastructure.Persistence;

/// <summary>Persists claim lifecycle transitions and reads their append-only history.</summary>
internal sealed class ClaimsLifecycleService(
    ClaimsDbContext db,
    IClaimsQueryService queries
) : IClaimLifecycleService
{
    public async Task<ClaimDetailResponse?> ChangeStatusAsync(
        Guid claimId,
        string adjusterId,
        ChangeClaimStatusCommand command,
        CancellationToken cancellationToken = default
    )
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(adjusterId);
        ArgumentNullException.ThrowIfNull(command);

        var requestedClaimId = new ClaimId(claimId);
        var requestedAdjusterId = new AdjusterId(adjusterId);

        await using var transaction = await db.Database
            .BeginTransactionAsync(cancellationToken)
            .ConfigureAwait(false);

        var claim = await db.Claims
            .SingleOrDefaultAsync(
                item =>
                    item.Id == requestedClaimId
                    && item.AssignedAdjuster == requestedAdjusterId,
                cancellationToken
            )
            .ConfigureAwait(false);

        if (claim is null)
        {
            await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
            return null;
        }

        try
        {
            var statusEvent = claim.ChangeStatus(
                command.TargetStatus,
                command.ExpectedVersion,
                adjusterId,
                command.OccurredAt,
                command.CorrelationId,
                command.Reason
            );
            db.ClaimEvents.Add(statusEvent);

            // One SaveChanges call writes the versioned claim row and its new ClaimEvent.
            // The surrounding transaction prevents either write from becoming visible alone.
            await db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

            // Read the response inside the same transaction so its detail and ETag represent
            // this exact committed version, not a later concurrent transition.
            var updatedClaim = await queries
                .GetAsync(claimId, adjusterId, cancellationToken)
                .ConfigureAwait(false);

            if (updatedClaim is null)
            {
                throw new InvalidOperationException(
                    "The updated claim could not be read within its transaction."
                );
            }

            await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
            return updatedClaim;
        }
        catch (DbUpdateConcurrencyException)
        {
            await transaction.RollbackAsync(CancellationToken.None).ConfigureAwait(false);
            throw new ClaimConcurrencyConflictException(command.ExpectedVersion);
        }
    }

    public async Task<IReadOnlyList<ClaimEventResponse>?> ListEventsAsync(
        Guid claimId,
        string adjusterId,
        CancellationToken cancellationToken = default
    )
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(adjusterId);

        var requestedClaimId = new ClaimId(claimId);
        var requestedAdjusterId = new AdjusterId(adjusterId);
        await using var transaction = await db.Database
            .BeginTransactionAsync(IsolationLevel.RepeatableRead, cancellationToken)
            .ConfigureAwait(false);

        // Keep the assignment check and event read on one snapshot so a reassignment cannot
        // race the authorization check and expose history to the former adjuster.
        var isAssignedClaim = await db.Claims
            .AsNoTracking()
            .AnyAsync(
                item =>
                    item.Id == requestedClaimId
                    && item.AssignedAdjuster == requestedAdjusterId,
                cancellationToken
            )
            .ConfigureAwait(false);

        if (!isAssignedClaim)
        {
            await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
            return null;
        }

        var events = await db.ClaimEvents
            .AsNoTracking()
            .Where(item => item.ClaimId == requestedClaimId)
            .OrderBy(item => item.OccurredAt)
            .ThenBy(item => item.EventId)
            .Select(item => new ClaimEventProjection(
                item.EventId,
                item.PreviousStatus,
                item.NewStatus,
                item.ActorId,
                item.OccurredAt,
                item.Reason
            ))
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
        return events
            .Select(item => new ClaimEventResponse(
                item.EventId,
                "StatusChanged",
                item.OccurredAt,
                item.ActorId,
                BuildSummary(item.PreviousStatus, item.NewStatus, item.Reason)
            ))
            .ToArray();
    }

    private static string BuildSummary(
        ClaimStatus previousStatus,
        ClaimStatus newStatus,
        string? reason
    )
    {
        var summary = $"Status changed from {previousStatus} to {newStatus}.";
        return string.IsNullOrWhiteSpace(reason) ? summary : $"{summary} Reason: {reason}";
    }

    private sealed record ClaimEventProjection(
        Guid EventId,
        ClaimStatus PreviousStatus,
        ClaimStatus NewStatus,
        string ActorId,
        DateTimeOffset OccurredAt,
        string? Reason
    );
}

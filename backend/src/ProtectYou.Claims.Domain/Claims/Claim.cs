using ProtectYou.Claims.Domain.Exceptions;

namespace ProtectYou.Claims.Domain.Claims;

/// <summary>The aggregate root for claim identity, lifecycle and claim-owned records.</summary>
public sealed class Claim
{
    private readonly List<Guid> _claimantIds = [];
    private readonly List<ClaimEvent> _events = [];
    private readonly List<ClaimDocument> _documents = [];
    private readonly List<ClaimCommunication> _communications = [];
    private readonly List<ExposureSnapshot> _exposureSnapshots = [];

    /// <summary>Creates a reported claim with its baseline identity and loss details.</summary>
    public Claim(
        ClaimId id,
        ClaimReference reference,
        ClaimType type,
        MarketCode market,
        string lossDetails,
        DateTimeOffset reportedAt
    )
    {
        if (id.Value == Guid.Empty)
        {
            throw new ArgumentException("A claim identifier is required.", nameof(id));
        }

        ArgumentNullException.ThrowIfNull(reference);
        ArgumentNullException.ThrowIfNull(type);
        ArgumentNullException.ThrowIfNull(market);
        ArgumentException.ThrowIfNullOrWhiteSpace(lossDetails);
        RequireUtc(reportedAt, nameof(reportedAt));

        Id = id;
        Reference = reference;
        Type = type;
        Market = market;
        LossDetails = lossDetails.Trim();
        ReportedAt = reportedAt;
        Status = ClaimStatus.Reported;
    }

    /// <summary>The claim identity.</summary>
    public ClaimId Id { get; }

    /// <summary>The display reference; uniqueness is enforced at the agreed persistence scope.</summary>
    public ClaimReference Reference { get; }

    /// <summary>The claim type, kept open until its taxonomy is approved.</summary>
    public ClaimType Type { get; }

    /// <summary>The market code, kept open until the code set is approved.</summary>
    public MarketCode Market { get; }

    /// <summary>The supplied loss details.</summary>
    public string LossDetails { get; }

    /// <summary>The UTC instant when the claim was reported.</summary>
    public DateTimeOffset ReportedAt { get; }

    /// <summary>The current lifecycle status.</summary>
    public ClaimStatus Status { get; private set; }

    /// <summary>The concurrency version of this aggregate.</summary>
    public int Version { get; private set; }

    /// <summary>The currently assigned adjuster, if one has been assigned.</summary>
    public AdjusterId? AssignedAdjuster { get; private set; }

    /// <summary>The associated policy identity, when known.</summary>
    public Guid? PolicyId { get; private set; }

    /// <summary>The claimant identities currently associated with the claim.</summary>
    public IReadOnlyCollection<Guid> ClaimantIds => _claimantIds.AsReadOnly();

    /// <summary>The append-only status history created by this aggregate.</summary>
    public IReadOnlyCollection<ClaimEvent> Events => _events.AsReadOnly();

    /// <summary>The claim-owned document metadata.</summary>
    public IReadOnlyCollection<ClaimDocument> Documents => _documents.AsReadOnly();

    /// <summary>The claim-owned communication records.</summary>
    public IReadOnlyCollection<ClaimCommunication> Communications => _communications.AsReadOnly();

    /// <summary>The claim-owned exposure snapshots.</summary>
    public IReadOnlyCollection<ExposureSnapshot> ExposureSnapshots =>
        _exposureSnapshots.AsReadOnly();

    /// <summary>Assigns an adjuster, checking the caller's expected aggregate version.</summary>
    public void AssignAdjuster(AdjusterId adjusterId, int expectedVersion)
    {
        ArgumentNullException.ThrowIfNull(adjusterId);
        EnsureVersion(expectedVersion);

        AssignedAdjuster = adjusterId;
        AdvanceVersion();
    }

    /// <summary>Changes status through the approved lifecycle and records its history event.</summary>
    public ClaimEvent ChangeStatus(
        ClaimStatus requestedStatus,
        int expectedVersion,
        string actorId,
        DateTimeOffset occurredAt,
        string correlationId,
        string? reason = null
    )
    {
        EnsureVersion(expectedVersion);
        ArgumentException.ThrowIfNullOrWhiteSpace(actorId);
        ArgumentException.ThrowIfNullOrWhiteSpace(correlationId);
        RequireUtc(occurredAt, nameof(occurredAt));

        if (!IsAllowedTransition(Status, requestedStatus))
        {
            throw new InvalidClaimTransitionException(Status, requestedStatus);
        }

        if (requestedStatus == ClaimStatus.UnderReview && AssignedAdjuster is null)
        {
            throw new DomainRuleViolationException(
                "A claim must have an assigned adjuster before review."
            );
        }

        var normalizedReason = string.IsNullOrWhiteSpace(reason) ? null : reason.Trim();
        if (
            (requestedStatus is ClaimStatus.AwaitingInformation or ClaimStatus.Declined)
            && normalizedReason is null
        )
        {
            throw new DomainRuleViolationException(
                $"A reason is required when moving a claim to {requestedStatus}."
            );
        }

        if (
            Status == ClaimStatus.AwaitingInformation
            && requestedStatus == ClaimStatus.UnderReview
            && normalizedReason is null
        )
        {
            throw new DomainRuleViolationException(
                "A reason is required to record the information received."
            );
        }

        var claimEvent = new ClaimEvent(
            Guid.NewGuid(),
            Id,
            Status,
            requestedStatus,
            actorId.Trim(),
            occurredAt,
            normalizedReason,
            correlationId.Trim()
        );

        Status = requestedStatus;
        _events.Add(claimEvent);
        AdvanceVersion();

        return claimEvent;
    }

    /// <summary>Associates a claimant without imposing the unresolved claimant cardinality.</summary>
    public void AddClaimant(Guid claimantId, int expectedVersion)
    {
        if (claimantId == Guid.Empty)
        {
            throw new ArgumentException("A claimant identifier is required.", nameof(claimantId));
        }

        EnsureVersion(expectedVersion);
        if (_claimantIds.Contains(claimantId))
        {
            throw new DomainRuleViolationException(
                "The claimant is already associated with this claim."
            );
        }

        _claimantIds.Add(claimantId);
        AdvanceVersion();
    }

    /// <summary>Sets or clears the single optional policy reference.</summary>
    public void SetPolicy(Guid? policyId, int expectedVersion)
    {
        if (policyId == Guid.Empty)
        {
            throw new ArgumentException("A policy identifier cannot be empty.", nameof(policyId));
        }

        EnsureVersion(expectedVersion);
        PolicyId = policyId;
        AdvanceVersion();
    }

    /// <summary>Adds document metadata owned by this claim.</summary>
    public void AddDocument(ClaimDocument document, int expectedVersion)
    {
        ArgumentNullException.ThrowIfNull(document);
        EnsureVersion(expectedVersion);
        EnsureOwnedByClaim(document.ClaimId);
        EnsureUniqueId(_documents.Select(item => item.Id), document.Id, "document");

        _documents.Add(document);
        AdvanceVersion();
    }

    /// <summary>Adds a communication record owned by this claim.</summary>
    public void AddCommunication(ClaimCommunication communication, int expectedVersion)
    {
        ArgumentNullException.ThrowIfNull(communication);
        EnsureVersion(expectedVersion);
        EnsureOwnedByClaim(communication.ClaimId);
        EnsureUniqueId(_communications.Select(item => item.Id), communication.Id, "communication");

        _communications.Add(communication);
        AdvanceVersion();
    }

    /// <summary>Adds a time-stamped exposure snapshot owned by this claim.</summary>
    public void AddExposureSnapshot(ExposureSnapshot snapshot, int expectedVersion)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        EnsureVersion(expectedVersion);
        EnsureOwnedByClaim(snapshot.ClaimId);
        EnsureUniqueId(
            _exposureSnapshots.Select(item => item.Id),
            snapshot.Id,
            "exposure snapshot"
        );

        _exposureSnapshots.Add(snapshot);
        AdvanceVersion();
    }

    /// <summary>Validates that a timestamp is a UTC instant.</summary>
    internal static void RequireUtc(DateTimeOffset value, string parameterName)
    {
        if (value.Offset != TimeSpan.Zero)
        {
            throw new ArgumentException("The timestamp must use UTC.", parameterName);
        }
    }

    private static bool IsAllowedTransition(ClaimStatus current, ClaimStatus requested) =>
        (current, requested) switch
        {
            (ClaimStatus.Reported, ClaimStatus.UnderReview) => true,
            (ClaimStatus.UnderReview, ClaimStatus.AwaitingInformation) => true,
            (ClaimStatus.AwaitingInformation, ClaimStatus.UnderReview) => true,
            (ClaimStatus.UnderReview, ClaimStatus.Approved) => true,
            (ClaimStatus.UnderReview, ClaimStatus.Declined) => true,
            (ClaimStatus.Approved, ClaimStatus.Settled) => true,
            (ClaimStatus.Settled, ClaimStatus.Closed) => true,
            _ => false,
        };

    private void EnsureVersion(int expectedVersion)
    {
        if (expectedVersion != Version)
        {
            throw new StaleClaimVersionException(expectedVersion, Version);
        }
    }

    private void EnsureOwnedByClaim(ClaimId ownerId)
    {
        if (ownerId != Id)
        {
            throw new DomainRuleViolationException(
                "The child entity belongs to a different claim."
            );
        }
    }

    private static void EnsureUniqueId(
        IEnumerable<Guid> existingIds,
        Guid requestedId,
        string entityName
    )
    {
        if (existingIds.Contains(requestedId))
        {
            throw new DomainRuleViolationException(
                $"The {entityName} is already part of this claim."
            );
        }
    }

    private void AdvanceVersion() => Version = checked(Version + 1);
}

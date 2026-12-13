using ProtectYou.Claims.Domain.Claims;
using ProtectYou.Claims.Domain.Exceptions;
using ProtectYou.Claims.Domain.ValueObjects;

namespace ProtectYou.Claims.UnitTests;

/// <summary>Verifies claim lifecycle, ownership and value-object invariants.</summary>
public sealed class ClaimAggregateTests
{
    private static readonly DateTimeOffset UtcInstant = new(2026, 1, 2, 3, 4, 5, TimeSpan.Zero);

    /// <summary>Creates a new claim in the first approved lifecycle state.</summary>
    [Fact]
    public void Create_InitializesReportedStatusAndZeroVersion()
    {
        var claim = CreateClaim();

        Assert.Equal(ClaimStatus.Reported, claim.Status);
        Assert.Equal(0, claim.Version);
        Assert.Empty(claim.Events);
    }

    /// <summary>Allows each transition in the approved lifecycle and records its event.</summary>
    [Fact]
    public void ChangeStatus_FollowsApprovedLifecycleAndAppendsHistory()
    {
        var claim = CreateClaim();
        claim.AssignAdjuster(new AdjusterId("adjuster-1"), expectedVersion: 0);

        var first = claim.ChangeStatus(
            ClaimStatus.UnderReview,
            1,
            "actor-1",
            UtcInstant,
            "correlation-1"
        );
        var second = claim.ChangeStatus(
            ClaimStatus.AwaitingInformation,
            2,
            "actor-1",
            UtcInstant,
            "correlation-2",
            "Missing invoice"
        );
        var third = claim.ChangeStatus(
            ClaimStatus.UnderReview,
            3,
            "actor-1",
            UtcInstant,
            "correlation-3",
            "Invoice received"
        );
        var fourth = claim.ChangeStatus(
            ClaimStatus.Approved,
            4,
            "actor-1",
            UtcInstant,
            "correlation-4"
        );
        var fifth = claim.ChangeStatus(
            ClaimStatus.Settled,
            5,
            "actor-1",
            UtcInstant,
            "correlation-5"
        );
        var sixth = claim.ChangeStatus(
            ClaimStatus.Closed,
            6,
            "actor-1",
            UtcInstant,
            "correlation-6"
        );

        Assert.Equal(ClaimStatus.Closed, claim.Status);
        Assert.Equal(7, claim.Version);
        Assert.Equal(6, claim.Events.Count);
        Assert.Equal(ClaimStatus.Reported, first.PreviousStatus);
        Assert.Equal(ClaimStatus.UnderReview, first.NewStatus);
        Assert.Equal("actor-1", first.ActorId);
        Assert.Equal(UtcInstant, first.OccurredAt);
        Assert.Equal("correlation-1", first.CorrelationId);
        Assert.Equal("Missing invoice", second.Reason);
        Assert.Equal(ClaimStatus.Closed, sixth.NewStatus);
        Assert.All(claim.Events, item => Assert.Equal(claim.Id, item.ClaimId));
        Assert.Equal(new[] { first, second, third, fourth, fifth, sixth }, claim.Events);
    }

    /// <summary>Rejects a transition that skips the approved lifecycle.</summary>
    [Fact]
    public void ChangeStatus_RejectsSkippedTransitionWithoutMutation()
    {
        var claim = CreateClaim();

        Assert.Throws<InvalidClaimTransitionException>(() =>
            claim.ChangeStatus(ClaimStatus.Approved, 0, "actor-1", UtcInstant, "correlation-1")
        );

        Assert.Equal(ClaimStatus.Reported, claim.Status);
        Assert.Equal(0, claim.Version);
        Assert.Empty(claim.Events);
    }

    /// <summary>Requires an assigned adjuster before a claim enters review.</summary>
    [Fact]
    public void ChangeStatus_ToUnderReviewRequiresAssignment()
    {
        var claim = CreateClaim();

        Assert.Throws<DomainRuleViolationException>(() =>
            claim.ChangeStatus(ClaimStatus.UnderReview, 0, "actor-1", UtcInstant, "correlation-1")
        );

        Assert.Equal(ClaimStatus.Reported, claim.Status);
        Assert.Empty(claim.Events);
    }

    /// <summary>Requires missing-information and decline reasons.</summary>
    [Fact]
    public void ChangeStatus_RequiresReasonsForAwaitingInformationAndDeclined()
    {
        var claim = CreateClaim();
        claim.AssignAdjuster(new AdjusterId("adjuster-1"), 0);
        claim.ChangeStatus(ClaimStatus.UnderReview, 1, "actor-1", UtcInstant, "correlation-1");

        Assert.Throws<DomainRuleViolationException>(() =>
            claim.ChangeStatus(
                ClaimStatus.AwaitingInformation,
                2,
                "actor-1",
                UtcInstant,
                "correlation-2"
            )
        );

        claim.ChangeStatus(
            ClaimStatus.AwaitingInformation,
            2,
            "actor-1",
            UtcInstant,
            "correlation-2",
            "Evidence missing"
        );

        Assert.Throws<DomainRuleViolationException>(() =>
            claim.ChangeStatus(ClaimStatus.UnderReview, 3, "actor-1", UtcInstant, "correlation-3")
        );

        claim.ChangeStatus(
            ClaimStatus.UnderReview,
            3,
            "actor-1",
            UtcInstant,
            "correlation-3",
            "Evidence received"
        );

        Assert.Throws<DomainRuleViolationException>(() =>
            claim.ChangeStatus(ClaimStatus.Declined, 4, "actor-1", UtcInstant, "correlation-4")
        );
    }

    /// <summary>Rejects stale aggregate versions before applying a mutation.</summary>
    [Fact]
    public void AssignAdjuster_RejectsStaleExpectedVersion()
    {
        var claim = CreateClaim();
        claim.AssignAdjuster(new AdjusterId("adjuster-1"), 0);

        Assert.Throws<StaleClaimVersionException>(() =>
            claim.AssignAdjuster(new AdjusterId("adjuster-2"), 0)
        );

        Assert.Equal("adjuster-1", claim.AssignedAdjuster?.Value);
        Assert.Equal(1, claim.Version);
    }

    /// <summary>Rejects a stale expected version on a status mutation.</summary>
    [Fact]
    public void ChangeStatus_RejectsStaleExpectedVersion()
    {
        var claim = CreateClaim();
        claim.AssignAdjuster(new AdjusterId("adjuster-1"), 0);

        Assert.Throws<StaleClaimVersionException>(() =>
            claim.ChangeStatus(ClaimStatus.UnderReview, 0, "actor-1", UtcInstant, "correlation-1")
        );

        Assert.Equal(ClaimStatus.Reported, claim.Status);
        Assert.Empty(claim.Events);
    }

    /// <summary>Accepts claim-owned child records and advances the aggregate version.</summary>
    [Fact]
    public void AddOwnedRecords_AddsDocumentCommunicationAndExposureSnapshot()
    {
        var claim = CreateClaim();
        var document = new ClaimDocument(
            Guid.NewGuid(),
            claim.Id,
            "opaque-document-key",
            "estimate.pdf",
            "application/pdf",
            16,
            UtcInstant,
            "adjuster-1"
        );
        var repairerId = Guid.NewGuid();
        var communication = new ClaimCommunication(
            Guid.NewGuid(),
            claim.Id,
            CommunicationDirection.Outbound,
            "Email",
            UtcInstant,
            repairerId,
            "repairer-123",
            "Estimate",
            "Discussed repair estimate.",
            UtcInstant,
            "adjuster-1"
        );
        var currency = new CurrencyCode("USD");
        var snapshot = new ExposureSnapshot(
            Guid.NewGuid(),
            claim.Id,
            new ExposureAmounts(
                new Money(100m, currency),
                new Money(20m, currency),
                new Money(5m, currency)
            ),
            UtcInstant
        );

        claim.AddDocument(document, 0);
        claim.AddCommunication(communication, 1);
        claim.AddExposureSnapshot(snapshot, 2);

        Assert.Same(document, Assert.Single(claim.Documents));
        Assert.Same(communication, Assert.Single(claim.Communications));
        Assert.Equal(repairerId, communication.RepairerId);
        Assert.Same(snapshot, Assert.Single(claim.ExposureSnapshots));
        Assert.Equal(3, claim.Version);
    }

    /// <summary>Rejects lifecycle transitions from terminal states.</summary>
    [Fact]
    public void ChangeStatus_DeclinedAndClosedAreTerminal()
    {
        var declinedClaim = CreateClaim();
        declinedClaim.AssignAdjuster(new AdjusterId("adjuster-1"), 0);
        declinedClaim.ChangeStatus(
            ClaimStatus.UnderReview,
            1,
            "actor-1",
            UtcInstant,
            "correlation-1"
        );
        declinedClaim.ChangeStatus(
            ClaimStatus.Declined,
            2,
            "actor-1",
            UtcInstant,
            "correlation-2",
            "Not covered"
        );

        Assert.Throws<InvalidClaimTransitionException>(() =>
            declinedClaim.ChangeStatus(
                ClaimStatus.UnderReview,
                3,
                "actor-1",
                UtcInstant,
                "correlation-3"
            )
        );

        var closedClaim = CreateClaim();
        closedClaim.AssignAdjuster(new AdjusterId("adjuster-1"), 0);
        closedClaim.ChangeStatus(
            ClaimStatus.UnderReview,
            1,
            "actor-1",
            UtcInstant,
            "correlation-1"
        );
        closedClaim.ChangeStatus(ClaimStatus.Approved, 2, "actor-1", UtcInstant, "correlation-2");
        closedClaim.ChangeStatus(ClaimStatus.Settled, 3, "actor-1", UtcInstant, "correlation-3");
        closedClaim.ChangeStatus(ClaimStatus.Closed, 4, "actor-1", UtcInstant, "correlation-4");

        Assert.Throws<InvalidClaimTransitionException>(() =>
            closedClaim.ChangeStatus(
                ClaimStatus.UnderReview,
                5,
                "actor-1",
                UtcInstant,
                "correlation-5"
            )
        );
    }

    /// <summary>Rejects child records that identify a different owning claim.</summary>
    [Fact]
    public void AddDocument_RejectsForeignClaimOwnership()
    {
        var claim = CreateClaim();
        var foreignClaimId = new ClaimId(Guid.Parse("11111111-1111-1111-1111-111111111111"));
        var document = new ClaimDocument(
            Guid.NewGuid(),
            foreignClaimId,
            "opaque-key",
            "estimate.pdf",
            "application/pdf",
            0,
            UtcInstant,
            "adjuster-1"
        );

        Assert.Throws<DomainRuleViolationException>(() => claim.AddDocument(document, 0));
        Assert.Empty(claim.Documents);
        Assert.Equal(0, claim.Version);
    }

    /// <summary>Accepts a zero-byte boundary without imposing an unapproved file-size minimum.</summary>
    [Fact]
    public void ClaimDocument_AllowsZeroSizeAndRejectsNegativeSize()
    {
        var claimId = new ClaimId(Guid.Parse("22222222-2222-2222-2222-222222222222"));

        var emptyDocument = new ClaimDocument(
            Guid.NewGuid(),
            claimId,
            "opaque-key",
            "empty.txt",
            "text/plain",
            0,
            UtcInstant,
            "adjuster-1"
        );

        Assert.Equal(0, emptyDocument.SizeBytes);
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new ClaimDocument(
                Guid.NewGuid(),
                claimId,
                "opaque-key",
                "bad.txt",
                "text/plain",
                -1,
                UtcInstant,
                "adjuster-1"
            )
        );
    }

    /// <summary>Rejects communication directions outside the approved enum.</summary>
    [Fact]
    public void ClaimCommunication_RejectsUndefinedDirection()
    {
        var claimId = new ClaimId(Guid.Parse("33333333-3333-3333-3333-333333333333"));

        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new ClaimCommunication(
                Guid.NewGuid(),
                claimId,
                (CommunicationDirection)99,
                "Email",
                UtcInstant,
                null,
                null,
                null,
                "Summary",
                UtcInstant,
                "adjuster-1"
            )
        );
    }

    /// <summary>Enforces the canonical summary limit and validates recorded metadata.</summary>
    [Fact]
    public void ClaimCommunication_RejectsInvalidSummaryAndRecordingMetadata()
    {
        var claimId = new ClaimId(Guid.Parse("33333333-3333-3333-3333-333333333333"));

        Assert.Throws<ArgumentException>(() =>
            CreateCommunication(claimId, " ", UtcInstant, "adjuster-1")
        );
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            CreateCommunication(claimId, new string('x', 5001), UtcInstant, "adjuster-1")
        );
        Assert.Throws<ArgumentException>(() =>
            CreateCommunication(claimId, "A valid summary", UtcInstant, " ")
        );
    }

    private static ClaimCommunication CreateCommunication(
        ClaimId claimId,
        string summary,
        DateTimeOffset recordedAt,
        string recordedBy
    ) =>
        new(
            Guid.NewGuid(),
            claimId,
            CommunicationDirection.Inbound,
            "phone",
            UtcInstant,
            null,
            null,
            null,
            summary,
            recordedAt,
            recordedBy
        );

    /// <summary>Requires reserve, paid and recovery amounts in one currency.</summary>
    [Fact]
    public void ExposureAmounts_RejectsMixedCurrencies()
    {
        var usd = new CurrencyCode("USD");
        var eur = new CurrencyCode("EUR");

        Assert.Throws<ArgumentException>(() =>
            new ExposureAmounts(new Money(100m, usd), new Money(20m, usd), new Money(5m, eur))
        );
    }

    /// <summary>Does not impose a claimant minimum while its cardinality remains open.</summary>
    [Fact]
    public void AddClaimant_AllowsMultipleAssociationsWithoutEnforcingOpenCardinality()
    {
        var claim = CreateClaim();
        claim.AddClaimant(Guid.NewGuid(), 0);
        claim.AddClaimant(Guid.NewGuid(), 1);

        Assert.Equal(2, claim.ClaimantIds.Count);
        Assert.Equal(2, claim.Version);
    }

    /// <summary>Rejects a duplicate claimant association without changing aggregate state.</summary>
    [Fact]
    public void AddClaimant_RejectsDuplicateAssociation()
    {
        var claim = CreateClaim();
        var claimantId = Guid.NewGuid();
        claim.AddClaimant(claimantId, 0);

        Assert.Throws<DomainRuleViolationException>(() => claim.AddClaimant(claimantId, 1));

        Assert.Equal(new[] { claimantId }, claim.ClaimantIds);
        Assert.Equal(1, claim.Version);
    }

    /// <summary>Sets and clears the optional policy association as aggregate mutations.</summary>
    [Fact]
    public void SetPolicy_AssignsAndClearsPolicyReference()
    {
        var claim = CreateClaim();
        var policyId = Guid.NewGuid();

        claim.SetPolicy(policyId, 0);
        Assert.Equal(policyId, claim.PolicyId);
        Assert.Equal(1, claim.Version);

        claim.SetPolicy(null, 1);
        Assert.Null(claim.PolicyId);
        Assert.Equal(2, claim.Version);
    }

    /// <summary>Rejects an empty claim reference.</summary>
    [Fact]
    public void ClaimReference_RejectsWhitespace()
    {
        Assert.Throws<ArgumentException>(() => new ClaimReference("  "));
    }

    /// <summary>Creates related domain entities with explicit identities.</summary>
    [Fact]
    public void ClaimantPolicyAndRepairer_RequireIdentityAndDisplayValues()
    {
        var claimant = new Claimant(Guid.NewGuid(), "Claimant");
        var policy = new Policy(Guid.NewGuid(), "POL-1");
        var repairer = new Repairer(Guid.NewGuid(), "Repairer");

        Assert.Equal("Claimant", claimant.DisplayName);
        Assert.Equal("POL-1", policy.PolicyNumber);
        Assert.Equal("Repairer", repairer.DisplayName);
        Assert.Throws<ArgumentException>(() => new Claimant(Guid.Empty, "Claimant"));
        Assert.Throws<ArgumentException>(() => new Policy(Guid.NewGuid(), " "));
        Assert.Throws<ArgumentException>(() => new Repairer(Guid.Empty, "Repairer"));
    }

    /// <summary>Rejects local-offset timestamps at UTC audit boundaries.</summary>
    [Fact]
    public void Claim_RejectsNonUtcReportedAt()
    {
        var localOffset = new DateTimeOffset(2026, 1, 2, 8, 34, 5, TimeSpan.FromHours(5.5));

        Assert.Throws<ArgumentException>(() =>
            new Claim(
                ClaimId.New(),
                new ClaimReference("CLM-1"),
                new ClaimType("Motor"),
                new MarketCode("MARKET-A"),
                "Vehicle damage",
                localOffset
            )
        );
    }

    private static Claim CreateClaim() =>
        new(
            ClaimId.New(),
            new ClaimReference("CLM-1"),
            new ClaimType("Motor"),
            new MarketCode("MARKET-A"),
            "Vehicle damage",
            UtcInstant
        );
}

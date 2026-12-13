using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using ProtectYou.Claims.Domain.Claims;

namespace ProtectYou.Claims.Infrastructure.Persistence;

/// <summary>Maps the domain claim identifier value object to PostgreSQL UUID.</summary>
internal sealed class ClaimIdConverter()
    : ValueConverter<ClaimId, Guid>(claimId => claimId.Value, value => new ClaimId(value));

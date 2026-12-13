using ProtectYou.Claims.Domain.Claims;
using ProtectYou.Claims.Domain.ValueObjects;

namespace ProtectYou.Claims.UnitTests;

/// <summary>
/// Verifies currency and money invariants without introducing accounting formulas.
/// </summary>
public sealed class FinancialValueObjectTests
{
    private static readonly CurrencyCode Usd = new("USD");

    /// <summary>Accepts a currency label with exactly three uppercase ASCII letters.</summary>
    [Theory]
    [InlineData("USD")]
    [InlineData("GBP")]
    [InlineData("XXX")]
    public void CurrencyCode_AcceptsThreeUppercaseAsciiLetters(string value)
    {
        var currency = new CurrencyCode(value);

        Assert.Equal(value, currency.Value);
    }

    /// <summary>Rejects currency labels that do not match the canonical API pattern.</summary>
    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("US")]
    [InlineData("USDD")]
    [InlineData("usd")]
    [InlineData("UsD")]
    [InlineData("U1D")]
    [InlineData("U-D")]
    [InlineData("€UR")]
    [InlineData(" USD ")]
    public void CurrencyCode_RejectsValuesOutsideCanonicalApiPattern(string value)
    {
        Assert.Throws<ArgumentException>(() => new CurrencyCode(value));
    }

    /// <summary>Preserves the exact decimal amount and its explicit currency.</summary>
    [Fact]
    public void Money_PreservesExactDecimalAmountAndCurrency()
    {
        const decimal amount = 123456789012345.12345678m;

        var money = new Money(amount, Usd);

        Assert.Equal(amount, money.Amount);
        Assert.Equal("USD", money.Currency.Value);
    }

    /// <summary>Accepts positive and negative values at the persisted numeric boundary.</summary>
    [Fact]
    public void Money_AcceptsNumeric28Scale8Boundary()
    {
        const decimal maximum = 99999999999999999999.99999999m;

        Assert.Equal(maximum, new Money(maximum, Usd).Amount);
        Assert.Equal(-maximum, new Money(-maximum, Usd).Amount);
    }

    /// <summary>Rejects amounts outside the persisted numeric precision.</summary>
    [Fact]
    public void Money_RejectsAmountsOutsideNumeric28Scale8Capacity()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new Money(100000000000000000000m, Usd));
        Assert.Throws<ArgumentOutOfRangeException>(() => new Money(-100000000000000000000m, Usd));
    }

    /// <summary>Rejects fractional precision that would require database rounding.</summary>
    [Fact]
    public void Money_RejectsFractionalPrecisionThatWouldRequireDatabaseRounding()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new Money(1.123456789m, Usd));
    }

    /// <summary>Does not impose currency minor-unit or sign conventions.</summary>
    [Fact]
    public void Money_DoesNotApplyCurrencyMinorUnitOrSignRules()
    {
        var fractional = new Money(1.001m, Usd);
        var negative = new Money(-2.12345678m, Usd);
        var zero = new Money(0m, Usd);

        Assert.Equal(1.001m, fractional.Amount);
        Assert.Equal(-2.12345678m, negative.Amount);
        Assert.Equal(0m, zero.Amount);
    }

    /// <summary>Accepts extra decimal scale when the additional digits are trailing zeros.</summary>
    [Fact]
    public void Money_AllowsExcessScaleWhenExtraDigitsAreOnlyTrailingZeros()
    {
        var money = new Money(1.230000000m, Usd);

        Assert.Equal(1.230000000m, money.Amount);
    }

    /// <summary>Rejects exposure measures that use different currencies.</summary>
    [Fact]
    public void ExposureAmounts_RejectsMixedCurrencies()
    {
        var eur = new CurrencyCode("EUR");

        Assert.Throws<ArgumentException>(() =>
            new ExposureAmounts(new Money(100m, Usd), new Money(20m, Usd), new Money(5m, eur))
        );
    }

    /// <summary>Requires an exposure snapshot timestamp to be UTC.</summary>
    [Fact]
    public void ExposureSnapshot_RequiresUtcAsOfTimestamp()
    {
        var claimId = ClaimId.New();
        var amounts = new ExposureAmounts(
            new Money(100m, Usd),
            new Money(20m, Usd),
            new Money(5m, Usd)
        );

        Assert.Throws<ArgumentException>(() =>
            new ExposureSnapshot(
                Guid.NewGuid(),
                claimId,
                amounts,
                new DateTimeOffset(2026, 12, 13, 10, 0, 0, TimeSpan.FromHours(1))
            )
        );
    }

    /// <summary>Preserves independent exposure measures without calculating outstanding amount.</summary>
    [Fact]
    public void ExposureAmounts_PreservesMeasuresWithoutCalculatingOutstandingAmount()
    {
        var amounts = new ExposureAmounts(
            new Money(100.12345678m, Usd),
            new Money(20.00000001m, Usd),
            new Money(5.00000002m, Usd)
        );

        Assert.Equal(100.12345678m, amounts.Reserve.Amount);
        Assert.Equal(20.00000001m, amounts.Paid.Amount);
        Assert.Equal(5.00000002m, amounts.Recovery.Amount);
        Assert.Equal(amounts.Reserve.Currency, amounts.Paid.Currency);
        Assert.Equal(amounts.Reserve.Currency, amounts.Recovery.Currency);
    }
}

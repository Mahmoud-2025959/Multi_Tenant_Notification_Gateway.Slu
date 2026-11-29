using NotificationGateway.Domain.Common;

namespace NotificationGateway.Domain.Providers;

/// <summary>
/// Price per billable unit (one e-mail, one SMS segment, one WhatsApp message, one push, one voice call).
/// A price always comes with its ISO-4217 currency, and is never negative.
/// </summary>
public static class Pricing
{
    public static (decimal? Cost, string? Currency) Normalize(decimal? costPerUnit, string? currency)
    {
        if (costPerUnit is null)
        {
            if (!string.IsNullOrWhiteSpace(currency))
                throw new DomainException(DomainMessages.Pricing.CostRequired);
            return (null, null);
        }

        if (costPerUnit < 0) throw new DomainException(DomainMessages.Pricing.Negative);
        if (decimal.Round(costPerUnit.Value, 6) != costPerUnit.Value)
            throw new DomainException(DomainMessages.Pricing.Precision);
        if (string.IsNullOrWhiteSpace(currency))
            throw new DomainException(DomainMessages.Pricing.CurrencyRequired);

        var code = currency.Trim().ToUpperInvariant();
        if (code.Length != 3 || !code.All(char.IsAsciiLetterUpper))
            throw new DomainException(DomainMessages.Pricing.CurrencyInvalid);
        return (costPerUnit, code);
    }
}

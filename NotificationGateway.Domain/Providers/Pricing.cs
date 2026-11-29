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
                throw new DomainException("pricing.cost_required", "A currency was given without a cost per message.");
            return (null, null);
        }

        if (costPerUnit < 0) throw new DomainException("pricing.negative", "Cost per message cannot be negative.");
        if (decimal.Round(costPerUnit.Value, 6) != costPerUnit.Value)
            throw new DomainException("pricing.precision", "Cost per message supports at most 6 decimal places.");
        if (string.IsNullOrWhiteSpace(currency))
            throw new DomainException("pricing.currency_required", "Currency is required when a cost is set (e.g. EGP, USD).");

        var code = currency.Trim().ToUpperInvariant();
        if (code.Length != 3 || !code.All(char.IsAsciiLetterUpper))
            throw new DomainException("pricing.currency_invalid", "Currency must be a 3-letter ISO 4217 code (e.g. EGP, USD).");
        return (costPerUnit, code);
    }
}

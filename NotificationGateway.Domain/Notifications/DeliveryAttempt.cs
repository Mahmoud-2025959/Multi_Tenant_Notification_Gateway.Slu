using NotificationGateway.Domain.Common;
using NotificationGateway.Domain.Enums;

namespace NotificationGateway.Domain.Notifications;

/// <summary>
/// Immutable history of every provider call (append-only). Outcome == null means the call was in flight
/// when the row was written; it is completed after the provider returns.
/// </summary>
public sealed class DeliveryAttempt : Entity, ITenantOwned
{
    private DeliveryAttempt() { }

    public DeliveryAttempt(Guid tenantId, Guid deliveryId, int attemptNumber, Guid providerConfigurationId, string providerKey, DateTimeOffset startedAt)
    {
        TenantId = tenantId;
        DeliveryId = deliveryId;
        AttemptNumber = attemptNumber;
        ProviderConfigurationId = providerConfigurationId;
        ProviderKey = providerKey;
        StartedAt = startedAt;
    }

    public Guid TenantId { get; private set; }
    public Guid DeliveryId { get; private set; }
    public int AttemptNumber { get; private set; }
    public Guid ProviderConfigurationId { get; private set; }
    public string ProviderKey { get; private set; } = default!;
    public AttemptOutcome? Outcome { get; private set; }
    public string? ProviderMessageId { get; private set; }
    public string? ErrorCode { get; private set; }
    public string? ErrorMessage { get; private set; }
    public int? HttpStatus { get; private set; }
    public DateTimeOffset StartedAt { get; private set; }
    public DateTimeOffset? CompletedAt { get; private set; }
    public long? DurationMs { get; private set; }

    // ---- cost snapshot, taken when the provider accepted (or may have accepted) the message
    /// <summary>Billable units: SMS segments, otherwise 1 per message.</summary>
    public int? BillableUnits { get; private set; }
    /// <summary>Price per unit at the time of the call (configuration price, else catalog list price).</summary>
    public decimal? UnitCost { get; private set; }
    /// <summary>BillableUnits x UnitCost. Null when no price was configured at the time.</summary>
    public decimal? Cost { get; private set; }
    public string? CostCurrency { get; private set; }

    /// <summary>
    /// Records what this call cost at today's price. Prices are frozen per attempt, so changing the catalog price later
    /// does not change past reports.
    /// </summary>
    public void RecordCost(int billableUnits, decimal? unitCost, string? currency)
    {
        if (billableUnits < 0) throw new DomainException("attempt.units", "Billable units cannot be negative.");
        BillableUnits = billableUnits;
        UnitCost = unitCost;
        CostCurrency = unitCost is null ? null : currency;
        Cost = unitCost is null ? null : decimal.Round(unitCost.Value * billableUnits, 6);
    }

    public void Complete(AttemptOutcome outcome, string? providerMessageId, string? errorCode, string? errorMessage, int? httpStatus, DateTimeOffset completedAt)
    {
        if (Outcome is not null) throw new DomainException("attempt.already_completed", "Attempt already completed.");
        Outcome = outcome;
        ProviderMessageId = providerMessageId;
        ErrorCode = errorCode;
        ErrorMessage = errorMessage is { Length: > 1000 } ? errorMessage[..1000] : errorMessage;
        HttpStatus = httpStatus;
        CompletedAt = completedAt;
        DurationMs = (long)(completedAt - StartedAt).TotalMilliseconds;
    }
}

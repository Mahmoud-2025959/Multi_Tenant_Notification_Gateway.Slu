using System.Text.Json;
using NotificationGateway.Domain.Enums;

namespace NotificationGateway.Application.Notifications;

public sealed record DeliveryAttemptDto(
    int AttemptNumber, string ProviderKey, Guid ProviderConfigurationId, AttemptOutcome? Outcome, string? ProviderMessageId,
    string? ErrorCode, string? ErrorMessage, int? HttpStatus, DateTimeOffset StartedAt, long? DurationMs,
    int? BillableUnits = null, decimal? Cost = null, string? CostCurrency = null);

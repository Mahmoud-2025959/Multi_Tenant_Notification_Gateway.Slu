using System.Security.Cryptography;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using NotificationGateway.Application.Common;

namespace NotificationGateway.Application.Webhooks;

public sealed record ProviderReceipt(string EventId, string ProviderMessageId, ReceiptStatus Status, string? Reason, DateTimeOffset? OccurredAt);

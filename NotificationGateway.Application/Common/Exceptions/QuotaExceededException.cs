using NotificationGateway.Domain.Common;

namespace NotificationGateway.Application.Common;

/// <summary>429: tenant quota exhausted and the tenant policy is Reject.</summary>
public sealed class QuotaExceededException(CatalogMessage message, params object?[] arguments) : CatalogExceptionBase(message, arguments);

using NotificationGateway.Domain.Common;

namespace NotificationGateway.Application.Common;

/// <summary>409: e.g. same idempotency key reused with a different payload.</summary>
public sealed class ConflictException(CatalogMessage message, params object?[] arguments) : CatalogExceptionBase(message, arguments);

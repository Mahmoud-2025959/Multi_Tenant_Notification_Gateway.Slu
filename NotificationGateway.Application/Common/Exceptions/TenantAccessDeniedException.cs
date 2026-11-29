using NotificationGateway.Domain.Common;

namespace NotificationGateway.Application.Common;

/// <summary>403: the caller tried to act on another tenant's resource or has no tenant.</summary>
public sealed class TenantAccessDeniedException(CatalogMessage message, params object?[] arguments) : CatalogExceptionBase(message, arguments);

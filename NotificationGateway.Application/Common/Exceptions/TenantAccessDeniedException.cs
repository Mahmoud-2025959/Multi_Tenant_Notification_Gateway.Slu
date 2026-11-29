namespace NotificationGateway.Application.Common;

/// <summary>403: the caller tried to act on another tenant's resource or has no tenant.</summary>
public sealed class TenantAccessDeniedException(string message) : Exception(message);

namespace NotificationGateway.Application.Common;

/// <summary>429: tenant quota exhausted and the tenant policy is Reject.</summary>
public sealed class QuotaExceededException(string message) : Exception(message);

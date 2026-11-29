namespace NotificationGateway.Application.Common;

/// <summary>409: e.g. same idempotency key reused with a different payload.</summary>
public sealed class ConflictException(string code, string message) : Exception(message)
{
    public string Code { get; } = code;
}

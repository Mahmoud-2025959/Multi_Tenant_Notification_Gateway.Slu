namespace NotificationGateway.Application.Common;

/// <summary>401: provider callback whose signature could not be verified.</summary>
public sealed class WebhookSignatureException(string message) : Exception(message);

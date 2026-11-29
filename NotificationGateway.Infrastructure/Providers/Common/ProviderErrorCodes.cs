namespace NotificationGateway.Infrastructure.Providers;

/// <summary>Error codes stored on delivery attempts whose text comes from the provider or the exception.</summary>
public static class ProviderErrorCodes
{
    public const string RateLimited = "rate_limited";
    public const string ProviderUnavailable = "provider_unavailable";
    public const string AuthFailed = "auth_failed";
    public const string Rejected = "rejected";
    public const string UnexpectedStatus = "unexpected_status";
    public const string ConnectFailed = "connect_failed";
    public const string ConnectionLost = "connection_lost";
    public const string RecipientRejected = "recipient_rejected";
    public const string SmtpPermanent = "smtp_permanent";
    public const string SmtpTemporary = "smtp_temporary";
    public const string SmtpError = "smtp_error";
    public const string SignalRError = "signalr_error";
    public const string NotSubscribed = "not_subscribed";

    /// <summary>Prefix of Twilio-specific recipient errors ("twilio_21211").</summary>
    public const string TwilioPrefix = "twilio_";
}

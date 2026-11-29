using NotificationGateway.Domain.Common;

namespace NotificationGateway.Infrastructure;

/// <summary>Startup, cryptography and transport messages of the infrastructure layer (operators read them in logs).</summary>
public static class InfrastructureMessages
{
    public static readonly CatalogMessage ActiveKeyMissing = new("secrets.active_key", "SecretProtection:ActiveKeyId must reference a configured key.");

    /// <summary>{0} = key id.</summary>
    public static readonly CatalogMessage KeyLength = new("secrets.key_length", "Secret key '{0}' must be 32 bytes (AES-256).");

    /// <summary>{0} = key id.</summary>
    public static readonly CatalogMessage UnknownKey = new("secrets.unknown_key", "Unknown secret key id '{0}'.");

    public static readonly CatalogMessage EnvelopeTooShort = new("secrets.too_short", "Secret envelope is too short.");
    public static readonly CatalogMessage EnvelopeFormat = new("secrets.format", "Unsupported secret envelope format.");

    /// <summary>{0} = host.</summary>
    public static readonly CatalogMessage BlockedConnection = new("ssrf.blocked", "Blocked outbound connection to '{0}' (private or reserved address).");

    public static readonly CatalogMessage BrokerUnavailable = new("outbox.broker_unavailable", "Broker unavailable.");
}

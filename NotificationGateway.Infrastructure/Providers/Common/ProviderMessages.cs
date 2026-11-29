using NotificationGateway.Domain.Common;

namespace NotificationGateway.Infrastructure.Providers;

/// <summary>Outcome and validation messages of the provider adapters (code = the error code stored on the attempt).</summary>
public static class ProviderMessages
{
    public static readonly CatalogMessage NoSender = new("no_sender", "No From address configured.");
    public static readonly CatalogMessage InvalidEmail = new("invalid_address", "Invalid e-mail address.");
    public static readonly CatalogMessage NoEmail = new("no_address", "Missing e-mail address.");
    public static readonly CatalogMessage NoPhone = new("no_phone", "Recipient has no phone number.");
    public static readonly CatalogMessage InvalidPhone = new("invalid_phone", "Phone number must be in E.164 format (e.g. +201001234567).");
    public static readonly CatalogMessage NoDevice = new("no_device", "Recipient has no device token.");

    /// <summary>{0} = channel.</summary>
    public static readonly CatalogMessage NoUser = new("no_user", "{0} notifications need a recipient userId.");

    public static readonly CatalogMessage InAppStoreFailed = new("db_error", "Could not store the in-app notification.");
    public static readonly CatalogMessage NoWhatsAppTemplate = new("no_template", "No WhatsApp template name (template subject or 'templateName' setting).");
    public static readonly CatalogMessage MetaTokenInvalid = new("meta_token_invalid", "Access token expired or invalid.");

    /// <summary>{0} = call number, {1} = calls configured to fail.</summary>
    public static readonly CatalogMessage FakeTransientCall = new("fake_transient", "Fake transient failure {0}/{1}.");
    public static readonly CatalogMessage FakeUnavailable = new("fake_transient", "Fake provider unavailable.");
    public static readonly CatalogMessage FakeAuth = new("fake_auth", "Fake provider rejected credentials.");
    public static readonly CatalogMessage FakeRejected = new("fake_invalid_recipient", "Fake provider rejected the recipient.");
    public static readonly CatalogMessage FakeTimeout = new("fake_timeout", "Fake provider timed out after the request was sent.");
}

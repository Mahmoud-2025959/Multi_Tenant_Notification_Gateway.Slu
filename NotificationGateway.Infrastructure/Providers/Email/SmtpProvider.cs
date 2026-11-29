using System.Globalization;
using System.Net.Sockets;
using System.Text.Json;
using MailKit;
using MailKit.Net.Smtp;
using MailKit.Security;
using MimeKit;
using NotificationGateway.Application.Common;
using NotificationGateway.Application.Providers;
using NotificationGateway.Domain.Enums;

namespace NotificationGateway.Infrastructure.Providers;

/// <summary>
/// SMTP via MailKit. Settings: host, port, security ("none" | "starttls" | "ssl"), from (or SenderIdentity).
/// Secrets (optional): username, password.
/// Classification: failure BEFORE the DATA command → safe to fail over; connection lost AFTER it → Uncertain.
/// </summary>
public sealed class SmtpProvider : ProviderBase
{
    public const string Key = "smtp";
    public const string DisplayName = "SMTP";
    public const int DefaultPort = 25;

    /// <summary>Values of the "security" setting.</summary>
    public static class SecurityModes
    {
        public const string None = "none";
        public const string StartTls = "starttls";
        public const string Ssl = "ssl";
        public static readonly string[] All = { None, StartTls, Ssl };
    }

    /// <summary>Header that ties a sent e-mail back to its delivery.</summary>
    public const string DeliveryHeader = "X-Notification-Delivery";
    private const string MessageIdFormat = "{0}@notification-gateway";

    public override string ProviderName => Key;
    public override NotificationChannel Channel => NotificationChannel.Email;
    public override ProviderDescriptor Descriptor { get; } = new(DisplayName,
        ProviderCapabilities.SenderIdentity, new[] { ProviderSettingNames.Host, ProviderSettingNames.Port }, Array.Empty<string>());

    protected override IEnumerable<ValidationError> ValidateMore(JsonElement settings, IReadOnlyDictionary<string, string> secrets)
    {
        if (settings.TryGetProperty(ProviderSettingNames.Port, out var port) && !int.TryParse(port.ToString(), out _))
            yield return Invalid(AppMessages.Providers.SettingMustBeNumber, ProviderSettingNames.Port);
        if (settings.TryGetProperty(ProviderSettingNames.Security, out var security) && security.ToString() is { Length: > 0 } mode &&
            !SecurityModes.All.Contains(mode))
            yield return Invalid(AppMessages.Providers.SettingAllowedValues, ProviderSettingNames.Security, string.Join(MessageFormatting.ListSeparator, SecurityModes.All));
        if (secrets.ContainsKey(ProviderSecretNames.Username) != secrets.ContainsKey(ProviderSecretNames.Password))
            yield return Invalid(AppMessages.Providers.SecretsTogether, ProviderSecretNames.Username, ProviderSecretNames.Password);
    }

    public override async Task<NotificationResult> SendAsync(NotificationMessage message, CancellationToken ct)
    {
        var cfg = message.Configuration;
        var from = cfg.SenderIdentity ?? cfg.Setting(ProviderSettingNames.From);
        if (string.IsNullOrWhiteSpace(from)) return NotificationResult.ProviderFailure(ProviderMessages.NoSender);
        if (string.IsNullOrWhiteSpace(message.Address) || !MailboxAddress.TryParse(message.Address, out var to))
            return NotificationResult.RecipientRejected(ProviderMessages.InvalidEmail);

        var mime = new MimeMessage();
        mime.From.Add(MailboxAddress.Parse(from));
        mime.To.Add(to);
        mime.Subject = message.Subject ?? string.Empty;
        mime.MessageId = string.Format(MessageIdFormat, message.IdempotencyKey);
        mime.Headers.Add(DeliveryHeader, message.DeliveryId.ToString());
        mime.Body = new BodyBuilder { HtmlBody = message.Body }.ToMessageBody();

        var security = cfg.Setting(ProviderSettingNames.Security) switch
        {
            SecurityModes.Ssl => SecureSocketOptions.SslOnConnect,
            SecurityModes.StartTls => SecureSocketOptions.StartTls,
            SecurityModes.None => SecureSocketOptions.None,
            _ => SecureSocketOptions.Auto
        };
        var port = int.TryParse(cfg.Setting(ProviderSettingNames.Port), NumberStyles.Integer, CultureInfo.InvariantCulture, out var p) ? p : DefaultPort;

        var dataStarted = false;
        using var client = new SmtpClient();
        try
        {
            await client.ConnectAsync(cfg.Setting(ProviderSettingNames.Host)!, port, security, ct);
            if (cfg.Secret(ProviderSecretNames.Username) is { } user)
                await client.AuthenticateAsync(user, cfg.Secret(ProviderSecretNames.Password) ?? string.Empty, ct);

            dataStarted = true;
            await client.SendAsync(mime, ct);
            await client.DisconnectAsync(true, CancellationToken.None);
            return NotificationResult.Accepted(mime.MessageId);
        }
        catch (OperationCanceledException) { throw; }
        catch (AuthenticationException ex) { return NotificationResult.ProviderFailure(ProviderErrorCodes.AuthFailed, ex.Message); }
        catch (SmtpCommandException ex) when (ex.ErrorCode is SmtpErrorCode.RecipientNotAccepted)
        {
            return NotificationResult.RecipientRejected(ProviderErrorCodes.RecipientRejected, ex.Message, (int)ex.StatusCode);
        }
        catch (SmtpCommandException ex) when ((int)ex.StatusCode >= 500)
        {
            return NotificationResult.ProviderFailure(ProviderErrorCodes.SmtpPermanent, ex.Message, (int)ex.StatusCode);
        }
        catch (SmtpCommandException ex) { return NotificationResult.Transient(ProviderErrorCodes.SmtpTemporary, ex.Message, (int)ex.StatusCode); }
        catch (Exception ex) when (ex is SocketException or SslHandshakeException && !dataStarted)
        {
            return NotificationResult.Transient(ProviderErrorCodes.ConnectFailed, ex.Message);
        }
        catch (Exception ex) when (dataStarted && ex is IOException or ServiceNotConnectedException or SmtpProtocolException)
        {
            return NotificationResult.Uncertain(ProviderErrorCodes.ConnectionLost, ex.Message);
        }
        catch (Exception ex) when (!dataStarted)
        {
            return NotificationResult.Transient(ProviderErrorCodes.SmtpError, ex.Message);
        }
    }
}

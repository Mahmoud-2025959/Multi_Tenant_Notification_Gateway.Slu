using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Options;

namespace NotificationGateway.Infrastructure.Security;

/// <summary>
/// Master keys come from configuration (environment variables / Docker secrets / Azure Key Vault in production),
/// never from the database and never from source control.
///
///   "SecretProtection": {
///     "ActiveKeyId": "k2",
///     "Keys": { "k1": "&lt;base64 32 bytes&gt;", "k2": "&lt;base64 32 bytes&gt;" }
///   }
/// </summary>
public sealed class SecretProtectionOptions
{
    public const string SectionName = "SecretProtection";
    public string ActiveKeyId { get; set; } = string.Empty;
    public Dictionary<string, string> Keys { get; set; } = new();
}

using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Multi_Tenant_Notification_Gateway.Localization;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;

namespace Multi_Tenant_Notification_Gateway.Auth;

public sealed class JwtOptions
{
    public const string SectionName = "Jwt";

    /// <summary>HMAC-SHA256 needs at least 256 bits of key.</summary>
    public const int MinSigningKeyLength = 32;
    public const string DefaultIssuer = "attendance-system";
    public const string DefaultAudience = "notification-gateway";

    /// <summary>Must match the issuer of the Attendance System's tokens.</summary>
    public string Issuer { get; set; } = DefaultIssuer;
    public string Audience { get; set; } = DefaultAudience;

    /// <summary>Symmetric key shared with the token issuer (≥ 32 chars). In production comes from a secret store.</summary>
    public string SigningKey { get; set; } = string.Empty;

    /// <summary>Exposes POST /api/dev/token. Never enable outside Development.</summary>
    public bool EnableDevTokens { get; set; }
}

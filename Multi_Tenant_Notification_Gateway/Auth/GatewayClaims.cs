using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Multi_Tenant_Notification_Gateway.Localization;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;

namespace Multi_Tenant_Notification_Gateway.Auth;

/// <summary>Claim + role names agreed with the token issuer.</summary>
public static class GatewayClaims
{
    public const string TenantId = "tenant_id";
    public const string Subject = "sub";
    public const string Role = "role";
}

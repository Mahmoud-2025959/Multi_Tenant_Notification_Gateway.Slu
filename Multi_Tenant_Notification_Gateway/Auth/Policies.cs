using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Multi_Tenant_Notification_Gateway.Localization;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;

namespace Multi_Tenant_Notification_Gateway.Auth;

public static class Policies
{
    public const string SystemAdmin = "SystemAdmin";
    public const string TenantAdmin = "TenantAdmin";
    public const string Sender = "Sender";
    public const string TenantMember = "TenantMember";
}

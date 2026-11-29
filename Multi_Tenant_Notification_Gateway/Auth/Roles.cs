using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Multi_Tenant_Notification_Gateway.Localization;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;

namespace Multi_Tenant_Notification_Gateway.Auth;

public static class Roles
{
    /// <summary>Platform operator: tenants, shared providers/templates, provider catalog.</summary>
    public const string SystemAdmin = "SystemAdmin";
    /// <summary>Tenant administrator: the tenant's channels, providers, templates, routing, quotas, reports.</summary>
    public const string TenantAdmin = "TenantAdmin";
    /// <summary>A business module (e.g. the Attendance System backend) that sends notifications.</summary>
    public const string Service = "Service";
    /// <summary>End user: own inbox and preferences.</summary>
    public const string TenantUser = "TenantUser";
}

using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Multi_Tenant_Notification_Gateway.Localization;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;

namespace Multi_Tenant_Notification_Gateway.Auth;

public static class AuthSetup
{
    public static IServiceCollection AddGatewayAuth(this IServiceCollection services, IConfiguration configuration)
    {
        var jwt = configuration.GetSection(JwtOptions.SectionName).Get<JwtOptions>() ?? new JwtOptions();
        if (jwt.SigningKey.Length < 32)
            throw new InvalidOperationException("Jwt:SigningKey must be configured (at least 32 characters).");
        services.AddSingleton(jwt);

        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(o =>
            {
                o.MapInboundClaims = false;   // keep "sub", "role", "tenant_id" exactly as issued
                o.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidIssuer = jwt.Issuer,
                    ValidateAudience = true,
                    ValidAudience = jwt.Audience,
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.SigningKey)),
                    ValidateLifetime = true,
                    ClockSkew = TimeSpan.FromSeconds(30),
                    NameClaimType = GatewayClaims.Subject,
                    RoleClaimType = GatewayClaims.Role
                };
                o.Events = new JwtBearerEvents
                {
                    // Browsers cannot set headers on WebSockets (SignalR) or EventSource (SSE): the token comes as ?access_token=.
                    // Accepted on those two paths only, so tokens do not end up in URLs (and logs) anywhere else.
                    OnMessageReceived = ctx =>
                    {
                        var token = ctx.Request.Query["access_token"];
                        var path = ctx.HttpContext.Request.Path;
                        if (!string.IsNullOrEmpty(token) && (path.StartsWithSegments("/hubs") || path.StartsWithSegments("/api/me/notifications/stream")))
                            ctx.Token = token;
                        return Task.CompletedTask;
                    },

                    // 401 / 403 with a ProblemDetails body in the request language instead of an empty response.
                    OnChallenge = async ctx =>
                    {
                        ctx.HandleResponse();
                        if (ctx.Response.HasStarted) return;
                        ctx.Response.StatusCode = StatusCodes.Status401Unauthorized;
                        ctx.Response.Headers.WWWAuthenticate = ctx.AuthenticateFailure is null ? "Bearer" : "Bearer error=\"invalid_token\"";
                        await ctx.Response.WriteAsJsonAsync(new ProblemDetails
                        {
                            Status = 401,
                            Title = ApiMessages.Title("Unauthorized"),
                            Detail = ApiMessages.Translate("Authentication is required.")
                        }, (JsonSerializerOptions?)null, "application/problem+json");
                    },
                    OnForbidden = async ctx =>
                    {
                        if (ctx.Response.HasStarted) return;
                        ctx.Response.StatusCode = StatusCodes.Status403Forbidden;
                        await ctx.Response.WriteAsJsonAsync(new ProblemDetails
                        {
                            Status = 403,
                            Title = ApiMessages.Title("Forbidden"),
                            Detail = ApiMessages.Translate("Your role does not allow this action.")
                        }, (JsonSerializerOptions?)null, "application/problem+json");
                    }
                };
            });

        services.AddAuthorization(o =>
        {
            o.AddPolicy(Policies.SystemAdmin, p => p.RequireRole(Roles.SystemAdmin));
            o.AddPolicy(Policies.TenantAdmin, p => p.RequireRole(Roles.TenantAdmin, Roles.SystemAdmin));
            o.AddPolicy(Policies.Sender, p => p.RequireRole(Roles.Service, Roles.TenantAdmin, Roles.SystemAdmin));
            o.AddPolicy(Policies.TenantMember, p => p.RequireAuthenticatedUser());
        });

        return services;
    }

    /// <summary>Creates a token in the same shape the Attendance System issues (dev endpoint + tests).</summary>
    public static string CreateToken(JwtOptions jwt, string userId, Guid? tenantId, IEnumerable<string> roles, TimeSpan lifetime)
    {
        var claims = new List<Claim> { new(GatewayClaims.Subject, userId), new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()) };
        if (tenantId is not null) claims.Add(new Claim(GatewayClaims.TenantId, tenantId.Value.ToString()));
        claims.AddRange(roles.Select(r => new Claim(GatewayClaims.Role, r)));

        var credentials = new SigningCredentials(new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.SigningKey)), SecurityAlgorithms.HmacSha256);
        var token = new JwtSecurityToken(jwt.Issuer, jwt.Audience, claims, DateTime.UtcNow, DateTime.UtcNow.Add(lifetime), credentials);
        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}

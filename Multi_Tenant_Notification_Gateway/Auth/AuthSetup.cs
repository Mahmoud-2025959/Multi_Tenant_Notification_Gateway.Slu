using Multi_Tenant_Notification_Gateway.Realtime;
using Multi_Tenant_Notification_Gateway.Middleware;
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
    /// <summary>Browsers cannot send headers on WebSockets/EventSource, so the token may come as <c>?access_token=</c>.</summary>
    public const string AccessTokenQueryKey = "access_token";
    private const string InvalidTokenChallenge = "Bearer error=\"invalid_token\"";

    public static IServiceCollection AddGatewayAuth(this IServiceCollection services, IConfiguration configuration)
    {
        var jwt = configuration.GetSection(JwtOptions.SectionName).Get<JwtOptions>() ?? new JwtOptions();
        if (jwt.SigningKey.Length < JwtOptions.MinSigningKeyLength)
            throw new InvalidOperationException(ApiMessages.Auth.SigningKeyMissing.Format());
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
                        var token = ctx.Request.Query[AccessTokenQueryKey];
                        var path = ctx.HttpContext.Request.Path;
                        if (!string.IsNullOrEmpty(token) && (path.StartsWithSegments(RealtimeRoutes.HubsPrefix) || path.StartsWithSegments(RealtimeRoutes.Stream)))
                            ctx.Token = token;
                        return Task.CompletedTask;
                    },

                    // 401 / 403 with a ProblemDetails body in the request language instead of an empty response.
                    OnChallenge = async ctx =>
                    {
                        ctx.HandleResponse();
                        if (ctx.Response.HasStarted) return;

                        ctx.Response.Headers.WWWAuthenticate = ctx.AuthenticateFailure is null ? JwtBearerDefaults.AuthenticationScheme : InvalidTokenChallenge;
                        await ProblemResponses.WriteAsync(ctx.HttpContext, StatusCodes.Status401Unauthorized, ApiMessages.Titles.Unauthorized,
                            ProblemCodes.Unauthorized, ApiMessages.Auth.Required);
                    },
                    OnForbidden = async ctx =>
                    {
                        if (ctx.Response.HasStarted) return;
                        await ProblemResponses.WriteAsync(ctx.HttpContext, StatusCodes.Status403Forbidden, ApiMessages.Titles.Forbidden,
                            ProblemCodes.Forbidden, ApiMessages.Auth.RoleForbidden);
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

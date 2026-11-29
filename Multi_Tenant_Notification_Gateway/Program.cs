using Multi_Tenant_Notification_Gateway;
using NotificationGateway.Application.Common;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi.Models;
using Multi_Tenant_Notification_Gateway.Auth;
using Multi_Tenant_Notification_Gateway.Localization;
using Multi_Tenant_Notification_Gateway.Middleware;
using Multi_Tenant_Notification_Gateway.Realtime;
using Multi_Tenant_Notification_Gateway.Seed;
using NotificationGateway.Application;
using NotificationGateway.Application.Abstractions;
using NotificationGateway.Infrastructure;
using NotificationGateway.Infrastructure.Persistence;
using Serilog;

var builder = WebApplication.CreateBuilder(args);

builder.Host.UseSerilog((ctx, cfg) => cfg.ReadFrom.Configuration(ctx.Configuration).Enrich.FromLogContext());

builder.Services
    .AddApplication()
    .AddInfrastructure(builder.Configuration);

builder.Services.AddGatewayAuth(builder.Configuration);
builder.Services.AddGatewayRateLimiting(builder.Configuration);
builder.Services.AddMemoryCache();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddProblemDetails();

builder.Services.AddApiLocalization();

// Behind a reverse proxy: real client IP (webhook rate limit) and public scheme/host (webhook signature URL).
// Only proxies listed in ForwardedHeaders:KnownProxies (default: loopback) are trusted.
builder.Services.Configure<ForwardedHeadersOptions>(o =>
{
    o.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto | ForwardedHeaders.XForwardedHost;
    foreach (var proxy in builder.Configuration.GetSection(HostSettings.KnownProxiesKey).Get<string[]>() ?? Array.Empty<string>())
        if (System.Net.IPAddress.TryParse(proxy, out var ip)) o.KnownProxies.Add(ip);
});

builder.Services.Configure<RealtimeStreamOptions>(builder.Configuration.GetSection(RealtimeStreamOptions.SectionName));
builder.Services.AddSignalR().AddJsonProtocol(o => o.PayloadSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddSingleton<UserPresence>();
builder.Services.AddSingleton<RealtimeStreamBroker>();
builder.Services.AddSingleton<IRealtimePublisher, SignalRRealtimePublisher>();

builder.Services.AddControllers()
    .AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()))
    .ConfigureApiBehaviorOptions(o =>
    {
        // Model-binding errors (bad JSON, wrong enum value, missing body) in the request language, same shape as ours.
        o.InvalidModelStateResponseFactory = ctx =>
        {
            var messages = ProblemResponses.Localizer(ctx.HttpContext);
            var errors = ctx.ModelState
                .Where(e => e.Value is { Errors.Count: > 0 })
                .ToDictionary(e => e.Key, e => e.Value!.Errors
                    .Select(x => messages.TranslateFramework(string.IsNullOrEmpty(x.ErrorMessage)
                        ? x.Exception?.Message ?? FrameworkMessages.EmptyValueInvalid
                        : x.ErrorMessage))
                    .ToArray());
            var problem = new ValidationProblemDetails(errors)
            {
                Status = StatusCodes.Status400BadRequest,
                Title = messages.Localize(ApiMessages.Titles.Validation),
                Detail = messages.Localize(AppMessages.Validation.Failed)
            };
            return new BadRequestObjectResult(ProblemResponses.Complete(problem, ctx.HttpContext, ProblemCodes.Validation))
            {
                ContentTypes = { ProblemResponses.ContentType }
            };
        };
    });
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc(HostSettings.ApiVersion, new OpenApiInfo { Title = HostSettings.ApiTitle, Version = HostSettings.ApiVersion });
    c.AddSecurityDefinition(JwtBearerDefaults.AuthenticationScheme, new OpenApiSecurityScheme
    {
        Type = SecuritySchemeType.Http,
        Scheme = HostSettings.BearerScheme,
        BearerFormat = HostSettings.BearerFormat,
        Description = HostSettings.BearerDescription
    });
    c.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        [new OpenApiSecurityScheme { Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = JwtBearerDefaults.AuthenticationScheme } }] = Array.Empty<string>()
    });
    c.CustomSchemaIds(t => t.FullName?.Replace(HostSettings.NestedTypeSeparator, HostSettings.SchemaIdSeparator));
});

builder.Services.AddHealthChecks();

var app = builder.Build();

if (app.Environment.IsDevelopment() || app.Configuration.GetValue<bool>(HostSettings.MigrateOnStartupKey))
{
    using var scope = app.Services.CreateScope();
    await scope.ServiceProvider.GetRequiredService<NotificationGatewayDbContext>().Database.MigrateAsync();
}
if (app.Environment.IsDevelopment() && app.Configuration.GetValue(HostSettings.SeedDemoDataKey, true))
{
    await DevDataSeeder.SeedAsync(app.Services);
}

app.UseForwardedHeaders();
app.UseRequestLocalization();   // before anything that writes a message (exception handler, tenant check, auth)
app.UseExceptionHandler();
app.UseSerilogRequestLogging();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
    // Practical demonstration only: serves wwwroot/demo/live.html (same origin as the SignalR hub, so no CORS needed).
    app.UseStaticFiles();
}

app.UseAuthentication();
app.UseMiddleware<TenantResolutionMiddleware>();
app.UseRateLimiter();
app.UseAuthorization();

app.MapControllers();
app.MapHub<NotificationHub>(RealtimeRoutes.NotificationsHub);
app.MapHealthChecks(HostSettings.HealthPath);

app.Run();

// Exposed for WebApplicationFactory in integration tests.
public partial class Program { }

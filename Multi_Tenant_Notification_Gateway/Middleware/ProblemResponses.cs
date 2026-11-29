using Microsoft.AspNetCore.Mvc;
using Multi_Tenant_Notification_Gateway.Localization;
using NotificationGateway.Domain.Common;

namespace Multi_Tenant_Notification_Gateway.Middleware;

/// <summary>
/// Every error response of the API: RFC 7807 problem details in the caller's language, with the stable error code,
/// the language and the trace id as extensions. One place, so every error looks the same.
/// </summary>
public static class ProblemResponses
{
    public const string ContentType = "application/problem+json";

    /// <summary>Extension members added to every problem.</summary>
    public static class Extensions
    {
        public const string Code = "code";
        public const string Language = "language";
        public const string TraceId = "traceId";
    }

    public static IApiMessageLocalizer Localizer(HttpContext context) => context.RequestServices.GetRequiredService<IApiMessageLocalizer>();

    /// <summary>Adds the standard extensions and returns the problem.</summary>
    public static TProblem Complete<TProblem>(TProblem problem, HttpContext context, string code) where TProblem : ProblemDetails
    {
        problem.Extensions[Extensions.Code] = code;
        problem.Extensions[Extensions.Language] = Localizer(context).Language;
        problem.Extensions[Extensions.TraceId] = context.TraceIdentifier;
        return problem;
    }

    public static ProblemDetails Create(HttpContext context, int status, CatalogMessage title, string code, string? detail) =>
        Complete(new ProblemDetails { Status = status, Title = Localizer(context).Localize(title), Detail = detail }, context, code);

    /// <summary>Writes a problem whose detail is a catalog message.</summary>
    public static Task WriteAsync(HttpContext context, int status, CatalogMessage title, string code, CatalogMessage detail,
        params object?[] arguments) =>
        WriteAsync(context, Create(context, status, title, code, Localizer(context).Localize(detail, arguments)));

    public static async Task WriteAsync(HttpContext context, ProblemDetails problem, CancellationToken ct = default)
    {
        context.Response.StatusCode = problem.Status ?? StatusCodes.Status500InternalServerError;
        context.Response.Headers.ContentLanguage = Localizer(context).Language;   // an exception handler clears earlier headers
        await context.Response.WriteAsJsonAsync(problem, problem.GetType(), options: null, contentType: ContentType, ct);
    }
}

/// <summary>Values of the problem's "code" extension that are not a catalog message code.</summary>
public static class ProblemCodes
{
    public const string Validation = "validation";
    public const string NotFound = "not_found";
    public const string TenantAccessDenied = "tenant_access_denied";
    public const string InvalidSignature = "invalid_signature";
    public const string QuotaExceeded = "quota_exceeded";
    public const string ServerError = "server_error";
    public const string Unauthorized = "unauthorized";
    public const string Forbidden = "forbidden";
    public const string RateLimited = "rate_limited";
    public const string InvalidBody = "invalid_body";
}

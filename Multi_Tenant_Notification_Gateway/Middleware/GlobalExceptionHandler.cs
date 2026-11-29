using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Multi_Tenant_Notification_Gateway.Localization;
using NotificationGateway.Application.Common;
using NotificationGateway.Domain.Common;

namespace Multi_Tenant_Notification_Gateway.Middleware;

/// <summary>Maps application/domain exceptions to RFC 7807 problem responses. Never leaks stack traces or secrets.</summary>
public sealed class GlobalExceptionHandler(ILogger<GlobalExceptionHandler> logger, IHostEnvironment env, IApiMessageLocalizer messages) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext context, Exception exception, CancellationToken ct)
    {
        var (status, title, code) = exception switch
        {
            RequestValidationException => (StatusCodes.Status400BadRequest, ApiMessages.Titles.Validation, ProblemCodes.Validation),
            DomainException d => (StatusCodes.Status400BadRequest, ApiMessages.Titles.BusinessRule, d.Code),
            NotFoundException => (StatusCodes.Status404NotFound, ApiMessages.Titles.NotFound, ProblemCodes.NotFound),
            TenantAccessDeniedException => (StatusCodes.Status403Forbidden, ApiMessages.Titles.Forbidden, ProblemCodes.TenantAccessDenied),
            WebhookSignatureException => (StatusCodes.Status401Unauthorized, ApiMessages.Titles.InvalidSignature, ProblemCodes.InvalidSignature),
            ConflictException c => (StatusCodes.Status409Conflict, ApiMessages.Titles.Conflict, c.Code),
            DbUpdateConcurrencyException => (StatusCodes.Status409Conflict, ApiMessages.Titles.Conflict, ApiMessages.Concurrency.Code),
            QuotaExceededException => (StatusCodes.Status429TooManyRequests, ApiMessages.Titles.QuotaExceeded, ProblemCodes.QuotaExceeded),
            _ => (StatusCodes.Status500InternalServerError, ApiMessages.Titles.Unexpected, ProblemCodes.ServerError)
        };

        if (status == StatusCodes.Status500InternalServerError) logger.LogError(exception, "Unhandled exception");
        else logger.LogInformation("Request failed with {Status} {Code}: {Message}", status, code, exception.Message);

        // Logged in English above; returned in the request language (?lang=ar | Accept-Language: ar).
        ProblemDetails problem = exception is RequestValidationException validation
            ? new ValidationProblemDetails(validation.FieldErrors
                .GroupBy(e => e.Field)
                .ToDictionary(g => g.Key, g => g.Select(e => messages.Localize(e.Message, e.Arguments.ToArray())).ToArray()))
            {
                Status = status, Title = messages.Localize(title), Detail = messages.Localize(validation)
            }
            : new ProblemDetails { Status = status, Title = messages.Localize(title), Detail = Detail(exception, status) };

        await ProblemResponses.WriteAsync(context, ProblemResponses.Complete(problem, context, code), ct);
        return true;
    }

    private string? Detail(Exception exception, int status) => exception switch
    {
        ICatalogException catalog => messages.Localize(catalog),
        DbUpdateConcurrencyException => messages.Localize(ApiMessages.Concurrency),
        _ when status == StatusCodes.Status500InternalServerError && !env.IsDevelopment() => null,
        _ => exception.Message
    };
}

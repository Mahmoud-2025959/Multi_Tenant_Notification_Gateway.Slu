using NotificationGateway.Domain.Common;

namespace NotificationGateway.Application.Common;

/// <summary>400 with field errors. <see cref="Errors"/> is the English view; <see cref="FieldErrors"/> keeps the codes for translation.</summary>
public sealed class RequestValidationException(IReadOnlyList<ValidationError> errors)
    : CatalogExceptionBase(AppMessages.Validation.Failed, Array.Empty<object?>())
{
    public IReadOnlyList<ValidationError> FieldErrors { get; } = errors;

    public IDictionary<string, string[]> Errors { get; } = errors
        .GroupBy(e => e.Field)
        .ToDictionary(g => g.Key, g => g.Select(e => e.Text).ToArray());

    public static RequestValidationException For(string field, CatalogMessage message, params object?[] arguments) =>
        new(new[] { ValidationError.Of(field, message, arguments) });
}

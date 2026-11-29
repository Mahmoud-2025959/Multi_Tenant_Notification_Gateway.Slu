using NotificationGateway.Domain.Common;

namespace NotificationGateway.Application.Common;

/// <summary>One field error: which field, which catalog message, and the values to put in it.</summary>
public sealed record ValidationError(string Field, CatalogMessage Message, IReadOnlyList<object?> Arguments)
{
    public static ValidationError Of(string field, CatalogMessage message, params object?[] arguments) => new(field, message, arguments);

    /// <summary>English text.</summary>
    public string Text => Message.Format(Arguments.ToArray());
}

using System.Globalization;

namespace NotificationGateway.Domain.Common;

/// <summary>
/// One entry of the message catalog: a stable <see cref="Code"/> (clients, logs and translations key on it and it never
/// changes) and the English <see cref="Template"/> with positional placeholders (<c>{0}</c>, <c>{1:u}</c>, ...).
/// Messages are declared once in a catalog class and referenced from code; no message text is written inline.
/// </summary>
public sealed record CatalogMessage(string Code, string Template)
{
    /// <summary>The English text with <paramref name="arguments"/> filled in (invariant culture).</summary>
    public string Format(params object?[] arguments) =>
        arguments.Length == 0 ? Template : string.Format(CultureInfo.InvariantCulture, Template, arguments);

    /// <summary>The English template, so a catalog message can itself be an argument of another message.</summary>
    public override string ToString() => Template;
}

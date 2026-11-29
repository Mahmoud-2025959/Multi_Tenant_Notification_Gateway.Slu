using System.Net;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using NotificationGateway.Application.Common;
using NotificationGateway.Domain.Templates;

namespace NotificationGateway.Application.Templates;

/// <summary>
/// "{{Name}}" placeholder rendering. Deliberately NOT a scripting engine: no expressions, no loops, no code execution,
/// so a tenant-authored template can never run code on the gateway.
/// Values are HTML-encoded for e-mail bodies (prevents HTML injection through caller data); other channels get raw text.
/// </summary>
public static class TemplateRenderer
{
    public static RenderedContent Render(NotificationTemplate template, JsonElement data, bool htmlEncodeValues)
    {
        var values = ToDictionary(data);
        var missing = template.PlaceholderNames.Where(p => !values.ContainsKey(p)).ToList();
        if (missing.Count > 0)
            throw RequestValidationException.For(ValidationFields.Data, AppMessages.Templates.MissingValues,
                template.Code, template.Channel, template.Language, string.Join(MessageFormatting.ListSeparator, missing));

        string Replace(string text, bool encode) => NotificationTemplate.PlaceholderRegex().Replace(text, m =>
        {
            var value = values[m.Groups[NotificationTemplate.PlaceholderGroup].Value];
            return encode ? WebUtility.HtmlEncode(value) : value;
        });

        return new RenderedContent(
            template.Subject is null ? null : Replace(template.Subject, false),
            Replace(template.Body, htmlEncodeValues));
    }

    public static Dictionary<string, string> ToDictionary(JsonElement data)
    {
        var dict = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        if (data.ValueKind != JsonValueKind.Object) return dict;
        foreach (var p in data.EnumerateObject())
        {
            dict[p.Name] = p.Value.ValueKind switch
            {
                JsonValueKind.String => p.Value.GetString() ?? string.Empty,
                JsonValueKind.Null or JsonValueKind.Undefined => string.Empty,
                _ => p.Value.GetRawText()
            };
        }
        return dict;
    }
}

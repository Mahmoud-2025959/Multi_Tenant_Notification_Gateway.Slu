using System.Net;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using NotificationGateway.Application.Common;
using NotificationGateway.Domain.Enums;

namespace NotificationGateway.Application.Templates;

/// <summary>
/// GET templates filters. Search: code, subject, body. Sort: code (default), createdAt, version, channel, language.
/// Scope: "shared" (platform templates), "tenant" (this tenant's own), empty = both.
/// </summary>
public sealed class TemplateListQuery : PageQuery
{
    public string? Code { get; set; }
    public NotificationChannel? Channel { get; set; }
    public TemplateLanguage? Language { get; set; }
    public bool IncludeInactive { get; set; }
    public string? Scope { get; set; }
}

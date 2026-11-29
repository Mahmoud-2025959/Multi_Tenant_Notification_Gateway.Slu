using System.Net;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using NotificationGateway.Application.Common;
using NotificationGateway.Domain.Enums;

namespace NotificationGateway.Application.Templates;

public sealed record TemplateDto(
    Guid Id, bool IsShared, string Code, NotificationChannel Channel, TemplateLanguage Language, int Version,
    string? Subject, string Body, IReadOnlyCollection<string> Placeholders, bool IsActive, DateTimeOffset CreatedAt, string? CreatedBy);

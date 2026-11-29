using System.Net;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using NotificationGateway.Application.Common;
using NotificationGateway.Domain.Enums;

namespace NotificationGateway.Application.Templates;

public sealed record CreateTemplateVersionRequest(
    string Code, NotificationChannel Channel, TemplateLanguage Language, string? Subject, string Body, bool Shared = false);

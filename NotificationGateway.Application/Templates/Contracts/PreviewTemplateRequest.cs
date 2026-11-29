using System.Net;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using NotificationGateway.Application.Common;
using NotificationGateway.Domain.Enums;

namespace NotificationGateway.Application.Templates;

public sealed record PreviewTemplateRequest(string Code, NotificationChannel Channel, TemplateLanguage Language, JsonElement Data);

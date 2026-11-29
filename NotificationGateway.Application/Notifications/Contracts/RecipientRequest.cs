using System.Text.Json;
using NotificationGateway.Domain.Enums;

namespace NotificationGateway.Application.Notifications;

public sealed record RecipientRequest(string? UserId, string? Email, string? Phone, string? DeviceToken, TemplateLanguage? Language);

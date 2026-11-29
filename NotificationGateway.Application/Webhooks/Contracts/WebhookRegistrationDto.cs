using System.Security.Cryptography;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using NotificationGateway.Application.Common;

namespace NotificationGateway.Application.Webhooks;

public sealed record WebhookRegistrationDto(Guid Id, Guid ProviderConfigurationId, string ProviderKey, string CallbackPath, bool IsActive, DateTimeOffset CreatedAt);

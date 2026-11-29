using System.Security.Cryptography;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using NotificationGateway.Application.Common;

namespace NotificationGateway.Application.Webhooks;

/// <summary>Returned once at creation/rotation; the secret is never readable again.</summary>
public sealed record WebhookSecretDto(Guid Id, string CallbackPath, string SigningSecret);

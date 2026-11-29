using System.Security.Cryptography;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using NotificationGateway.Application.Common;

namespace NotificationGateway.Application.Webhooks;

public sealed record RotateWebhookSecretRequest(string? SigningSecret, int GracePeriodMinutes = 60);

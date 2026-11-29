using System.Security.Cryptography;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using NotificationGateway.Application.Common;

namespace NotificationGateway.Application.Webhooks;

/// <summary>GET webhooks filters. Search: provider key.</summary>
public sealed class WebhookListQuery : PageQuery
{
    public bool? IsActive { get; set; }
    public Guid? ProviderConfigurationId { get; set; }
}

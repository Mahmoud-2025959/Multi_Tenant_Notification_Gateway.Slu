using Microsoft.EntityFrameworkCore;
using NotificationGateway.Application.Common;
using NotificationGateway.Domain.Enums;

namespace NotificationGateway.Application.Settings;

/// <summary>GET /api/admin/tenants filters. Search: code, name.</summary>
public sealed class TenantListQuery : PageQuery
{
    public bool? IsActive { get; set; }
    public TemplateLanguage? DefaultLanguage { get; set; }
}

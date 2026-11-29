using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Multi_Tenant_Notification_Gateway.Auth;

namespace Multi_Tenant_Notification_Gateway.Middleware;

public sealed record TenantSnapshot(Guid Id, string Code, bool IsActive, int RequestsPerMinute);

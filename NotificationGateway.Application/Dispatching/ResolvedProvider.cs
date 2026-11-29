using Microsoft.EntityFrameworkCore;
using NotificationGateway.Application.Providers;
using NotificationGateway.Domain.Providers;

namespace NotificationGateway.Application.Dispatching;

public sealed record ResolvedProvider(TenantProviderConfiguration Configuration, INotificationProvider Adapter);

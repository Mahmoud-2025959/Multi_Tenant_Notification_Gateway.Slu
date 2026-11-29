using Microsoft.EntityFrameworkCore;
using NotificationGateway.Application.Common;

namespace NotificationGateway.Application.Settings;

public sealed record NotificationSettingsDto(TenantPolicyDto Policy, IReadOnlyList<ChannelWithChainDto> Channels, IReadOnlyList<QuotaDto> Quotas);

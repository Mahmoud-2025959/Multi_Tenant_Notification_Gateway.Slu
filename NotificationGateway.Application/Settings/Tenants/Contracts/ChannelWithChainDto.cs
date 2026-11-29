using Microsoft.EntityFrameworkCore;
using NotificationGateway.Application.Common;

namespace NotificationGateway.Application.Settings;

public sealed record ChannelWithChainDto(ChannelSettingDto Setting, IReadOnlyList<ProviderChainItemDto> Providers);

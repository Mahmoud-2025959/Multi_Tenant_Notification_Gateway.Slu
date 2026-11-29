using Microsoft.EntityFrameworkCore;
using NotificationGateway.Application.Common;
using NotificationGateway.Domain.Enums;

namespace NotificationGateway.Application.Reports;

public sealed record ChannelStatusCount(NotificationChannel Channel, DeliveryStatus Status, int Count);

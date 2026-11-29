using Microsoft.EntityFrameworkCore;
using NotificationGateway.Application.Common;
using NotificationGateway.Domain.Enums;

namespace NotificationGateway.Application.Reports;

public sealed record DailyVolumeRow(DateOnly Day, NotificationChannel Channel, int Count);

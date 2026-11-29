using Microsoft.EntityFrameworkCore;
using NotificationGateway.Application.Common;

namespace NotificationGateway.Application.Inbox;

public sealed record InboxItemDto(Guid Id, Guid DeliveryId, string? Title, string Body, string NotificationType, bool IsRead, DateTimeOffset CreatedAt, DateTimeOffset? ReadAt);

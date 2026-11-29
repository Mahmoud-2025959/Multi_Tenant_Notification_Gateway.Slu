using Microsoft.EntityFrameworkCore;
using NotificationGateway.Application.Common;

namespace NotificationGateway.Application.Inbox;

/// <summary>GET /api/me/inbox filters. Search: title, body, notification type. Sort: createdAt (default, desc), isRead, notificationType.</summary>
public sealed class InboxQuery : PageQuery
{
    public bool UnreadOnly { get; set; }
    public bool? IsRead { get; set; }
    public string? NotificationType { get; set; }
    public DateTimeOffset? From { get; set; }
    public DateTimeOffset? To { get; set; }
}

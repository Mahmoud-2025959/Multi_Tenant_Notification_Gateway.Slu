using Microsoft.EntityFrameworkCore;
using NotificationGateway.Application.Common;

namespace NotificationGateway.Application.Reports;

public sealed record CostReport(DateTimeOffset From, DateTimeOffset To, IReadOnlyList<CostRow> Rows, IReadOnlyList<CostTotal> Totals,
    int UnpricedMessages, IReadOnlyList<string> Notes);

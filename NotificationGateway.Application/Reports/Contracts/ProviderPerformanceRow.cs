using Microsoft.EntityFrameworkCore;
using NotificationGateway.Application.Common;

namespace NotificationGateway.Application.Reports;

public sealed record ProviderPerformanceRow(
    string ProviderKey, int Calls, int Accepted, int Failed, int Uncertain, int Skipped, double? AverageLatencyMs, long? MaxLatencyMs, double SuccessRate);

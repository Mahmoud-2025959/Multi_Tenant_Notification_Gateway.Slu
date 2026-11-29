using System.Diagnostics;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using NotificationGateway.Application.Common;

namespace NotificationGateway.Application.Dispatching;

public static class RetryPolicy
{
    /// <summary>delay = min(base * 2^(round-1), max) ± 20% jitter (jitter avoids retry storms after a vendor outage).</summary>
    public static TimeSpan Backoff(int round, int baseSeconds, int maxSeconds, Random? random = null)
    {
        var exponent = Math.Clamp(round - 1, 0, 20);
        var seconds = Math.Min(baseSeconds * Math.Pow(2, exponent), maxSeconds);
        var jitter = 1 + ((random ?? Random.Shared).NextDouble() * 0.4 - 0.2);
        return TimeSpan.FromSeconds(Math.Max(1, seconds * jitter));
    }
}

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace NotificationGateway.Infrastructure.Workers;

public sealed class WorkerOptions
{
    public const string SectionName = "Workers";

    /// <summary>Turn off in API-only instances or in tests that drive the dispatcher manually.</summary>
    public bool Enabled { get; set; } = true;
    public int BatchSize { get; set; } = 20;
    public int Parallelism { get; set; } = 8;
    public int PollSeconds { get; set; } = 2;

    /// <summary>Must be longer than the slowest provider timeout + bookkeeping.</summary>
    public int LeaseSeconds { get; set; } = 120;
}

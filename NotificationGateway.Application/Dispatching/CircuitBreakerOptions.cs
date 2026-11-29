using System.Diagnostics;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using NotificationGateway.Application.Common;

namespace NotificationGateway.Application.Dispatching;

public sealed class CircuitBreakerOptions
{
    public int FailureThreshold { get; set; } = 5;
    public int OpenSeconds { get; set; } = 60;
}

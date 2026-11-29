using System.Diagnostics;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using NotificationGateway.Application.Common;

namespace NotificationGateway.Application.Dispatching;

public enum ProcessResult { Skipped, Delivered, Sent, Retrying, Failed, DeadLettered, Uncertain, Suppressed, Deferred }

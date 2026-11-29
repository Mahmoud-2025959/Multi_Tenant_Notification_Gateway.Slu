using Microsoft.EntityFrameworkCore;
using NotificationGateway.Application.Abstractions;
using NotificationGateway.Application.Common;
using NotificationGateway.Domain.Enums;
using NotificationGateway.Application.Settings;

namespace NotificationGateway.Application.Reports;

/// <summary>Tenant reports. Every query runs under the tenant query filter, so a tenant only ever sees its own rows.</summary>
public sealed class ReportService(IApplicationDbContext db, ITenantContext tenant, QuotaSettingsService quotas)
{
    private IQueryable<NotificationGateway.Domain.Notifications.NotificationDelivery> Deliveries(ReportFilter f)
    {
        var q = db.Deliveries.AsNoTracking().Where(d => d.CreatedAt >= f.From && d.CreatedAt < f.To);
        if (f.Channel is not null) q = q.Where(d => d.Channel == f.Channel);
        if (!string.IsNullOrWhiteSpace(f.ProviderKey)) q = q.Where(d => d.LastProviderKey == f.ProviderKey);
        if (!string.IsNullOrWhiteSpace(f.NotificationType)) q = q.Where(d => d.Notification.NotificationType == f.NotificationType);
        if (f.Status is not null) q = q.Where(d => d.Status == f.Status);
        return q;
    }

    private IQueryable<NotificationGateway.Domain.Notifications.DeliveryAttempt> Attempts(ReportFilter f)
    {
        var q = db.DeliveryAttempts.AsNoTracking().Where(a => a.StartedAt >= f.From && a.StartedAt < f.To);
        if (!string.IsNullOrWhiteSpace(f.ProviderKey)) q = q.Where(a => a.ProviderKey == f.ProviderKey);
        if (f.Channel is not null || !string.IsNullOrWhiteSpace(f.NotificationType) || f.Status is not null)
        {
            var ids = Deliveries(f).Select(d => d.Id);
            q = q.Where(a => ids.Contains(a.DeliveryId));
        }
        return q;
    }

    public async Task<DeliverySummaryReport> DeliverySummaryAsync(ReportFilter f, CancellationToken ct)
    {
        tenant.RequireTenantId();
        var deliveries = Deliveries(f);

        var rows = await deliveries
            .GroupBy(d => new { d.Channel, d.Status })
            .Select(g => new { g.Key.Channel, g.Key.Status, Count = g.Count() })
            .ToListAsync(ct);
        var notifications = await deliveries.Select(d => d.NotificationId).Distinct().CountAsync(ct);
        var retried = await deliveries.CountAsync(d => d.AttemptCount > 1, ct);
        var totalRetries = await deliveries.Where(d => d.AttemptCount > 1).SumAsync(d => (int?)(d.AttemptCount - 1), ct) ?? 0;

        var list = rows.Select(r => new ChannelStatusCount(r.Channel, r.Status, r.Count)).OrderBy(r => r.Channel).ThenBy(r => r.Status).ToList();
        int Sum(params DeliveryStatus[] s) => list.Where(r => s.Contains(r.Status)).Sum(r => r.Count);

        var success = Sum(DeliveryStatus.Sent, DeliveryStatus.Delivered);
        var failed = Sum(DeliveryStatus.Failed, DeliveryStatus.DeadLettered);
        var finished = success + failed;

        return new DeliverySummaryReport(f.From, f.To, notifications, list.Sum(r => r.Count),
            finished == 0 ? 0 : Math.Round(100.0 * success / finished, 2),
            finished == 0 ? 0 : Math.Round(100.0 * failed / finished, 2),
            Sum(DeliveryStatus.DeadLettered), Sum(DeliveryStatus.Uncertain), retried, totalRetries, list,
            await quotas.ListAsync(ct));
    }

    public async Task<IReadOnlyList<ProviderPerformanceRow>> ProviderPerformanceAsync(ReportFilter f, CancellationToken ct)
    {
        tenant.RequireTenantId();
        var rows = await Attempts(f)
            .GroupBy(a => a.ProviderKey)
            .Select(g => new
            {
                ProviderKey = g.Key,
                Calls = g.Count(),
                Accepted = g.Count(a => a.Outcome == AttemptOutcome.Accepted),
                Failed = g.Count(a => a.Outcome == AttemptOutcome.TransientFailure || a.Outcome == AttemptOutcome.ProviderFailure || a.Outcome == AttemptOutcome.RecipientRejected),
                Uncertain = g.Count(a => a.Outcome == AttemptOutcome.Uncertain),
                Skipped = g.Count(a => a.Outcome == AttemptOutcome.Skipped),
                AverageLatency = g.Average(a => (double?)a.DurationMs),
                MaxLatency = g.Max(a => a.DurationMs)
            })
            .ToListAsync(ct);

        return rows.Select(r =>
        {
            var called = r.Calls - r.Skipped;
            return new ProviderPerformanceRow(r.ProviderKey, r.Calls, r.Accepted, r.Failed, r.Uncertain, r.Skipped,
                r.AverageLatency is null ? null : Math.Round(r.AverageLatency.Value, 1), r.MaxLatency,
                called == 0 ? 0 : Math.Round(100.0 * r.Accepted / called, 2));
        }).OrderByDescending(r => r.Calls).ToList();
    }

    /// <summary>
    /// Cost = what providers bill: accepted calls only (a fallback after a failure is not billed twice; a rejected recipient
    /// is not billed). Each accepted attempt carries the price frozen at send time, so changing a price later never
    /// rewrites history. SMS is billed per segment.
    /// </summary>
    public async Task<CostReport> CostEstimateAsync(ReportFilter f, CancellationToken ct)
    {
        tenant.RequireTenantId();
        var billable = Attempts(f).Where(a => a.Outcome == AttemptOutcome.Accepted || a.Outcome == AttemptOutcome.Uncertain);

        // 1) attempts with a frozen price (all attempts since cost tracking was added)
        var snapshot = await billable.Where(a => a.BillableUnits != null)
            .GroupBy(a => new { a.ProviderKey, a.CostCurrency, a.Outcome })
            .Select(g => new
            {
                g.Key.ProviderKey, g.Key.CostCurrency, g.Key.Outcome,
                Messages = g.Count(),
                Units = g.Sum(a => a.BillableUnits ?? 0),
                Cost = g.Sum(a => a.Cost ?? 0m),
                Unpriced = g.Count(a => a.Cost == null)
            })
            .ToListAsync(ct);

        // 2) older attempts without a frozen price: priced at today's list price and flagged as such
        var legacy = await billable.Where(a => a.BillableUnits == null)
            .GroupBy(a => new { a.ProviderKey, a.Outcome })
            .Select(g => new { g.Key.ProviderKey, g.Key.Outcome, Messages = g.Count() })
            .ToListAsync(ct);

        var catalog = await db.NotificationProviders.AsNoTracking().ToDictionaryAsync(p => p.Key, ct);
        var rows = new Dictionary<(string Provider, string? Currency), CostAccumulator>();
        CostAccumulator Row(string provider, string? currency)
        {
            if (!rows.TryGetValue((provider, currency), out var acc)) rows[(provider, currency)] = acc = new CostAccumulator();
            return acc;
        }

        foreach (var g in snapshot)
        {
            var acc = Row(g.ProviderKey, g.CostCurrency);
            if (g.Outcome == AttemptOutcome.Accepted)
            {
                acc.Accepted += g.Messages; acc.Units += g.Units; acc.Cost += g.Cost; acc.Unpriced += g.Unpriced;
            }
            else
            {
                acc.Uncertain += g.Messages; acc.PossibleExtra += g.Cost;
            }
        }

        foreach (var g in legacy)
        {
            catalog.TryGetValue(g.ProviderKey, out var p);
            var price = p?.EstimatedCostPerMessage;
            var isInternal = p is not null && NotificationGateway.Application.Billing.BillableUnits.IsInternal(p.Channel);
            var acc = Row(g.ProviderKey, price is null ? null : p!.CostCurrency);
            var cost = (price ?? 0m) * g.Messages;
            if (g.Outcome == AttemptOutcome.Accepted)
            {
                acc.Accepted += g.Messages; acc.Units += g.Messages;
                if (price is null && !isInternal) acc.Unpriced += g.Messages;
                else { acc.Cost += cost; acc.FromListPrice += g.Messages; }
            }
            else
            {
                acc.Uncertain += g.Messages; acc.PossibleExtra += cost;
            }
        }

        var result = rows.Select(r =>
        {
            catalog.TryGetValue(r.Key.Provider, out var p);
            var a = r.Value;
            var priced = a.Accepted - a.Unpriced;
            return new CostRow(r.Key.Provider, p?.Channel, r.Key.Currency, a.Accepted, a.Units, decimal.Round(a.Cost, 4),
                priced > 0 && r.Key.Currency is not null ? decimal.Round(a.Cost / priced, 6) : null,
                a.Uncertain, decimal.Round(a.PossibleExtra, 4), a.Unpriced, a.FromListPrice);
        })
        .OrderBy(r => r.Currency is null).ThenByDescending(r => r.Cost).ThenBy(r => r.ProviderKey)
        .ToList();

        var totals = result.Where(r => r.Currency is not null)
            .GroupBy(r => r.Currency!)
            .Select(g => new CostTotal(g.Key, g.Sum(r => r.AcceptedMessages), g.Sum(r => r.BillableUnits),
                g.Sum(r => r.Cost), g.Sum(r => r.PossibleExtraCost)))
            .OrderByDescending(t => t.Cost)
            .ToList();

        var notes = new List<string>();
        var unpriced = result.Sum(r => r.UnpricedMessages);
        if (unpriced > 0)
            notes.Add($"{unpriced} accepted message(s) have no price configured; their cost is unknown and is NOT included in the totals.");
        var fromList = result.Sum(r => r.PricedAtCurrentListPrice);
        if (fromList > 0)
            notes.Add($"{fromList} message(s) were sent before per-message cost tracking and are priced at today's catalog price.");
        if (result.Any(r => r.UncertainMessages > 0))
            notes.Add("PossibleExtraCost covers messages whose outcome is uncertain (timeout after sending); the provider may have billed them.");
        if (totals.Count > 1)
            notes.Add("Totals are shown per currency; amounts in different currencies are not added together.");

        return new CostReport(f.From, f.To, result, totals, unpriced, notes);
    }

    private sealed class CostAccumulator
    {
        public int Accepted, Units, Uncertain, Unpriced, FromListPrice;
        public decimal Cost, PossibleExtra;
    }

    public async Task<IReadOnlyList<DailyVolumeRow>> DailyVolumeAsync(ReportFilter f, CancellationToken ct)
    {
        tenant.RequireTenantId();
        var rows = await Deliveries(f).Select(d => new { d.CreatedAt, d.Channel }).ToListAsync(ct);
        return rows.GroupBy(r => new { Day = DateOnly.FromDateTime(r.CreatedAt.UtcDateTime), r.Channel })
            .Select(g => new DailyVolumeRow(g.Key.Day, g.Key.Channel, g.Count()))
            .OrderBy(r => r.Day).ThenBy(r => r.Channel).ToList();
    }
}

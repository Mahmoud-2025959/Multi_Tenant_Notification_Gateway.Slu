using Microsoft.EntityFrameworkCore;
using NotificationGateway.Application.Common;
using NotificationGateway.Domain.Enums;

namespace NotificationGateway.Application.Reports;

/// <summary>
/// Cost of one provider in one currency.
/// <list type="bullet">
/// <item>AcceptedMessages / BillableUnits / Cost: calls the provider accepted (SMS units = segments).</item>
/// <item>UncertainMessages / PossibleExtraCost: timed out after sending, the provider MAY have billed them.</item>
/// <item>UnpricedMessages: accepted while no price was configured (cost unknown, not counted as 0).</item>
/// <item>PricedAtCurrentListPrice: accepted before per-attempt price tracking existed, priced at today's catalog price.</item>
/// </list>
/// Currency is null for internal channels (cost 0) and for unpriced rows.
/// </summary>
public sealed record CostRow(
    string ProviderKey, NotificationChannel? Channel, string? Currency, int AcceptedMessages, int BillableUnits, decimal Cost,
    decimal? AverageCostPerMessage, int UncertainMessages, decimal PossibleExtraCost, int UnpricedMessages, int PricedAtCurrentListPrice);

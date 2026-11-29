using Microsoft.EntityFrameworkCore;
using NotificationGateway.Application.Common;

namespace NotificationGateway.Application.Reports;

/// <summary>Totals are per currency: amounts in different currencies are never added together.</summary>
public sealed record CostTotal(string Currency, int AcceptedMessages, int BillableUnits, decimal Cost, decimal PossibleExtraCost);

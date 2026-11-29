using System.Text.Json;
using NotificationGateway.Domain.Enums;

namespace NotificationGateway.Application.Providers;

/// <summary>
/// Normalised result. The engine decides retry/fallback ONLY from <see cref="Outcome"/>, never from provider specific codes.
/// </summary>
public sealed record NotificationResult(
    AttemptOutcome Outcome,
    string? ProviderMessageId = null,
    string? ErrorCode = null,
    string? ErrorMessage = null,
    int? HttpStatus = null)
{
    public static NotificationResult Accepted(string? providerMessageId, int? httpStatus = null) =>
        new(AttemptOutcome.Accepted, providerMessageId, HttpStatus: httpStatus);

    public static NotificationResult Transient(string code, string message, int? httpStatus = null) =>
        new(AttemptOutcome.TransientFailure, null, code, message, httpStatus);

    public static NotificationResult ProviderFailure(string code, string message, int? httpStatus = null) =>
        new(AttemptOutcome.ProviderFailure, null, code, message, httpStatus);

    public static NotificationResult RecipientRejected(string code, string message, int? httpStatus = null) =>
        new(AttemptOutcome.RecipientRejected, null, code, message, httpStatus);

    public static NotificationResult Uncertain(string code, string message) =>
        new(AttemptOutcome.Uncertain, null, code, message);
}

namespace NotificationGateway.Application.Common;

/// <summary>Helpers shared by the application services.</summary>
public static class Guard
{
    public static void Required(string? value, string field)
    {
        if (string.IsNullOrWhiteSpace(value)) throw RequestValidationException.For(field, AppMessages.Validation.Required, field);
    }

    public static void MaxLength(string? value, int max, string field)
    {
        if (value is not null && value.Length > max)
            throw RequestValidationException.For(field, AppMessages.Validation.MaxLength, field, max);
    }

    public static void TimeZone(string? timeZoneId, string field)
    {
        if (timeZoneId is null) return;
        if (!TimeZoneInfo.TryFindSystemTimeZoneById(timeZoneId, out _))
            throw RequestValidationException.For(field, AppMessages.Validation.UnknownTimeZone, timeZoneId);
    }
}

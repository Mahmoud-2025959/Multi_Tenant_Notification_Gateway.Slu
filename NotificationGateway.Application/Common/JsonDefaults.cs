using System.Text.Json;
using NotificationGateway.Domain.Common;

namespace NotificationGateway.Application.Common;

public static class JsonDefaults
{
    /// <summary>A parsed empty JSON object, for requests that send no data/settings.</summary>
    public static JsonElement EmptyObject => JsonDocument.Parse(DomainDefaults.EmptyJsonObject).RootElement;
}

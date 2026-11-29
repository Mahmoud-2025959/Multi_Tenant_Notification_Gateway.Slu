using NotificationGateway.Application.Abstractions;
using NotificationGateway.Domain.Common;

namespace NotificationGateway.Application.Common;

/// <summary>Default <see cref="IMessageLocalizer"/> outside the API host (workers, tests): the English catalog text.</summary>
public sealed class EnglishMessageLocalizer : IMessageLocalizer
{
    public string Localize(CatalogMessage message, params object?[] arguments) => message.Format(arguments);
}

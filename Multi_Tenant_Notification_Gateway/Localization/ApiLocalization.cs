using System.Globalization;
using Microsoft.AspNetCore.Localization;
using NotificationGateway.Application.Abstractions;

namespace Multi_Tenant_Notification_Gateway.Localization;

/// <summary>Request culture: ?lang= / ?culture=, then Accept-Language, then English. Only the UI culture changes
/// (messages); number and date formatting stay invariant so JSON, logs and template rendering never depend on it.</summary>
public static class ApiLocalization
{
    public static IServiceCollection AddApiLocalization(this IServiceCollection services)
    {
        services.AddSingleton<ApiMessageLocalizer>();
        services.AddSingleton<IApiMessageLocalizer>(sp => sp.GetRequiredService<ApiMessageLocalizer>());
        services.AddSingleton<IMessageLocalizer>(sp => sp.GetRequiredService<ApiMessageLocalizer>());
        services.Configure<RequestLocalizationOptions>(options =>
        {
            var english = new CultureInfo(ApiLanguage.English);
            options.DefaultRequestCulture = new RequestCulture(english, english);
            options.SupportedCultures = new List<CultureInfo> { english };
            options.SupportedUICultures = new List<CultureInfo> { english, new CultureInfo(ApiLanguage.Arabic) };
            options.FallBackToParentUICultures = true;   // ar-EG, ar-SA ... -> ar
            options.ApplyCurrentCultureToResponseHeaders = true;   // Content-Language: ar | en
            options.RequestCultureProviders = new List<IRequestCultureProvider>
            {
                new QueryStringRequestCultureProvider { QueryStringKey = ApiLanguage.QueryKey, UIQueryStringKey = ApiLanguage.QueryKey },
                new QueryStringRequestCultureProvider(),   // ?culture= / ?ui-culture=
                new AcceptLanguageHeaderRequestCultureProvider()
            };
        });
        return services;
    }
}

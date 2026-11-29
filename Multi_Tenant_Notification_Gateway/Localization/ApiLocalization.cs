using System.Globalization;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Localization;

namespace Multi_Tenant_Notification_Gateway.Localization;

/// <summary>Request culture: ?lang= / ?culture=, then Accept-Language, then English. Only the UI culture changes
/// (messages); number and date formatting stay invariant so JSON, logs and template rendering never depend on it.</summary>
public static class ApiLocalization
{
    public static IServiceCollection AddApiLocalization(this IServiceCollection services)
    {
        services.AddSingleton<IApiMessageLocalizer, ApiMessageLocalizer>();
        services.Configure<RequestLocalizationOptions>(options =>
        {
            var english = new CultureInfo("en");
            options.DefaultRequestCulture = new RequestCulture(english, english);
            options.SupportedCultures = new List<CultureInfo> { english };
            options.SupportedUICultures = new List<CultureInfo> { english, new CultureInfo("ar") };
            options.FallBackToParentUICultures = true;   // ar-EG, ar-SA ... -> ar
            options.ApplyCurrentCultureToResponseHeaders = true;   // Content-Language: ar | en
            options.RequestCultureProviders = new List<IRequestCultureProvider>
            {
                new QueryStringRequestCultureProvider { QueryStringKey = "lang", UIQueryStringKey = "lang" },
                new QueryStringRequestCultureProvider(),   // ?culture= / ?ui-culture=
                new AcceptLanguageHeaderRequestCultureProvider()
            };
        });
        return services;
    }
}

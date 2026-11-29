namespace NotificationGateway.Infrastructure.Providers;

/// <summary>Keys of provider configuration settings (non-secret JSON) shared by several adapters.</summary>
public static class ProviderSettingNames
{
    public const string From = "from";
    public const string BaseUrl = "baseUrl";
    public const string Url = "url";
    public const string Host = "host";
    public const string Port = "port";
    public const string Security = "security";
    public const string StatusCallbackUrl = "statusCallbackUrl";
    public const string MessagingServiceSid = "messagingServiceSid";
    public const string MessageType = "messageType";
    public const string TemplateName = "templateName";
    public const string LanguageCode = "languageCode";
    public const string PhoneNumberId = "phoneNumberId";
    public const string AppId = "appId";
    public const string Mode = "mode";
    public const string FailFirst = "failFirst";
    public const string LatencyMs = "latencyMs";
    public const string Voice = "voice";
    public const string Language = "language";
    public const string SenderId = "senderId";
}

/// <summary>Keys of provider secrets (encrypted, write-only).</summary>
public static class ProviderSecretNames
{
    public const string Username = "username";
    public const string Password = "password";
    public const string ApiKey = "apiKey";
    public const string AccountSid = "accountSid";
    public const string AuthToken = "authToken";
    public const string AccessToken = "accessToken";
}

/// <summary>HTTP values shared by the HTTP-based adapters.</summary>
public static class ProviderHttpValues
{
    public const string BearerScheme = "Bearer";
    public const string BasicScheme = "Basic";
    public const string BasicCredentialsFormat = "{0}:{1}";
}

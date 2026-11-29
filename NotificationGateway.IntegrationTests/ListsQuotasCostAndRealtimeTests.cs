using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using FluentAssertions;
using Microsoft.AspNetCore.Http.Connections;
using Microsoft.AspNetCore.SignalR.Client;
using Microsoft.Extensions.DependencyInjection;
using Multi_Tenant_Notification_Gateway.Auth;
using Multi_Tenant_Notification_Gateway.Realtime;
using NotificationGateway.Domain.Enums;
using NotificationGateway.Infrastructure.Providers;
using Xunit;

namespace NotificationGateway.IntegrationTests;

/// <summary>Search/filter/paging on list endpoints, quota changes, cost tracking, Arabic/English messages, SSE and hub lifecycle.</summary>
[Collection(GatewayCollection.Name)]
public sealed class ListsQuotasCostAndRealtimeTests(GatewayFactory factory)
{
    private static readonly JsonSerializerOptions Json = GatewayFactory.Json;

    // ------------------------------------------------------------------ search / filter / pagination

    [Fact(DisplayName = "LIST Tenants: search, paging envelope, page-size cap")]
    public async Task TenantsSearchAndPaging()
    {
        var a = await factory.CreateTenantAsync();
        await factory.CreateTenantAsync();
        var admin = factory.SystemAdmin();

        var found = await admin.GetFromJsonAsync<JsonElement>($"/api/admin/tenants?search={a.Code}", Json);
        found.GetProperty("total").GetInt32().Should().Be(1);
        found.GetProperty("items")[0].GetProperty("code").GetString().Should().Be(a.Code);

        var second = await admin.GetFromJsonAsync<JsonElement>("/api/admin/tenants?pageSize=1&page=2&sortBy=code&sortDir=asc", Json);
        second.GetProperty("items").GetArrayLength().Should().Be(1);
        second.GetProperty("page").GetInt32().Should().Be(2);
        second.GetProperty("hasPrevious").GetBoolean().Should().BeTrue();
        second.GetProperty("totalPages").GetInt32().Should().BeGreaterThanOrEqualTo(2);

        var capped = await admin.GetFromJsonAsync<JsonElement>("/api/admin/tenants?pageSize=5000", Json);
        capped.GetProperty("pageSize").GetInt32().Should().Be(200);
    }

    [Fact(DisplayName = "LIST Notifications: search by recipient and filter by channel")]
    public async Task NotificationsSearch()
    {
        var tenant = await factory.CreateTenantAsync();
        await tenant.EnableInAppAsync();
        await TestTenant.ReadAccepted(await tenant.SendAsync(TestTenant.LateArrival(new[] { "InApp" }, new { userId = "alice-77" })));
        await TestTenant.ReadAccepted(await tenant.SendAsync(TestTenant.LateArrival(new[] { "InApp" }, new { userId = "bob-88" })));

        var alice = await tenant.Sender.GetFromJsonAsync<JsonElement>("/api/notifications?search=alice", Json);
        alice.GetProperty("total").GetInt32().Should().Be(1);

        var bob = await tenant.Sender.GetFromJsonAsync<JsonElement>("/api/notifications?recipientUserId=bob-88&channel=InApp", Json);
        bob.GetProperty("total").GetInt32().Should().Be(1);

        var none = await tenant.Sender.GetFromJsonAsync<JsonElement>("/api/notifications?channel=Sms", Json);
        none.GetProperty("total").GetInt32().Should().Be(0);
    }

    [Fact(DisplayName = "LIST Provider configurations, catalog, channels and inbox are paged")]
    public async Task OtherListsArePaged()
    {
        var tenant = await factory.CreateTenantAsync();
        await tenant.EnableInAppAsync();
        await tenant.AddProviderAsync(FakeProvider.KeyFor(NotificationChannel.Sms), new { mode = "success" }, name: "Branch SMS gateway");

        var providers = await tenant.Admin.GetFromJsonAsync<JsonElement>($"{tenant.Base}/providers?search=branch&isShared=false", Json);
        providers.GetProperty("total").GetInt32().Should().Be(1);

        var catalog = await tenant.Admin.GetFromJsonAsync<JsonElement>("/api/providers?channel=Sms&pageSize=2", Json);
        catalog.GetProperty("items").GetArrayLength().Should().BeLessThanOrEqualTo(2);
        catalog.GetProperty("items").EnumerateArray().Should().OnlyContain(p => p.GetProperty("channel").GetString() == "Sms");

        var channels = await tenant.Admin.GetFromJsonAsync<JsonElement>($"{tenant.Base}/channels?isEnabled=true", Json);
        channels.GetProperty("items").EnumerateArray().Select(c => c.GetProperty("channel").GetString()).Should().Contain("InApp");

        await TestTenant.ReadAccepted(await tenant.SendAsync(TestTenant.LateArrival(new[] { "InApp" }, new { userId = "reader" })));
        await factory.DispatchDueAsync();
        var inbox = await tenant.User("reader").GetFromJsonAsync<JsonElement>("/api/me/inbox?search=Ahmed&isRead=false", Json);
        inbox.GetProperty("total").GetInt32().Should().Be(1);
    }

    // ------------------------------------------------------------------ quotas: raise, lower, set, reset, overview

    [Fact(DisplayName = "QUOTA Platform can raise, lower, set and reset a tenant quota; tenant admin cannot")]
    public async Task QuotaAdjustments()
    {
        var tenant = await factory.CreateTenantAsync();
        await tenant.EnableInAppAsync();
        var platform = tenant.PlatformAdmin();
        object Late(string user) => TestTenant.LateArrival(new[] { "InApp" }, new { userId = user });

        var created = await (await platform.PutAsJsonAsync($"{tenant.Base}/quotas", new { channel = "InApp", period = "Daily", limit = 1 }, Json))
            .Content.ReadFromJsonAsync<JsonElement>(Json);
        var quotaId = created.GetProperty("id").GetGuid();

        (await tenant.SendAsync(Late("u1"))).StatusCode.Should().Be(HttpStatusCode.Accepted);
        (await tenant.SendAsync(Late("u2"))).StatusCode.Should().Be((HttpStatusCode)429);

        // raise by 2 -> limit 3, 1 used, 2 remaining
        var raised = await (await platform.PatchAsJsonAsync($"{tenant.Base}/quotas/{quotaId}", new { adjustBy = 2 }, Json))
            .Content.ReadFromJsonAsync<JsonElement>(Json);
        raised.GetProperty("limit").GetInt64().Should().Be(3);
        raised.GetProperty("usedInCurrentPeriod").GetInt64().Should().Be(1);
        raised.GetProperty("remaining").GetInt64().Should().Be(2);
        (await tenant.SendAsync(Late("u3"))).StatusCode.Should().Be(HttpStatusCode.Accepted);

        // lowering below zero is refused; both fields at once is refused
        (await platform.PatchAsJsonAsync($"{tenant.Base}/quotas/{quotaId}", new { adjustBy = -10 }, Json)).StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await platform.PatchAsJsonAsync($"{tenant.Base}/quotas/{quotaId}", new { limit = 5, adjustBy = 1 }, Json)).StatusCode.Should().Be(HttpStatusCode.BadRequest);

        // set below what was used -> exceeded, further sends rejected
        var lowered = await (await platform.PatchAsJsonAsync($"{tenant.Base}/quotas/{quotaId}", new { limit = 1 }, Json))
            .Content.ReadFromJsonAsync<JsonElement>(Json);
        lowered.GetProperty("isExceeded").GetBoolean().Should().BeTrue();
        lowered.GetProperty("remaining").GetInt64().Should().Be(0);
        (await tenant.SendAsync(Late("u4"))).StatusCode.Should().Be((HttpStatusCode)429);

        // reset the current period -> sending works again
        var reset = await (await platform.PostAsync($"{tenant.Base}/quotas/{quotaId}/reset-usage", null)).Content.ReadFromJsonAsync<JsonElement>(Json);
        reset.GetProperty("usedInCurrentPeriod").GetInt64().Should().Be(0);
        (await tenant.SendAsync(Late("u5"))).StatusCode.Should().Be(HttpStatusCode.Accepted);

        // the tenant can read its quota but never change it
        (await tenant.Admin.GetAsync($"{tenant.Base}/quotas/{quotaId}")).StatusCode.Should().Be(HttpStatusCode.OK);
        (await tenant.Admin.PatchAsJsonAsync($"{tenant.Base}/quotas/{quotaId}", new { adjustBy = 100 }, Json)).StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await tenant.Admin.PostAsync($"{tenant.Base}/quotas/{quotaId}/reset-usage", null)).StatusCode.Should().Be(HttpStatusCode.Forbidden);

        // platform overview across tenants
        var overview = await factory.SystemAdmin().GetFromJsonAsync<JsonElement>($"/api/admin/quotas?tenantId={tenant.Id}", Json);
        overview.GetProperty("total").GetInt32().Should().Be(1);
        overview.GetProperty("items")[0].GetProperty("tenantCode").GetString().Should().Be(tenant.Code);
        overview.GetProperty("items")[0].GetProperty("quota").GetProperty("usedInCurrentPeriod").GetInt64().Should().Be(1);
        (await tenant.Admin.GetAsync("/api/admin/quotas")).StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    // ------------------------------------------------------------------ cost

    [Fact(DisplayName = "COST Price is frozen per message, SMS billed per segment, account price beats list price")]
    public async Task CostTracking()
    {
        var admin = factory.SystemAdmin();
        var fakeSms = FakeProvider.KeyFor(NotificationChannel.Sms);

        // invalid prices are refused
        (await admin.PutAsJsonAsync($"/api/providers/{fakeSms}", new { isEnabled = true, estimatedCostPerMessage = -1m, costCurrency = "EGP" }, Json))
            .StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await admin.PutAsJsonAsync($"/api/providers/{fakeSms}", new { isEnabled = true, estimatedCostPerMessage = 0.5m }, Json))
            .StatusCode.Should().Be(HttpStatusCode.BadRequest);

        (await admin.PutAsJsonAsync($"/api/providers/{fakeSms}", new { isEnabled = true, estimatedCostPerMessage = 0.5m, costCurrency = "egp" }, Json))
            .EnsureSuccessStatusCode();
        try
        {
            // Tenant A: catalog price. A 200-char Latin name makes the SMS longer than 160 chars -> 2 segments.
            var a = await factory.CreateTenantAsync();
            await a.UseFakeChainAsync(NotificationChannel.Sms, 3, new { mode = "success" });
            var longSms = new
            {
                notificationType = "attendance.late", templateCode = "ATTENDANCE_LATE", priority = "Normal",
                data = new { EmployeeName = new string('A', 200), CheckInTime = "09:42", Date = "2026-11-29" },
                recipients = new[] { new { userId = "u1", phone = "+201000000001" } },
                channels = new[] { "Sms" }
            };
            var (notificationId, _) = await TestTenant.ReadAccepted(await a.SendAsync(longSms));
            await factory.DispatchDueAsync();

            var attempt = TestTenant.DeliveryOf(await a.GetNotificationAsync(notificationId), "Sms").GetProperty("attempts")[0];
            attempt.GetProperty("billableUnits").GetInt32().Should().Be(2);
            attempt.GetProperty("cost").GetDecimal().Should().Be(1.0m);
            attempt.GetProperty("costCurrency").GetString().Should().Be("EGP");

            // the list price changes afterwards: the past report does not move
            (await admin.PutAsJsonAsync($"/api/providers/{fakeSms}", new { isEnabled = true, estimatedCostPerMessage = 2m, costCurrency = "EGP" }, Json))
                .EnsureSuccessStatusCode();
            var report = await a.Admin.GetFromJsonAsync<JsonElement>($"{a.Base}/reports/cost", Json);
            var row = report.GetProperty("rows").EnumerateArray().Single(r => r.GetProperty("providerKey").GetString() == fakeSms);
            row.GetProperty("currency").GetString().Should().Be("EGP");
            row.GetProperty("acceptedMessages").GetInt32().Should().Be(1);
            row.GetProperty("billableUnits").GetInt32().Should().Be(2);
            row.GetProperty("cost").GetDecimal().Should().Be(1.0m);
            report.GetProperty("totals")[0].GetProperty("cost").GetDecimal().Should().Be(1.0m);

            // Tenant B: its own account has a negotiated price in another currency
            var b = await factory.CreateTenantAsync();
            await b.EnableChannelAsync("Sms", 3);
            var created = await b.Admin.PostAsJsonAsync($"{b.Base}/providers", new
            {
                providerKey = fakeSms, name = "own contract", settings = new { mode = "success" }, secrets = new Dictionary<string, string>(),
                senderIdentity = "TEST", costPerMessage = 0.1m, costCurrency = "USD"
            }, Json);
            created.EnsureSuccessStatusCode();
            var config = await created.Content.ReadFromJsonAsync<JsonElement>(Json);
            config.GetProperty("priceSource").GetString().Should().Be("configuration");
            await b.SetChainAsync("Sms", config.GetProperty("id").GetGuid());

            var (bNotification, _) = await TestTenant.ReadAccepted(await b.SendAsync(longSms));
            await factory.DispatchDueAsync();
            var bAttempt = TestTenant.DeliveryOf(await b.GetNotificationAsync(bNotification), "Sms").GetProperty("attempts")[0];
            bAttempt.GetProperty("cost").GetDecimal().Should().Be(0.2m);
            bAttempt.GetProperty("costCurrency").GetString().Should().Be("USD");
        }
        finally
        {
            await admin.PutAsJsonAsync($"/api/providers/{fakeSms}", new { isEnabled = true, estimatedCostPerMessage = (decimal?)null, costCurrency = (string?)null }, Json);
        }
    }

    // ------------------------------------------------------------------ Arabic / English messages

    [Fact(DisplayName = "I18N Errors come back in Arabic with ?lang=ar or Accept-Language: ar, English by default")]
    public async Task ArabicAndEnglishMessages()
    {
        var tenant = await factory.CreateTenantAsync();
        var body = new { providerKey = "no-such-provider", name = "x", settings = new { }, secrets = new Dictionary<string, string>() };

        var english = await (await tenant.Admin.PostAsJsonAsync($"{tenant.Base}/providers", body, Json)).Content.ReadFromJsonAsync<JsonElement>(Json);
        english.GetProperty("errors").GetProperty("ProviderKey")[0].GetString().Should().Contain("Unknown provider");

        var request = new HttpRequestMessage(HttpMethod.Post, $"{tenant.Base}/providers") { Content = JsonContent.Create(body, options: Json) };
        request.Headers.AcceptLanguage.Add(new StringWithQualityHeaderValue("ar-EG"));
        var arabicResponse = await tenant.Admin.SendAsync(request);
        arabicResponse.Content.Headers.ContentLanguage.Should().Contain("ar");
        var arabic = await arabicResponse.Content.ReadFromJsonAsync<JsonElement>(Json);
        arabic.GetProperty("errors").GetProperty("ProviderKey")[0].GetString().Should().Contain("غير معروف");
        arabic.GetProperty("title").GetString().Should().Be("البيانات غير صحيحة");

        var forbidden = await factory.ClientFor(Guid.NewGuid(), "x", Roles.TenantAdmin).GetAsync("/api/notifications?lang=ar");
        forbidden.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await forbidden.Content.ReadFromJsonAsync<JsonElement>(Json)).GetProperty("detail").GetString().Should().Be("الجهة غير معروفة أو غير مفعّلة.");

        var unauthorized = await factory.CreateClient().GetAsync("/api/notifications?lang=ar");
        unauthorized.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        (await unauthorized.Content.ReadFromJsonAsync<JsonElement>(Json)).GetProperty("title").GetString().Should().Be("غير مصرح");

        var labels = await factory.CreateClient().GetFromJsonAsync<JsonElement>("/api/meta/labels?lang=ar", Json);
        labels.GetProperty("labels").GetProperty("deliveryStatus").GetProperty("Delivered").GetString().Should().Be("تم التسليم");
    }

    // ------------------------------------------------------------------ webhook body handling

    [Fact(DisplayName = "WEBHOOK Invalid UTF-8 body is rejected with 400 before any signature work")]
    public async Task WebhookRejectsInvalidUtf8()
    {
        var content = new ByteArrayContent(new byte[] { 0x7B, 0xC3, 0x28, 0x7D });   // "{" + invalid 2-byte sequence + "}"
        content.Headers.ContentType = new MediaTypeHeaderValue("application/json");
        (await factory.CreateClient().PostAsync("/api/webhooks/fake-sms/any-token", content)).StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    // ------------------------------------------------------------------ real-time: SSE stream and hub lifecycle

    [Fact(DisplayName = "SSE Stream sends ready, then every notification pushed to the user")]
    public async Task ServerSentEvents()
    {
        var tenant = await factory.CreateTenantAsync();
        await tenant.EnableSharedAsync("SignalR", SignalRProvider.Key);

        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(30));
        var token = factory.Token(tenant.Id, "sse-user", Roles.TenantUser);
        var request = new HttpRequestMessage(HttpMethod.Get, $"/api/me/notifications/stream?access_token={token}");
        using var response = await factory.CreateClient().SendAsync(request, HttpCompletionOption.ResponseHeadersRead, timeout.Token);
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        response.Content.Headers.ContentType!.MediaType.Should().Be("text/event-stream");

        using var reader = new StreamReader(await response.Content.ReadAsStreamAsync(timeout.Token));
        async Task<string> NextDataOf(string eventName)
        {
            while (true)
            {
                var line = await reader.ReadLineAsync(timeout.Token) ?? throw new EndOfStreamException();
                if (line != $"event: {eventName}") continue;
                var data = await reader.ReadLineAsync(timeout.Token) ?? throw new EndOfStreamException();
                return data["data: ".Length..];
            }
        }

        JsonDocument.Parse(await NextDataOf("ready")).RootElement.GetProperty("unread").GetInt32().Should().Be(0);

        var (notificationId, _) = await TestTenant.ReadAccepted(await tenant.SendAsync(TestTenant.LateArrival(new[] { "SignalR" }, new { userId = "sse-user" })));
        await factory.DispatchDueAsync();

        var pushed = JsonDocument.Parse(await NextDataOf("notification")).RootElement;
        pushed.GetProperty("notificationId").GetGuid().Should().Be(notificationId);
    }

    [Fact(DisplayName = "HUB Disconnect leaves the group and updates presence")]
    public async Task HubDisconnect()
    {
        var tenant = await factory.CreateTenantAsync();
        var presence = factory.Services.GetRequiredService<UserPresence>();

        var connection = new HubConnectionBuilder()
            .WithUrl(new Uri(factory.Server.BaseAddress, "hubs/notifications"), o =>
            {
                o.HttpMessageHandlerFactory = _ => factory.Server.CreateHandler();
                o.AccessTokenProvider = () => Task.FromResult<string?>(factory.Token(tenant.Id, "hub-user", Roles.TenantUser));
                o.Transports = HttpTransportType.LongPolling;
            })
            .Build();

        await connection.StartAsync();
        presence.OpenConnections(tenant.Id, "hub-user").Should().Be(1);

        await connection.StopAsync();
        await connection.DisposeAsync();

        var deadline = DateTime.UtcNow.AddSeconds(10);
        while (presence.OpenConnections(tenant.Id, "hub-user") != 0 && DateTime.UtcNow < deadline) await Task.Delay(100);
        presence.OpenConnections(tenant.Id, "hub-user").Should().Be(0);
    }
}

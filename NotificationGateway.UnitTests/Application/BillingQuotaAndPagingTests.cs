using FluentAssertions;
using NotificationGateway.Application.Billing;
using NotificationGateway.Application.Common;
using NotificationGateway.Domain.Common;
using NotificationGateway.Domain.Enums;
using NotificationGateway.Domain.Notifications;
using NotificationGateway.Domain.Providers;
using NotificationGateway.Domain.Quotas;
using Xunit;

namespace NotificationGateway.UnitTests.Application;

public sealed class BillableUnitsTests
{
    [Theory]
    [InlineData(1, 1)]
    [InlineData(160, 1)]
    [InlineData(161, 2)]
    [InlineData(306, 2)]
    [InlineData(307, 3)]
    public void Latin_sms_uses_gsm7_segments(int length, int expected) =>
        BillableUnits.SmsSegments(new string('a', length)).Should().Be(expected);

    [Theory]
    [InlineData(70, 1)]
    [InlineData(71, 2)]
    [InlineData(134, 2)]
    [InlineData(135, 3)]
    public void Arabic_sms_uses_ucs2_segments(int length, int expected) =>
        BillableUnits.SmsSegments(new string('ت', length)).Should().Be(expected);

    [Fact]
    public void Gsm7_extension_characters_count_double() =>
        BillableUnits.SmsSegments(new string('€', 80)).Should().Be(1);   // 160 septets

    [Fact]
    public void Other_channels_bill_one_unit_and_internal_channels_are_internal()
    {
        new BillableUnitsCalculator(new IBillableUnitsPolicy[] { new SmsSegmentPolicy() })
            .For(NotificationChannel.Email, new string('x', 5000)).Should().Be(1);
        BillableUnits.IsInternal(NotificationChannel.InApp).Should().BeTrue();
        BillableUnits.IsInternal(NotificationChannel.Sms).Should().BeFalse();
    }
}

public sealed class PricingTests
{
    [Fact]
    public void Currency_is_normalized_to_upper_case() =>
        Pricing.Normalize(0.25m, " egp ").Should().Be(((decimal?)0.25m, "EGP"));

    [Theory]
    [InlineData(-1.0, "EGP", "pricing.negative")]
    [InlineData(1.0, null, "pricing.currency_required")]
    [InlineData(1.0, "EURO", "pricing.currency_invalid")]
    [InlineData(0.0000001, "EGP", "pricing.precision")]
    public void Invalid_prices_are_refused(double cost, string? currency, string code) =>
        FluentActions.Invoking(() => Pricing.Normalize((decimal)cost, currency))
            .Should().Throw<DomainException>().Which.Code.Should().Be(code);

    [Fact]
    public void Currency_without_cost_is_refused() =>
        FluentActions.Invoking(() => Pricing.Normalize(null, "EGP")).Should().Throw<DomainException>();

    [Fact]
    public void Attempt_cost_is_units_times_unit_price_and_free_when_internal()
    {
        var attempt = new DeliveryAttempt(Guid.NewGuid(), Guid.NewGuid(), 1, Guid.NewGuid(), "fake-sms", DateTimeOffset.UtcNow);
        attempt.RecordCost(3, 0.15m, "EGP");
        attempt.Cost.Should().Be(0.45m);
        attempt.CostCurrency.Should().Be("EGP");

        var unpriced = new DeliveryAttempt(Guid.NewGuid(), Guid.NewGuid(), 1, Guid.NewGuid(), "smtp", DateTimeOffset.UtcNow);
        unpriced.RecordCost(1, null, null);
        unpriced.Cost.Should().BeNull();   // unknown, NOT zero
    }
}

public sealed class QuotaLimitTests
{
    [Fact]
    public void Limit_can_be_raised_and_lowered_but_never_below_zero()
    {
        var quota = new NotificationQuota(Guid.NewGuid(), NotificationChannel.Sms, QuotaPeriod.Daily, 100);
        quota.AdjustLimit(50);
        quota.Limit.Should().Be(150);
        quota.AdjustLimit(-150);
        quota.Limit.Should().Be(0);
        FluentActions.Invoking(() => quota.AdjustLimit(-1)).Should().Throw<DomainException>().Which.Code.Should().Be("quota.limit_below_zero");
    }

    [Fact]
    public void Period_end_is_the_next_utc_day_or_month()
    {
        var now = new DateTimeOffset(2026, 12, 31, 22, 15, 0, TimeSpan.Zero);
        NotificationQuota.PeriodEnd(QuotaPeriod.Daily, now).Should().Be(new DateTimeOffset(2027, 1, 1, 0, 0, 0, TimeSpan.Zero));
        NotificationQuota.PeriodEnd(QuotaPeriod.Monthly, now).Should().Be(new DateTimeOffset(2027, 1, 1, 0, 0, 0, TimeSpan.Zero));
        NotificationQuota.PeriodEnd(QuotaPeriod.Monthly, new DateTimeOffset(2026, 2, 10, 0, 0, 0, TimeSpan.Zero))
            .Should().Be(new DateTimeOffset(2026, 3, 1, 0, 0, 0, TimeSpan.Zero));
    }
}

public sealed class PagingTests
{
    private sealed record Row(string Name, int Size);

    private static readonly Row[] Rows = Enumerable.Range(1, 45).Select(i => new Row($"row-{i:D2}", i)).ToArray();

    [Fact]
    public void Pages_are_cut_and_described()
    {
        var page = Rows.ToPaged(new PageQuery { Page = 3, PageSize = 20 });
        page.Items.Should().HaveCount(5);
        page.Total.Should().Be(45);
        page.TotalPages.Should().Be(3);
        page.HasNext.Should().BeFalse();
        page.HasPrevious.Should().BeTrue();
    }

    [Fact]
    public void Page_and_page_size_are_clamped()
    {
        var q = new PageQuery { Page = -4, PageSize = 100_000 };
        q.NormalizedPage.Should().Be(1);
        q.NormalizedPageSize.Should().Be(PageQuery.MaxPageSize);
        new PageQuery { PageSize = 0 }.NormalizedPageSize.Should().Be(PageQuery.DefaultPageSize);
    }

    [Fact]
    public void Sorting_uses_the_whitelist_and_falls_back_to_the_default()
    {
        var fields = PagingExtensions.Fields<Func<Row, object?>>(("name", r => r.Name), ("size", r => r.Size));

        Rows.SortBy(new PageQuery { SortBy = "SIZE", SortDir = "desc" }, fields, "name", false).First().Size.Should().Be(45);
        Rows.SortBy(new PageQuery { SortBy = "DROP TABLE", SortDir = "desc" }, fields, "name", false).First().Name.Should().Be("row-01");
    }

    [Fact]
    public void Search_term_is_trimmed_and_blank_means_no_search()
    {
        new PageQuery { Search = "  ahmed " }.Term.Should().Be("ahmed");
        new PageQuery { Search = "   " }.Term.Should().BeNull();
    }
}

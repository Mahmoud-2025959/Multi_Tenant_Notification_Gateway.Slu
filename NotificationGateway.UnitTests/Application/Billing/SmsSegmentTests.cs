using FluentAssertions;
using NotificationGateway.Application.Billing;
using Xunit;

namespace NotificationGateway.UnitTests.Application.Billing;

/// <summary>
/// Edge cases of <see cref="BillableUnits.SmsSegments"/>: GSM-7 counts septets (160, then 153 per part),
/// anything outside GSM-7 switches the whole message to UCS-2 and counts UTF-16 code units (70, then 67 per part).
/// </summary>
public sealed class SmsSegmentTests
{
    [Theory]
    [InlineData(null, 0)]
    [InlineData("", 0)]
    [InlineData("Hello", 1)]
    [InlineData("Hello World", 1)]
    public void Empty_and_short_messages(string? body, int expected) =>
        BillableUnits.SmsSegments(body).Should().Be(expected);

    [Theory]
    [InlineData(160, 1)]
    [InlineData(161, 2)]
    [InlineData(306, 2)]
    [InlineData(307, 3)]
    [InlineData(459, 3)]
    [InlineData(460, 4)]
    public void Gsm7_segment_boundaries(int length, int expected) =>
        BillableUnits.SmsSegments(new string('a', length)).Should().Be(expected);

    [Theory]
    [InlineData(80, 1)]   // 160 septets
    [InlineData(81, 2)]   // 162 septets
    public void Extension_characters_take_two_septets(int count, int expected) =>
        BillableUnits.SmsSegments(new string('^', count)).Should().Be(expected);

    [Fact]
    public void One_extension_character_can_push_a_full_message_into_a_second_segment() =>
        BillableUnits.SmsSegments(new string('a', 159) + "^").Should().Be(2);   // 161 septets

    [Theory]
    [InlineData(70, 1)]
    [InlineData(71, 2)]
    [InlineData(134, 2)]
    [InlineData(135, 3)]
    [InlineData(201, 3)]
    [InlineData(202, 4)]
    public void Ucs2_segment_boundaries(int length, int expected) =>
        BillableUnits.SmsSegments(new string('ع', length)).Should().Be(expected);

    [Theory]
    [InlineData(35, 1)]   // 70 UTF-16 code units
    [InlineData(36, 2)]   // 72 UTF-16 code units
    public void Emoji_count_as_two_utf16_code_units(int emojiCount, int expected) =>
        BillableUnits.SmsSegments(string.Concat(Enumerable.Repeat("😀", emojiCount))).Should().Be(expected);

    [Fact]
    public void One_arabic_character_switches_the_whole_message_to_ucs2()
    {
        // 71 characters: 1 segment in GSM-7, but 2 in UCS-2. Getting 2 proves the encoding switched.
        var body = new string('a', 70) + "م";

        BillableUnits.SmsSegments(body).Should().Be(2);
    }

    [Fact]
    public void Line_breaks_are_gsm7() =>
        BillableUnits.SmsSegments(new string('a', 158) + "\r\n").Should().Be(1);   // 160 septets, still one segment

    [Fact]
    public void A_combining_accent_is_not_gsm7()
    {
        // "e" + U+0301 (combining acute) x 36 = 72 code units: 1 segment if it were GSM-7, 2 in UCS-2.
        var body = string.Concat(Enumerable.Repeat("é", 36));

        BillableUnits.SmsSegments(body).Should().Be(2);
    }
}

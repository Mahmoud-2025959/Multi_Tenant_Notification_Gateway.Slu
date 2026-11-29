using NotificationGateway.Application.Billing;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Xunit;

namespace NotificationGateway.UnitTests.Domain
{
    public class BillableUnitsTests
    {
        [Theory]
        [InlineData(null, 0)]
        [InlineData("", 0)]
        [InlineData("Hello", 1)]
        [InlineData("Hello World", 1)]
        public void SmsSegments_ShouldHandleEmptyAndShortMessages(
            string? body,
            int expected)
        {
            var result = BillableUnits.SmsSegments(body);

            Assert.Equal(expected, result);
        }

        [Theory]
        [InlineData(160, 1)]
        [InlineData(161, 2)]
        [InlineData(306, 2)]
        [InlineData(307, 3)]
        [InlineData(459, 3)]
        [InlineData(460, 4)]
        public void SmsSegments_ShouldCalculateGsm7Segments(
            int length,
            int expected)
        {
            var body = new string('a', length);

            var result = BillableUnits.SmsSegments(body);

            Assert.Equal(expected, result);
        }

        [Theory]
        [InlineData(80, 1)]
        [InlineData(81, 2)]
        public void SmsSegments_ShouldCountExtensionCharactersAsTwoSeptets(
            int count,
            int expected)
        {
            var body = new string('^', count);

            var result = BillableUnits.SmsSegments(body);

            Assert.Equal(expected, result);
        }

        [Fact]
        public void SmsSegments_ShouldHandleMixedBasicAndExtensionCharacters()
        {
            var body = new string('a', 159) + "^";

            var result = BillableUnits.SmsSegments(body);

            Assert.Equal(2, result);
        }

        [Theory]
        [InlineData(70, 1)]
        [InlineData(71, 2)]
        [InlineData(134, 2)]
        [InlineData(135, 3)]
        [InlineData(201, 3)]
        [InlineData(202, 4)]
        public void SmsSegments_ShouldCalculateUnicodeSegments(
            int length,
            int expected)
        {
            var body = new string('ع', length);

            var result = BillableUnits.SmsSegments(body);

            Assert.Equal(expected, result);
        }

        [Theory]
        [InlineData(35, 1)]
        [InlineData(36, 2)]
        public void SmsSegments_ShouldCountEmojiUsingUtf16CodeUnits(
            int emojiCount,
            int expected)
        {
            var body = string.Concat(
                Enumerable.Repeat("😀", emojiCount));

            var result = BillableUnits.SmsSegments(body);

            Assert.Equal(expected, result);
        }

        [Fact]
        public void SmsSegments_ShouldUseUnicodeForMixedArabicAndEnglish()
        {
            var body = "Hello مرحبا";

            var result = BillableUnits.SmsSegments(body);

            Assert.Equal(1, result);
        }

        [Fact]
        public void SmsSegments_ShouldHandleNewLineCharacters()
        {
            var body = "Hello\r\nWorld";

            var result = BillableUnits.SmsSegments(body);

            Assert.Equal(1, result);
        }

        [Fact]
        public void SmsSegments_ShouldUseUnicodeForCombiningCharacters()
        {
            var body = "e\u0301";

            var result = BillableUnits.SmsSegments(body);

            Assert.Equal(1, result);
        }
    }
}

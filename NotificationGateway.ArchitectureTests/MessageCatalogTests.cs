using System.Reflection;
using System.Text.RegularExpressions;
using FluentAssertions;
using Multi_Tenant_Notification_Gateway.Localization;
using NotificationGateway.Application.Common;
using NotificationGateway.Domain.Common;
using Xunit;

namespace NotificationGateway.ArchitectureTests;

/// <summary>
/// Guards the message catalog: every user-facing message has Arabic, Arabic never asks for a value English does not
/// pass, and no exception in the production code is built from an inline string.
/// </summary>
public sealed partial class MessageCatalogTests
{
    /// <summary>Catalog classes whose messages reach API callers.</summary>
    private static readonly Type[] UserFacingCatalogs = { typeof(DomainMessages), typeof(AppMessages), typeof(ApiMessages) };

    /// <summary>Stored delivery reasons are history for operators, kept in English on purpose.</summary>
    private static readonly Type[] EnglishOnly = { typeof(DomainMessages.Reasons), typeof(AppMessages.Reasons) };

    public static IEnumerable<object[]> UserFacingMessages() =>
        UserFacingCatalogs.SelectMany(AllMessages)
            .Where(m => !EnglishOnly.Contains(m.Owner))
            .Select(m => new object[] { m.Owner.Name + "." + m.Name, m.Message });

    [Theory]
    [MemberData(nameof(UserFacingMessages))]
    public void Every_user_facing_message_has_arabic(string name, CatalogMessage message) =>
        ArabicCatalog.Messages.Should().ContainKey(message.Code, $"{name} ({message.Code}) has no Arabic text");

    [Theory]
    [MemberData(nameof(UserFacingMessages))]
    public void Arabic_uses_only_placeholders_the_english_template_has(string name, CatalogMessage message)
    {
        if (!ArabicCatalog.Messages.TryGetValue(message.Code, out var arabic)) return;
        Placeholders(arabic).Should().BeSubsetOf(Placeholders(message.Template), $"{name} ({message.Code})");
    }

    [Fact]
    public void Arabic_formats_with_the_english_arguments()
    {
        foreach (var message in UserFacingCatalogs.SelectMany(AllMessages).Select(m => m.Message))
        {
            var arguments = Enumerable.Repeat<object?>("x", Placeholders(message.Template).Count + 1).ToArray();
            FluentActions.Invoking(() => message.Format(arguments)).Should().NotThrow(message.Code);
            if (ArabicCatalog.Messages.TryGetValue(message.Code, out var arabic))
                FluentActions.Invoking(() => string.Format(arabic, arguments)).Should().NotThrow(message.Code);
        }
    }

    [Fact]
    public void Message_codes_are_not_reused_for_different_meanings()
    {
        // The only shared code is the refused delivery state transition (same meaning, different verb).
        var duplicates = UserFacingCatalogs.SelectMany(AllMessages)
            .GroupBy(m => m.Message.Code)
            .Where(g => g.Select(x => x.Owner).Distinct().Count() > 1 || (g.Count() > 1 && g.Key != "delivery.invalid_transition"))
            .Select(g => g.Key)
            .ToList();
        duplicates.Should().BeEmpty();
    }

    [Fact]
    public void No_exception_is_built_from_an_inline_message()
    {
        var root = SolutionRoot();
        var offenders = Directory.EnumerateFiles(root, "*.cs", SearchOption.AllDirectories)
            .Where(f => !f.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}")
                        && !f.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}")
                        && !Path.GetFileName(Path.GetDirectoryName(f)!).EndsWith("Tests", StringComparison.Ordinal)
                        && !f.Contains("Tests" + Path.DirectorySeparatorChar))
            .SelectMany(f => File.ReadLines(f).Select((line, i) => (File: f, Line: i + 1, Text: line)))
            .Where(l => InlineExceptionMessage().IsMatch(l.Text))
            .Select(l => $"{Path.GetRelativePath(root, l.File)}:{l.Line}")
            .ToList();
        offenders.Should().BeEmpty("exception messages come from a catalog class");
    }

    private static IEnumerable<(Type Owner, string Name, CatalogMessage Message)> AllMessages(Type catalog) =>
        catalog.GetFields(BindingFlags.Public | BindingFlags.Static)
            .Where(f => f.FieldType == typeof(CatalogMessage))
            .Select(f => (catalog, f.Name, (CatalogMessage)f.GetValue(null)!))
            .Concat(catalog.GetNestedTypes(BindingFlags.Public).SelectMany(AllMessages));

    private static HashSet<string> Placeholders(string text) =>
        PlaceholderPattern().Matches(text).Select(m => m.Groups[1].Value).ToHashSet();

    private static string SolutionRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !dir.EnumerateFiles("*.sln").Any()) dir = dir.Parent;
        return dir?.FullName ?? throw new InvalidOperationException("Solution folder not found.");
    }

    [GeneratedRegex(@"\{(\d+)(?::[^}]*)?\}")]
    private static partial Regex PlaceholderPattern();

    // "throw new XxxException(\"..." or "throw new XxxException($\"..."
    [GeneratedRegex(@"throw new \w+Exception\(\$?""")]
    private static partial Regex InlineExceptionMessage();
}

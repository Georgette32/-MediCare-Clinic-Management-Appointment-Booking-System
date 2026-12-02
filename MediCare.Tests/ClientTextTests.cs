using System.Text.RegularExpressions;

namespace MediCare.Tests;

/// <summary>
/// Guards the browser-side Arabic table: every English text the page scripts pass to <c>mcT("…")</c> has an Arabic entry in
/// <c>wwwroot/js/i18n.js</c>, keys are written as plain strings (so this check can see them), and placeholders survive translation.
/// </summary>
public sealed partial class ClientTextTests
{
    private static readonly string[] Scripts = ["site.js", "verify-email.js"];

    [Fact]
    public void Every_text_the_scripts_show_has_an_arabic_entry()
    {
        var table = ArabicTable();
        var missing = new SortedSet<string>(StringComparer.Ordinal);

        foreach (var script in Scripts)
            foreach (var key in KeysUsedBy(script))
                if (!table.ContainsKey(key))
                    missing.Add($"{script}: {key}");

        Assert.True(missing.Count == 0, "Missing Arabic entries in i18n.js:\n" + string.Join("\n", missing));
    }

    [Fact]
    public void Every_mcT_call_in_the_scripts_starts_with_a_plain_string()
    {
        var offenders = new List<string>();
        foreach (var script in Scripts)
        {
            var source = Js(script);
            var calls = CallRegex().Matches(source).Count;
            var literal = KeyRegex().Matches(source).Count;
            if (calls != literal)
                offenders.Add($"{script}: {calls} mcT calls, {literal} with a double-quoted string first");
        }

        Assert.True(offenders.Count == 0, "mcT must be called with a double-quoted English string so the table can be checked:\n" + string.Join("\n", offenders));
    }

    [Fact]
    public void The_arabic_table_has_no_unused_empty_or_untranslated_entries()
    {
        var used = Scripts.SelectMany(KeysUsedBy).ToHashSet(StringComparer.Ordinal);
        var problems = new List<string>();

        foreach (var (key, value) in ArabicTable())
        {
            if (!used.Contains(key)) problems.Add($"unused: {key}");
            if (string.IsNullOrWhiteSpace(value)) problems.Add($"empty: {key}");
            else if (value == key) problems.Add($"untranslated: {key}");
            else if (!Placeholders(key).SequenceEqual(Placeholders(value))) problems.Add($"placeholders differ: {key} => {value}");
        }

        Assert.True(problems.Count == 0, string.Join("\n", problems));
    }

    [Fact]
    public void I18n_is_loaded_before_site_js_in_both_layouts()
    {
        foreach (var layout in new[] { "_Layout.cshtml", "_PrintLayout.cshtml" })
        {
            var html = File.ReadAllText(Path.Combine(WebRoot(), "Views", "Shared", layout));
            var i18n = html.IndexOf("~/js/i18n.js", StringComparison.Ordinal);
            var site = html.IndexOf("~/js/site.js", StringComparison.Ordinal);
            Assert.True(i18n >= 0 && site > i18n, $"{layout} must load i18n.js before site.js");
        }

        var verify = File.ReadAllText(Path.Combine(WebRoot(), "Views", "Account", "VerifyEmail.cshtml"));
        Assert.Contains("~/js/verify-email.js", verify, StringComparison.Ordinal);   // after the layout's scripts, so mcT already exists
    }

    private static HashSet<string> KeysUsedBy(string script) =>
        KeyRegex().Matches(Js(script)).Select(match => Unescape(match.Groups[1].Value)).ToHashSet(StringComparer.Ordinal);

    private static Dictionary<string, string> ArabicTable()
    {
        var source = Js("i18n.js");
        var start = source.IndexOf("var AR = {", StringComparison.Ordinal);
        var end = source.IndexOf("};", start, StringComparison.Ordinal);
        Assert.True(start >= 0 && end > start, "i18n.js must declare `var AR = { … };`");

        var table = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (Match entry in EntryRegex().Matches(source[start..end]))
        {
            var key = Unescape(entry.Groups[1].Value);
            Assert.True(table.TryAdd(key, Unescape(entry.Groups[2].Value)), $"Duplicate key in i18n.js: {key}");
        }
        return table;
    }

    private static string Unescape(string text) => text.Replace("\\\"", "\"", StringComparison.Ordinal);

    private static List<string> Placeholders(string text) =>
        PlaceholderRegex().Matches(text).Select(match => match.Value).Distinct().Order(StringComparer.Ordinal).ToList();

    private static string Js(string name) => File.ReadAllText(Path.Combine(WebRoot(), "wwwroot", "js", name));

    private static string WebRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null)
        {
            var candidate = Path.Combine(directory.FullName, "MediCare.Web", "MediCare.Web.csproj");
            if (File.Exists(candidate))
                return Path.Combine(directory.FullName, "MediCare.Web");
            directory = directory.Parent;
        }

        throw new InvalidOperationException("MediCare.Web was not found above the test output folder.");
    }

    [GeneratedRegex(@"\bmcT\(\s*""((?:[^""\\]|\\.)*)""")]
    private static partial Regex KeyRegex();

    [GeneratedRegex(@"\bmcT\(")]
    private static partial Regex CallRegex();

    [GeneratedRegex(@"^\s*""((?:[^""\\]|\\.)*)""\s*:\s*""((?:[^""\\]|\\.)*)""\s*,?\s*$", RegexOptions.Multiline)]
    private static partial Regex EntryRegex();

    [GeneratedRegex(@"\{\d+\}")]
    private static partial Regex PlaceholderRegex();
}

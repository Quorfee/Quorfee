// SPDX-FileCopyrightText: 2026 David Billingham (Quorfee)
//
// SPDX-License-Identifier: MPL-2.0

using System.Text;
using System.Text.RegularExpressions;

namespace Quorfee.Core.Suites;

/// <summary>
/// The capability bindings in a profile's <c>adapters</c> field, and whether the profile is set up (contracts/profile,
/// <c>profile/2</c>, or <c>profile/1</c> written before it). A profile that isn't set up yet may hold only the bindings <c>quorfee init</c> provisioned with
/// (the contract's rule 5); the setup interview keeps them when it writes the rest.
/// </summary>
public static partial class ProfileBindings
{
    /// <summary>The capability whose binding is the suite repository's.</summary>
    public const string Repository = "repository";

    /// <summary>The body of a profile that holds only bindings, for people.</summary>
    public const string NotSetUpBody =
        "# Profile\n\n" +
        "Not set up yet. Quorfee's setup interview will write the owner's profile here: how the suite is governed, " +
        "who fills each role, who holds each gate's responsibility, and which technology adapters the suite uses. " +
        "The adapter above is the one `quorfee init` made the suite repository with; the interview keeps it.\n";

    /// <summary>Whether a profile document is set up: it has front matter with an <c>interview</c> field.</summary>
    public static bool IsSetUp(string document) => FrontMatterLines(document)?.Any(l => l.StartsWith("interview:", StringComparison.Ordinal)) ?? false;

    /// <summary>Whether a profile document holds front matter, but isn't set up: the bindings <c>init</c> wrote.</summary>
    public static bool IsBindingsOnly(string document) =>
        FrontMatterLines(document) is { } lines && lines.All(l => l.Length == 0 || l.StartsWith(' ') || l.StartsWith("format:", StringComparison.Ordinal) || l.TrimEnd() == "adapters:");

    /// <summary>The bindings in a profile document, by capability. Empty when it has none or no front matter.</summary>
    public static IReadOnlyDictionary<string, string> Read(string document)
    {
        var bindings = new SortedDictionary<string, string>(StringComparer.Ordinal);
        var lines = FrontMatterLines(document);
        if (lines is null)
        {
            return bindings;
        }

        var inAdapters = false;
        foreach (var line in lines)
        {
            if (!line.StartsWith(' '))
            {
                inAdapters = line.TrimEnd() == "adapters:";
                continue;
            }

            if (inAdapters && Binding().Match(line) is { Success: true } m)
            {
                bindings[m.Groups[1].Value] = m.Groups[2].Value.Trim().Trim('"', '\'');
            }
        }

        return bindings;
    }

    /// <summary>A profile that isn't set up yet, holding only these bindings.</summary>
    public static string RenderBindingsOnly(IReadOnlyDictionary<string, string> bindings)
    {
        var text = new StringBuilder("---\nformat: profile/2\nadapters:\n");
        foreach (var (capability, adapter) in bindings.OrderBy(b => b.Key, StringComparer.Ordinal))
        {
            text.Append("  ").Append(capability).Append(": ").Append(FrontMatter.Quote(adapter)).Append('\n');
        }

        return text.Append("---\n").Append(NotSetUpBody).ToString();
    }

    /// <summary>
    /// The profile document with <paramref name="capability"/> bound to <paramref name="adapter"/>, and nothing else
    /// changed: the binding's line is replaced, or added to <c>adapters</c>, which is added if there is none.
    /// </summary>
    public static string WithBinding(string document, string capability, string adapter)
    {
        var line = $"  {capability}: {FrontMatter.Quote(adapter)}";
        if (!FrontMatter.StartsWithFence(document))
        {
            return RenderBindingsOnly(new Dictionary<string, string> { [capability] = adapter });
        }

        var newline = document.Contains("\r\n", StringComparison.Ordinal) ? "\r\n" : "\n";
        var lines = document.Replace("\r\n", "\n", StringComparison.Ordinal).Split('\n').ToList();
        var end = lines.IndexOf("---", 1);
        if (end < 0)
        {
            return document;
        }

        var adapters = lines.FindIndex(1, end - 1, l => l.TrimEnd() == "adapters:");
        if (adapters < 0)
        {
            lines.InsertRange(end, ["adapters:", line]);
            return string.Join(newline, lines);
        }

        var block = adapters + 1;
        while (block < end && lines[block].StartsWith(' '))
        {
            if (Binding().Match(lines[block]) is { Success: true } m && m.Groups[1].Value == capability)
            {
                lines[block] = line;
                return string.Join(newline, lines);
            }

            block++;
        }

        lines.Insert(block, line);
        return string.Join(newline, lines);
    }

    private static List<string>? FrontMatterLines(string document)
    {
        if (!FrontMatter.StartsWithFence(document))
        {
            return null;
        }

        var lines = document.Replace("\r\n", "\n", StringComparison.Ordinal).Split('\n');
        var end = Array.IndexOf(lines, "---", 1);
        return end < 0 ? null : lines[1..end].ToList();
    }

    [GeneratedRegex("^ +([a-z][a-z0-9-]*): *(\\S.*)$", RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 1000)]
    private static partial Regex Binding();
}

// SPDX-FileCopyrightText: 2026 David Billingham (Quorfee)
//
// SPDX-License-Identifier: MPL-2.0

using System.Text.Json;
using System.Text.RegularExpressions;

namespace Quorfee.Core.Suites;

/// <summary>
/// The suite description contract's fixed parts (contracts/suite, format suite/1), read from its schema built into
/// the core, so the schema stays the source of truth (ADR 0001, rule 1).
/// </summary>
public static class SuiteContract
{
    /// <summary>The suite description's file name, at the root of a suite repository (ADR 0009).</summary>
    public const string FileName = "suite.md";

    /// <summary>The version a new suite starts at.</summary>
    public const string FirstVersion = "0.1.0";

    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(1);
    private static readonly Lazy<Rules> Loaded = new(Load);

    /// <summary>The value of the front matter's <c>format</c> field, <c>suite/1</c>.</summary>
    public static string Format => Loaded.Value.Format;

    /// <summary>The longest id the contract allows.</summary>
    public static int IdMaxLength => Loaded.Value.Id.MaxLength;

    public static bool IsId(string value) => Loaded.Value.Id.Allows(value);

    public static bool IsName(string value) => Loaded.Value.Name.Allows(value);

    public static bool IsVersion(string value) => Loaded.Value.Version.Allows(value);

    /// <summary>Whether a standalone app's <c>location</c> is allowed (M2-07): one line, of at most the contract's length.</summary>
    public static bool IsLocation(string value) => Loaded.Value.Location.Allows(value);

    private static Rules Load()
    {
        using var stream = typeof(SuiteContract).Assembly.GetManifestResourceStream("contracts/suite/suite.schema.json")
            ?? throw new InvalidOperationException("The suite contract's schema isn't built into the core.");
        using var schema = JsonDocument.Parse(stream);
        var properties = schema.RootElement.GetProperty("properties");
        Rule Make(JsonElement e) => new(
            new Regex(e.GetProperty("pattern").GetString()!, RegexOptions.CultureInvariant, Timeout),
            e.TryGetProperty("minLength", out var min) ? min.GetInt32() : 0,
            e.TryGetProperty("maxLength", out var max) ? max.GetInt32() : int.MaxValue);

        return new Rules(
            properties.GetProperty("format").GetProperty("const").GetString()!,
            Make(properties.GetProperty("id")),
            Make(properties.GetProperty("name")),
            Make(properties.GetProperty("version")),
            Make(properties.GetProperty("apps").GetProperty("items").GetProperty("properties").GetProperty("location")));
    }

    private sealed record Rule(Regex Pattern, int MinLength, int MaxLength)
    {
        // JSON Schema counts a string's length in Unicode code points, not UTF-16 units. The pattern must match the
        // whole value, so .NET's "$", which matches before a final line break, can't let one through.
        public bool Allows(string value)
        {
            var length = value.EnumerateRunes().Count();
            if (length < MinLength || length > MaxLength)
            {
                return false;
            }

            var match = Pattern.Match(value);
            return match.Success && match.Index == 0 && match.Length == value.Length;
        }
    }

    private sealed record Rules(string Format, Rule Id, Rule Name, Rule Version, Rule Location);
}

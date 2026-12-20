// SPDX-FileCopyrightText: 2026 David Billingham (Quorfee)
//
// SPDX-License-Identifier: MPL-2.0

using System.Text.Json;
using System.Text.RegularExpressions;

namespace Quorfee.Core.Apps;

/// <summary>
/// The app description and inherited copy contracts' fixed parts (contracts/app, formats app/1 and inherited/1), read
/// from their schemas built into the core, so the schemas stay the source of truth (ADR 0001, rule 1).
/// </summary>
public static class AppContract
{
    /// <summary>An app's description, at the app's root (ADR 0009).</summary>
    public const string FileName = "app.md";

    /// <summary>Where a standalone app keeps its pinned copy of what it inherits, from the app's root.</summary>
    public const string InheritedFolder = ".quorfee/inherited";

    /// <summary>The inherited copy's stamp, in <see cref="InheritedFolder"/>.</summary>
    public const string StampName = "inherited.json";

    /// <summary>Where a suite keeps the apps inside it, one folder per app, named after its id.</summary>
    public const string AppsFolder = "apps";

    /// <summary>The folders an app adds to what it inherits: never a replacement (ADR 0009).</summary>
    public static readonly IReadOnlyList<string> AddedKinds = ["rules", "roles", "responsibilities", "skills"];

    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(1);
    private static readonly Lazy<Rules> Loaded = new(Load);

    /// <summary>The value of <c>app.md</c>'s <c>format</c> field, <c>app/1</c>.</summary>
    public static string Format => Loaded.Value.Format;

    /// <summary>The value of the stamp's <c>format</c> field, <c>inherited/1</c>.</summary>
    public static string StampFormat => Loaded.Value.StampFormat;

    public static bool IsId(string value) => Loaded.Value.Id.Allows(value);

    public static bool IsLine(string value) => Loaded.Value.Line.Allows(value);

    public static bool IsVersion(string value) => Loaded.Value.Version.Allows(value);

    /// <summary>Whether a path may be in an inherited copy: one of the kinds an app inherits, at its path in the suite.</summary>
    public static bool IsInheritedPath(string value) => Loaded.Value.InheritedPath.Allows(value);

    public static bool IsSha256(string value) => Loaded.Value.Sha256.Allows(value);

    public static bool IsSource(string value) => Loaded.Value.Source.Allows(value);

    private static Rules Load()
    {
        using var app = Schema("contracts/app/app.schema.json");
        using var stamp = Schema("contracts/app/inherited.schema.json");
        var defs = app.RootElement.GetProperty("$defs");
        var stampDefs = stamp.RootElement.GetProperty("$defs");
        return new Rules(
            app.RootElement.GetProperty("properties").GetProperty("format").GetProperty("const").GetString()!,
            stamp.RootElement.GetProperty("properties").GetProperty("format").GetProperty("const").GetString()!,
            Make(defs.GetProperty("id")),
            Make(defs.GetProperty("line")),
            Make(defs.GetProperty("version")),
            Make(stampDefs.GetProperty("file").GetProperty("properties").GetProperty("path")),
            Make(stampDefs.GetProperty("hash")),
            Make(stamp.RootElement.GetProperty("properties").GetProperty("source")));
    }

    private static JsonDocument Schema(string name)
    {
        using var stream = typeof(AppContract).Assembly.GetManifestResourceStream(name)
            ?? throw new InvalidOperationException($"The schema {name} isn't built into the core.");
        return JsonDocument.Parse(stream);
    }

    private static Rule Make(JsonElement e) => new(
        new Regex(e.GetProperty("pattern").GetString()!, RegexOptions.CultureInvariant, Timeout),
        e.TryGetProperty("minLength", out var min) ? min.GetInt32() : 0,
        e.TryGetProperty("maxLength", out var max) ? max.GetInt32() : int.MaxValue);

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

    private sealed record Rules(string Format, string StampFormat, Rule Id, Rule Line, Rule Version, Rule InheritedPath, Rule Sha256, Rule Source);
}

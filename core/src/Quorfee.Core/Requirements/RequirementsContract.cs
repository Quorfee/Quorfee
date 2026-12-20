// SPDX-FileCopyrightText: 2026 David Billingham (Quorfee)
//
// SPDX-License-Identifier: MPL-2.0

using System.Text.Json;
using System.Text.RegularExpressions;

namespace Quorfee.Core.Requirements;

/// <summary>
/// The fixed parts of the requirements language contract (contracts/requirements, format requirements/1), read from
/// its schema built into the core, so the schema stays the source of truth (ADR 0001, rule 1).
/// </summary>
public static class RequirementsContract
{
    /// <summary>
    /// The full language version the core reads requirements into. The schema fixes only its major version; the minor
    /// version is the contract's (contracts/requirements/README.md, "Versions").
    /// </summary>
    public const string Language = "1.0";

    /// <summary>Where an app's requirements are, relative to the app's root (ADR 0009).</summary>
    public const string Folder = "requirements";

    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(1);
    private static readonly Lazy<Rules> Loaded = new(Load);

    /// <summary>The documents' <c>format</c>, <c>requirements/1</c>, the schema's <c>$id</c> without its prefix.</summary>
    public static string Format => Loaded.Value.Format;

    /// <summary>The kinds of detail, as the model names them.</summary>
    public static IReadOnlyList<string> Kinds => Loaded.Value.Kinds;

    /// <summary>A name, as people see it: one line.</summary>
    public static bool IsLine(string value) => Loaded.Value.Line.Allows(value);

    /// <summary>One statement in the users' words, on one line.</summary>
    public static bool IsStatement(string value) => Loaded.Value.Statement.Allows(value);

    /// <summary>Paragraphs in the users' words.</summary>
    public static bool IsProse(string value) => Loaded.Value.Prose.Allows(value);

    /// <summary>A thing's id, <c>THING-&lt;words&gt;</c>.</summary>
    public static bool IsThingId(string value) => Loaded.Value.ThingId.Allows(value);

    /// <summary>A detail's id, <c>&lt;thing words&gt;.&lt;words&gt;</c>.</summary>
    public static bool IsDetailId(string value) => Loaded.Value.DetailId.Allows(value);

    /// <summary>A rule of its own's id, <c>RULE-&lt;words&gt;</c>.</summary>
    public static bool IsRuleId(string value) => Loaded.Value.RuleId.Allows(value);

    /// <summary>A person's id, <c>PERSON-&lt;words&gt;</c>.</summary>
    public static bool IsPersonId(string value) => Loaded.Value.PersonId.Allows(value);

    /// <summary>A need's id, <c>NEED-&lt;words&gt;</c>.</summary>
    public static bool IsNeedId(string value) => Loaded.Value.NeedId.Allows(value);

    /// <summary>A screen's id, <c>SCREEN-&lt;words&gt;</c>.</summary>
    public static bool IsScreenId(string value) => Loaded.Value.ScreenId.Allows(value);

    private static Rules Load()
    {
        using var stream = typeof(RequirementsContract).Assembly.GetManifestResourceStream("contracts/requirements/requirements.schema.json")
            ?? throw new InvalidOperationException("The requirements schema isn't built into the core.");
        using var schema = JsonDocument.Parse(stream);
        var root = schema.RootElement;
        var defs = root.GetProperty("$defs");

        static Rule Make(JsonElement e) => new(
            new Regex(e.GetProperty("pattern").GetString()!, RegexOptions.CultureInvariant, Timeout),
            e.TryGetProperty("minLength", out var min) ? min.GetInt32() : 0,
            e.TryGetProperty("maxLength", out var max) ? max.GetInt32() : int.MaxValue);

        static Rule Id(JsonElement e) => Make(e.GetProperty("properties").GetProperty("id"));

        const string Prefix = "urn:quorfee:contract:";
        var id = root.GetProperty("$id").GetString()!;
        return new Rules(
            id.StartsWith(Prefix, StringComparison.Ordinal) ? id[Prefix.Length..] : id,
            [.. defs.GetProperty("detail").GetProperty("properties").GetProperty("kind").GetProperty("enum").EnumerateArray().Select(v => v.GetString()!)],
            Make(defs.GetProperty("line")),
            Make(defs.GetProperty("statement")),
            Make(defs.GetProperty("prose")),
            Make(defs.GetProperty("thing-id")),
            Make(defs.GetProperty("detail-id")),
            Make(defs.GetProperty("rule-id")),
            Id(defs.GetProperty("person")),
            Id(defs.GetProperty("need")),
            Id(defs.GetProperty("screen")));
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

    private sealed record Rules(
        string Format,
        IReadOnlyList<string> Kinds,
        Rule Line,
        Rule Statement,
        Rule Prose,
        Rule ThingId,
        Rule DetailId,
        Rule RuleId,
        Rule PersonId,
        Rule NeedId,
        Rule ScreenId);
}

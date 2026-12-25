// SPDX-FileCopyrightText: 2026 David Billingham (Quorfee)
//
// SPDX-License-Identifier: MPL-2.0

using System.Text.Json;
using System.Text.RegularExpressions;

namespace Quorfee.Core.Governance;

/// <summary>
/// The fixed parts of the Change record contract (contracts/change, format change/1), the decision record contract
/// and the decision log contract (contracts/decision, formats decision/1 and decision-log/2, and decision-log/1 for the
/// lines written before it), read from their schemas
/// built into the core, so the schemas stay the source of truth (ADR 0001, rule 1).
/// </summary>
public static class GovernanceContract
{
    /// <summary>Where a repository's Change records are, relative to its root (ADR 0009).</summary>
    public const string ChangesFolder = "changes";

    /// <summary>Where a repository's decision records and its log are, relative to its root (ADR 0009).</summary>
    public const string DecisionsFolder = "decisions";

    /// <summary>The decision log, relative to the repository's root.</summary>
    public const string LogPath = "decisions/log.jsonl";

    /// <summary>The record kinds a log entry names.</summary>
    public const string Change = "change";

    /// <summary>The record kinds a log entry names.</summary>
    public const string Decision = "decision";

    /// <summary>The log event that says a record, or an earlier version of it, was purged (M2-09, ADR 0013). It changes no status.</summary>
    public const string Purged = "purged";

    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(1);
    private static readonly Lazy<Rules> Loaded = new(Load);

    /// <summary>A Change record's <c>format</c>, <c>change/1</c>.</summary>
    public static string ChangeFormat => Loaded.Value.ChangeFormat;

    /// <summary>A decision record's <c>format</c>, <c>decision/1</c>.</summary>
    public static string DecisionFormat => Loaded.Value.DecisionFormat;

    /// <summary>A log entry's <c>format</c>, <c>decision-log/2</c>.</summary>
    public static string LogFormat => Loaded.Value.LogFormat;

    /// <summary>The <c>format</c> of an entry written before <c>decision-log/2</c>, <c>decision-log/1</c>.</summary>
    public static string LogFormat1 => Loaded.Value.LogFormat1;

    /// <summary>A Change's statuses, in the order the contract gives them.</summary>
    public static IReadOnlyList<string> ChangeStatuses => Loaded.Value.ChangeStatuses;

    /// <summary>A decision's statuses, in the order the contract gives them.</summary>
    public static IReadOnlyList<string> DecisionStatuses => Loaded.Value.DecisionStatuses;

    /// <summary>The fields a <c>decision-log/2</c> entry may have; no other is allowed.</summary>
    public static IReadOnlyList<string> LogFields => Loaded.Value.LogFields;

    /// <summary>The fields a <c>decision-log/1</c> entry has, every one required and no other allowed.</summary>
    public static IReadOnlyList<string> LogFields1 => Loaded.Value.LogFields1;

    /// <summary>The kinds of information a purge names (change/1's <c>purge</c>).</summary>
    public static IReadOnlyList<string> PurgeKinds => Loaded.Value.PurgeKinds;

    /// <summary>A record's salt: 32 lower-case hexadecimal characters.</summary>
    public static bool IsSalt(string value) => Loaded.Value.Salt.Allows(value);

    /// <summary>A record's number: at least four digits.</summary>
    public static bool IsNumber(string value) => Loaded.Value.Number.Allows(value);

    /// <summary>One line of plain words, as a title, a reason or a person's name.</summary>
    public static bool IsLine(string value) => Loaded.Value.Line.Allows(value);

    /// <summary>A date, <c>YYYY-MM-DD</c>.</summary>
    public static bool IsDate(string value) => Loaded.Value.Date.Allows(value) && DateOnly.TryParseExact(value, "yyyy-MM-dd", out _);

    /// <summary>A responsibility's id, as a gate names it.</summary>
    public static bool IsId(string value) => Loaded.Value.Id.Allows(value);

    /// <summary>A path from the repository's root, as <c>affects</c> and a log entry's <c>path</c> hold.</summary>
    public static bool IsPath(string value) => Loaded.Value.Path.Allows(value);

    /// <summary>A SHA-256, in lower-case hexadecimal.</summary>
    public static bool IsHash(string value) => Loaded.Value.Hash.Allows(value);

    /// <summary>A log entry's time: UTC, to the second.</summary>
    public static bool IsTime(string value) => Loaded.Value.Time.Allows(value);

    private static Rules Load()
    {
        using var change = Schema("contracts/change/change.schema.json");
        using var decision = Schema("contracts/decision/decision.schema.json");
        using var log = Schema("contracts/decision/decision-log.schema.json");
        using var log1 = Schema("contracts/decision/v1/decision-log.schema.json");
        var changeProperties = change.RootElement.GetProperty("properties");
        var changeDefs = change.RootElement.GetProperty("$defs");
        var logProperties = log.RootElement.GetProperty("properties");

        static Rule Make(JsonElement e) => new(
            new Regex(e.GetProperty("pattern").GetString()!, RegexOptions.CultureInvariant, Timeout),
            e.TryGetProperty("minLength", out var min) ? min.GetInt32() : 0,
            e.TryGetProperty("maxLength", out var max) ? max.GetInt32() : int.MaxValue);

        static string[] Enum(JsonElement e) => [.. e.GetProperty("enum").EnumerateArray().Select(v => v.GetString()!)];

        return new Rules(
            changeProperties.GetProperty("format").GetProperty("const").GetString()!,
            decision.RootElement.GetProperty("properties").GetProperty("format").GetProperty("const").GetString()!,
            logProperties.GetProperty("format").GetProperty("const").GetString()!,
            log1.RootElement.GetProperty("properties").GetProperty("format").GetProperty("const").GetString()!,
            Enum(changeProperties.GetProperty("status")),
            Enum(decision.RootElement.GetProperty("properties").GetProperty("status")),
            [.. logProperties.EnumerateObject().Select(p => p.Name)],
            [.. log1.RootElement.GetProperty("properties").EnumerateObject().Select(p => p.Name)],
            Make(changeProperties.GetProperty("id")),
            Make(changeDefs.GetProperty("line")),
            Make(changeDefs.GetProperty("date")),
            Make(changeDefs.GetProperty("id")),
            Make(changeProperties.GetProperty("affects").GetProperty("items")),
            Make(log.RootElement.GetProperty("$defs").GetProperty("hash")),
            Make(logProperties.GetProperty("time")),
            Make(changeProperties.GetProperty("salt")),
            Enum(changeProperties.GetProperty("purge")));
    }

    private static JsonDocument Schema(string name)
    {
        using var stream = typeof(GovernanceContract).Assembly.GetManifestResourceStream(name)
            ?? throw new InvalidOperationException($"The schema {name} isn't built into the core.");
        return JsonDocument.Parse(stream);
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
        string ChangeFormat,
        string DecisionFormat,
        string LogFormat,
        string LogFormat1,
        IReadOnlyList<string> ChangeStatuses,
        IReadOnlyList<string> DecisionStatuses,
        IReadOnlyList<string> LogFields,
        IReadOnlyList<string> LogFields1,
        Rule Number,
        Rule Line,
        Rule Date,
        Rule Id,
        Rule Path,
        Rule Hash,
        Rule Time,
        Rule Salt,
        IReadOnlyList<string> PurgeKinds);
}

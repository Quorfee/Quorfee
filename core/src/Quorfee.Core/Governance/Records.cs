// SPDX-FileCopyrightText: 2026 David Billingham (Quorfee)
//
// SPDX-License-Identifier: MPL-2.0

using System.Text.RegularExpressions;
using Quorfee.Core.Suites;

namespace Quorfee.Core.Governance;

/// <summary>A Change record's front matter (contracts/change, format change/1).</summary>
/// <param name="Id">Its number, such as <c>0001</c>.</param>
/// <param name="Title">What changes, in one line.</param>
/// <param name="Why">Why, in one line.</param>
/// <param name="Status"><c>proposed</c>, <c>approved</c>, <c>rejected</c> or <c>withdrawn</c>.</param>
/// <param name="RequestedBy">Who asked for it.</param>
/// <param name="RequestedOn">When, <c>YYYY-MM-DD</c>.</param>
/// <param name="DraftedBy">Who wrote the record, when not whoever asked.</param>
/// <param name="DecidedBy">Who approved or rejected it.</param>
/// <param name="DecidedOn">When, <c>YYYY-MM-DD</c>.</param>
/// <param name="Gate">The responsibility whose holder decides it.</param>
/// <param name="Affects">The files it changes, as paths from the repository's root.</param>
/// <param name="BuildsOn">What it follows from.</param>
/// <param name="Path">Its file, relative to the repository.</param>
/// <param name="Purge">On a purge (M2-09), the kind of information purged: credential, personal, confidential or other.</param>
/// <param name="PurgeDescribed">On a purge, what it was, in the requester's own words, never the information itself.</param>
public sealed record ChangeRecord(
    string Id,
    string Title,
    string Why,
    string Status,
    string RequestedBy,
    string RequestedOn,
    string? DraftedBy,
    string? DecidedBy,
    string? DecidedOn,
    string Gate,
    IReadOnlyList<string> Affects,
    IReadOnlyList<string> BuildsOn,
    string Path,
    string? Purge = null,
    string? PurgeDescribed = null);

/// <summary>A decision record's front matter (contracts/decision, format decision/1).</summary>
/// <param name="Id">Its number, such as <c>0001</c>.</param>
/// <param name="Title">What was decided, in one line.</param>
/// <param name="Status"><c>proposed</c>, <c>accepted</c>, <c>rejected</c> or <c>superseded</c>.</param>
/// <param name="Supersedes">The decisions it replaces.</param>
/// <param name="SupersededBy">The decision that replaced it.</param>
/// <param name="Path">Its file, relative to the repository.</param>
/// <param name="Gate">The responsibility whose holder decides it.</param>
/// <param name="DraftedBy">Who wrote it.</param>
/// <param name="DecidedBy">Who accepted or rejected it.</param>
/// <param name="DecidedOn">When, <c>YYYY-MM-DD</c>.</param>
/// <param name="Change">The Change it came through.</param>
public sealed record DecisionRecord(
    string Id,
    string Title,
    string Status,
    IReadOnlyList<string> Supersedes,
    string? SupersededBy,
    string Path,
    string Gate = "",
    string? DraftedBy = null,
    string? DecidedBy = null,
    string? DecidedOn = null,
    string? Change = null);

/// <summary>
/// Reads Change and decision records, checking each against its schema and the rules of its contract that need
/// nothing but the record itself: the file is named after its id, and a Change isn't decided before it was asked for.
/// </summary>
internal static partial class Records
{
    /// <summary>Reads a Change record. Returns null, with the problems, when it isn't valid.</summary>
    public static ChangeRecord? ReadChange(string document, string path, List<SuiteProblem> problems)
    {
        var fields = Fields(document, path, GovernanceContract.ChangeFormat, "Change record", problems);
        if (fields is null)
        {
            return null;
        }

        var before = problems.Count;
        var id = Text(fields, "id", true, GovernanceContract.IsNumber, NumberRule, path, problems);
        var title = Text(fields, "title", true, GovernanceContract.IsLine, LineRule, path, problems);
        var why = Text(fields, "why", true, GovernanceContract.IsLine, LineRule, path, problems);
        var status = Text(fields, "status", true, GovernanceContract.ChangeStatuses.Contains, string.Join(", ", GovernanceContract.ChangeStatuses), path, problems);
        var requestedBy = Text(fields, "requested-by", true, GovernanceContract.IsLine, LineRule, path, problems);
        var requestedOn = Text(fields, "requested-on", true, GovernanceContract.IsDate, DateRule, path, problems);
        var draftedBy = Text(fields, "drafted-by", false, GovernanceContract.IsLine, LineRule, path, problems);
        var decidedBy = Text(fields, "decided-by", false, GovernanceContract.IsLine, LineRule, path, problems);
        var decidedOn = Text(fields, "decided-on", false, GovernanceContract.IsDate, DateRule, path, problems);
        var gate = Text(fields, "gate", true, GovernanceContract.IsId, IdRule, path, problems);
        var affects = List(fields, "affects", true, GovernanceContract.IsPath, "a path from the repository's root, with no .. and not starting with /", path, problems);
        var buildsOn = List(fields, "builds-on", false, GovernanceContract.IsLine, LineRule, path, problems);
        var purge = Text(fields, "purge", false, GovernanceContract.PurgeKinds.Contains, string.Join(", ", GovernanceContract.PurgeKinds), path, problems);
        var purgeDescribed = Text(fields, "purge-described", false, GovernanceContract.IsLine, LineRule, path, problems);
        _ = Text(fields, "salt", false, GovernanceContract.IsSalt, "32 lower-case hexadecimal characters", path, problems);
        if (fields.ContainsKey("purge") != fields.ContainsKey("purge-described"))
        {
            problems.Add(new("record-not-valid", path, "A purge gives both purge, the kind of information, and purge-described, what it was in the requester's own words."));
        }

        if (status is not null)
        {
            Decided(fields, status is "approved" or "rejected", $"a Change that is {status}", path, problems);
        }

        if (requestedOn is not null && decidedOn is not null && string.CompareOrdinal(decidedOn, requestedOn) < 0)
        {
            problems.Add(new("record-not-valid", path, $"It says it was decided on {decidedOn}, before it was asked for on {requestedOn}. Correct decided-on through a new Change."));
        }

        if (id is not null)
        {
            NamedAfter(id, path, problems);
        }

        return problems.Count == before
            ? new ChangeRecord(id!, title!, why!, status!, requestedBy!, requestedOn!, draftedBy, decidedBy, decidedOn, gate!, affects!, buildsOn ?? [], path, purge, purgeDescribed)
            : null;
    }

    /// <summary>Reads a decision record. Returns null, with the problems, when it isn't valid.</summary>
    public static DecisionRecord? ReadDecision(string document, string path, List<SuiteProblem> problems)
    {
        var fields = Fields(document, path, GovernanceContract.DecisionFormat, "decision record", problems);
        if (fields is null)
        {
            return null;
        }

        var before = problems.Count;
        var id = Text(fields, "id", true, GovernanceContract.IsNumber, NumberRule, path, problems);
        var title = Text(fields, "title", true, GovernanceContract.IsLine, LineRule, path, problems);
        var status = Text(fields, "status", true, GovernanceContract.DecisionStatuses.Contains, string.Join(", ", GovernanceContract.DecisionStatuses), path, problems);
        var draftedBy = Text(fields, "drafted-by", false, GovernanceContract.IsLine, LineRule, path, problems);
        var decidedBy = Text(fields, "decided-by", false, GovernanceContract.IsLine, LineRule, path, problems);
        var decidedOn = Text(fields, "decided-on", false, GovernanceContract.IsDate, DateRule, path, problems);
        var gate = Text(fields, "gate", true, GovernanceContract.IsId, IdRule, path, problems);
        var change = Text(fields, "change", false, GovernanceContract.IsNumber, NumberRule, path, problems);
        var supersedes = List(fields, "supersedes", false, GovernanceContract.IsNumber, NumberRule, path, problems);
        var supersededBy = Text(fields, "superseded-by", false, GovernanceContract.IsNumber, NumberRule, path, problems);

        if (status is not null)
        {
            Decided(fields, status != "proposed", $"a decision that is {status}", path, problems);
            if ((status == "superseded") != (supersededBy is not null || fields.ContainsKey("superseded-by")))
            {
                problems.Add(new("record-not-valid", path, status == "superseded"
                    ? "It is superseded, so it needs superseded-by: the id of the decision that replaced it."
                    : $"It is {status}, so it can't have superseded-by. Only a superseded decision names what replaced it."));
            }
        }

        if (id is not null)
        {
            NamedAfter(id, path, problems);
        }

        return problems.Count == before ? new DecisionRecord(id!, title!, status!, supersedes ?? [], supersededBy, path, gate!, draftedBy, decidedBy, decidedOn, change) : null;
    }

    /// <summary>The status a record's front matter gives, if it can be read at all, so a log can be compared with it.</summary>
    public static string? StatusOf(string document)
    {
        var fields = FrontMatter.ReadFields(document, out _);
        return fields is not null && fields.TryGetValue("status", out var status) ? status.Text : null;
    }

    private const string NumberRule = "a number of at least four digits, in quotes, such as \"0001\"";
    private const string LineRule = "one line of 1 to 200 characters";
    private const string DateRule = "a date, YYYY-MM-DD";
    private const string IdRule = "a responsibility's id: lower case letters and digits, with single hyphens between words";

    private static Dictionary<string, FrontMatter.Value>? Fields(string document, string path, string format, string kind, List<SuiteProblem> problems)
    {
        var fields = FrontMatter.ReadFields(document, out var error);
        if (fields is null)
        {
            problems.Add(new("record-unreadable", path, $"This {kind} can't be read: {error}."));
            return null;
        }

        if (!fields.TryGetValue("format", out var value) || value.Text != format)
        {
            problems.Add(new("record-not-valid", path, $"A {kind} starts its front matter with format: {format}."));
            return null;
        }

        return fields;
    }

    private static string? Text(Dictionary<string, FrontMatter.Value> fields, string key, bool required, Func<string, bool> allows, string rule, string path, List<SuiteProblem> problems)
    {
        if (!fields.TryGetValue(key, out var value))
        {
            if (required)
            {
                problems.Add(new("record-not-valid", path, $"It has no {key}, which every record of its kind needs."));
            }

            return null;
        }

        if (value.Text is null || !allows(value.Text))
        {
            problems.Add(new("record-not-valid", path, $"Line {value.Line}: {key} must be {rule}."));
            return null;
        }

        return value.Text;
    }

    private static List<string>? List(Dictionary<string, FrontMatter.Value> fields, string key, bool required, Func<string, bool> allows, string rule, string path, List<SuiteProblem> problems)
    {
        if (!fields.TryGetValue(key, out var value))
        {
            if (required)
            {
                problems.Add(new("record-not-valid", path, $"It has no {key}, which every record of its kind needs."));
            }

            return null;
        }

        if (value.Items is null || value.Items.Count == 0)
        {
            problems.Add(new("record-not-valid", path, $"Line {value.Line}: {key} must be a list with at least one item."));
            return null;
        }

        var bad = value.Items.FirstOrDefault(item => !allows(item));
        if (bad is not null)
        {
            problems.Add(new("record-not-valid", path, $"Line {value.Line}: each item of {key} must be {rule}, which \"{bad}\" isn't."));
            return null;
        }

        if (value.Items.Distinct(StringComparer.Ordinal).Count() != value.Items.Count)
        {
            problems.Add(new("record-not-valid", path, $"Line {value.Line}: {key} lists an item more than once."));
            return null;
        }

        return [.. value.Items];
    }

    // decided-by and decided-on are required once the record is decided, and refused before.
    private static void Decided(Dictionary<string, FrontMatter.Value> fields, bool decided, string what, string path, List<SuiteProblem> problems)
    {
        var has = fields.ContainsKey("decided-by") || fields.ContainsKey("decided-on");
        if (decided && !(fields.ContainsKey("decided-by") && fields.ContainsKey("decided-on")))
        {
            problems.Add(new("record-not-valid", path, $"It is {what}, so it needs decided-by and decided-on."));
        }
        else if (!decided && has)
        {
            problems.Add(new("record-not-valid", path, $"It is {what}, so it can't have decided-by or decided-on yet."));
        }
    }

    // Rule 1: the file is named <id>-<slug>.md, the slug in lower-case kebab case.
    private static void NamedAfter(string id, string path, List<SuiteProblem> problems)
    {
        var name = System.IO.Path.GetFileName(path);
        if (!name.StartsWith(id + "-", StringComparison.Ordinal) || !Slug().IsMatch(name[(id.Length + 1)..]))
        {
            problems.Add(new("record-misnamed", path, $"Its id is {id}, so its file must be named {id}-<slug>.md, the slug in lower case words joined by hyphens."));
        }
    }

    [GeneratedRegex(@"^[a-z0-9]+(?:-[a-z0-9]+)*\.md\z", RegexOptions.CultureInvariant)]
    private static partial Regex Slug();
}

// SPDX-FileCopyrightText: 2026 David Billingham (Quorfee)
//
// SPDX-License-Identifier: MPL-2.0

using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using Quorfee.Core.Roles;
using Quorfee.Core.Suites;

namespace Quorfee.Core.Governance;

/// <summary>What someone asks to change, before it becomes a Change record.</summary>
/// <param name="Title">What changes, in one line.</param>
/// <param name="Why">Why, in one line.</param>
/// <param name="Affects">The files it adds, alters or removes, as paths from the repository's root.</param>
/// <param name="Gate">The id of the responsibility whose holder decides it.</param>
/// <param name="RequestedBy">Who asks, as the profile names them.</param>
/// <param name="DraftedBy">Who writes the record, when not whoever asks.</param>
/// <param name="BuildsOn">What it follows from.</param>
/// <param name="Body">The record's body for people, in Markdown. A short one is written from the rest when there is none.</param>
/// <param name="Purge">On a purge (M2-09), the kind of information purged.</param>
/// <param name="PurgeDescribed">On a purge, what it was, in the requester's own words.</param>
public sealed record ChangeRequest(string Title, string Why, IReadOnlyList<string> Affects, string Gate, string RequestedBy, string? DraftedBy = null, IReadOnlyList<string>? BuildsOn = null, string? Body = null, string? Purge = null, string? PurgeDescribed = null);

/// <summary>What a step on a Change did.</summary>
/// <param name="Outcome">Done, Refused or Failed.</param>
/// <param name="Change">The Change after the step, or as it was when the step was refused, when it could be read.</param>
/// <param name="Entry">The log entry the step added.</param>
/// <param name="Problems">Why it was refused or failed.</param>
/// <param name="Notices">What whoever took the step should know.</param>
public sealed record ChangeResult(SuiteOutcome Outcome, ChangeRecord? Change, LogEntry? Entry, IReadOnlyList<SuiteProblem> Problems, IReadOnlyList<string> Notices);

/// <summary>What a query of the decision log found.</summary>
/// <param name="Outcome">Done when the log verifies, Problems when it doesn't.</param>
/// <param name="Entries">The entries asked for, in the log's order.</param>
/// <param name="Titles">Each record's title, by path, where the record could be read.</param>
/// <param name="Problems">What the verification found.</param>
public sealed record LogQuery(SuiteOutcome Outcome, IReadOnlyList<LogEntry> Entries, IReadOnlyDictionary<string, string> Titles, IReadOnlyList<SuiteProblem> Problems);

/// <summary>
/// Change records and the decision log of one repository (M2-06.R1, R2): proposes a Change, approves, rejects or
/// withdraws it, and queries and verifies the log. Each step writes the record and adds its log entry together, and is
/// refused when the log doesn't verify, so nothing is added on top of a log that has been tampered with.
/// </summary>
public sealed partial class ChangeControl
{
    private readonly Func<DateTimeOffset> clock;

    /// <param name="root">The repository's folder.</param>
    /// <param name="clock">The time now. Default: the system's clock.</param>
    public ChangeControl(string root, Func<DateTimeOffset>? clock = null)
    {
        Root = Path.GetFullPath(root);
        this.clock = clock ?? (() => DateTimeOffset.UtcNow);
    }

    /// <summary>The repository's folder.</summary>
    public string Root { get; }

    /// <summary>
    /// Where the catalogue of responsibilities a gate must name is read from: the repository itself, or for an app the
    /// suite it is inside, or a standalone app's inherited copy (M2-07.T4).
    /// </summary>
    public string CatalogueRoot { get => catalogueRoot ?? Root; init => catalogueRoot = Path.GetFullPath(value); }

    /// <summary>
    /// What records each step's files as one change in the repository's history (M2-07.T5): the record, its log
    /// entry and, on approval, the files the Change lists. Null when the repository has no repository adapter: the
    /// step is then written but its history isn't kept, and its notices say so.
    /// </summary>
    public IStepRecorder? Recorder { get; init; }

    private readonly string? catalogueRoot;

    /// <summary>
    /// The Change with that id, as its record now says, once the log verifies. Null, with the problems, when the log
    /// doesn't verify or there is no such Change.
    /// </summary>
    public ChangeRecord? Find(string id, List<SuiteProblem> problems)
    {
        var report = Verify();
        if (report.Problems.Count > 0)
        {
            problems.AddRange(report.Problems);
            return null;
        }

        var last = report.Entries.LastOrDefault(e => e.Record == GovernanceContract.Change && e.Id == id);
        var file = last is null ? null : DecisionLog.Full(Root, last.Path);
        if (last is null || file is null || !File.Exists(file))
        {
            problems.Add(new("no-such-change", null, $"There is no Change {id} in the decision log."));
            return null;
        }

        return Governance.Records.ReadChange(File.ReadAllText(file), last.Path, problems);
    }

    /// <summary>Every Change and decision record in the repository: the Markdown files directly in changes/ and decisions/, but their READMEs.</summary>
    public IReadOnlyList<(string Kind, string Path)> Records()
    {
        var records = new List<(string, string)>();
        foreach (var (kind, folder) in new[] { (GovernanceContract.Change, GovernanceContract.ChangesFolder), (GovernanceContract.Decision, GovernanceContract.DecisionsFolder) })
        {
            var full = Path.Combine(Root, folder);
            if (!Directory.Exists(full))
            {
                continue;
            }

            records.AddRange(Directory.EnumerateFiles(full, "*.md")
                .Select(Path.GetFileName)
                .Where(name => !string.Equals(name, "README.md", StringComparison.OrdinalIgnoreCase))
                .Order(StringComparer.Ordinal)
                .Select(name => (kind, $"{folder}/{name}")));
        }

        return records;
    }

    /// <summary>Reads the log and verifies it against the repository's records.</summary>
    /// <param name="earlier">An earlier copy of the log, which it must start with byte for byte, or null.</param>
    public LogReport Verify(byte[]? earlier = null) => DecisionLog.Verify(Root, GovernanceContract.LogPath, Records(), earlier);

    /// <summary>The log's entries, optionally only those of one kind of record or one id, with what verifying the log found.</summary>
    public LogQuery Query(string? record = null, string? id = null, byte[]? earlier = null)
    {
        var report = Verify(earlier);
        var entries = report.Entries.Where(e => (record is null || e.Record == record) && (id is null || e.Id == id)).ToList();
        return new LogQuery(report.Problems.Count == 0 ? SuiteOutcome.Done : SuiteOutcome.Problems, entries, report.Titles, report.Problems);
    }

    /// <summary>Proposes a Change: writes its record, <c>proposed</c>, and adds its first log entry.</summary>
    public ChangeResult Propose(ChangeRequest request)
    {
        var problems = new List<SuiteProblem>();
        Check(request.Title, GovernanceContract.IsLine, "title", "one line of 1 to 200 characters", problems);
        Check(request.Why, GovernanceContract.IsLine, "why", "one line of 1 to 200 characters", problems);
        Check(request.RequestedBy, GovernanceContract.IsLine, "requested-by", "a name of 1 to 200 characters on one line", problems);
        if (request.DraftedBy is not null)
        {
            Check(request.DraftedBy, GovernanceContract.IsLine, "drafted-by", "a name of 1 to 200 characters on one line", problems);
        }

        if (request.Affects.Count == 0)
        {
            problems.Add(new("change-not-valid", null, "A Change lists at least one file it affects."));
        }

        foreach (var bad in request.Affects.Where(p => !GovernanceContract.IsPath(p)))
        {
            problems.Add(new("change-not-valid", null, $"\"{bad}\" isn't a path from the repository's root: it can't start with / or hold .., a backslash or a line break."));
        }

        if (request.Affects.Distinct(StringComparer.Ordinal).Count() != request.Affects.Count)
        {
            problems.Add(new("change-not-valid", null, "A Change lists each file it affects once."));
        }

        var buildsOn = request.BuildsOn ?? [];
        foreach (var item in buildsOn.Where(b => !GovernanceContract.IsLine(b)))
        {
            problems.Add(new("change-not-valid", null, $"\"{item}\" can't be one of builds-on: each is one line of 1 to 200 characters."));
        }

        if (buildsOn.Distinct(StringComparer.Ordinal).Count() != buildsOn.Count)
        {
            problems.Add(new("change-not-valid", null, "builds-on lists each item once."));
        }

        if ((request.Purge is null) != (request.PurgeDescribed is null))
        {
            problems.Add(new("change-not-valid", null, "A purge gives both the kind of information and what it was, in the requester's own words."));
        }
        else if (request.Purge is not null)
        {
            Check(request.Purge, GovernanceContract.PurgeKinds.Contains, "the kind of information purged", string.Join(", ", GovernanceContract.PurgeKinds), problems);
            Check(request.PurgeDescribed!, GovernanceContract.IsLine, "what was purged, in the requester's words", "one line of 1 to 200 characters", problems);
        }

        if (Check(request.Gate, GovernanceContract.IsId, "gate", "a responsibility's id, such as approve-suite-change", problems))
        {
            GateInCatalogue(request.Gate, problems);
        }

        if (problems.Count > 0)
        {
            return Refused(null, problems);
        }

        var report = Verify();
        if (report.Problems.Count > 0)
        {
            return LogDoesNotVerify(null, report);
        }

        var now = Now(report, problems);
        if (now is null)
        {
            return Refused(null, problems);
        }

        var id = NextId(report);
        var path = $"{GovernanceContract.ChangesFolder}/{id}-{Slug(request.Title)}.md";
        var change = new ChangeRecord(id, request.Title, request.Why, "proposed", request.RequestedBy, Date(now.Value), request.DraftedBy, null, null, request.Gate, request.Affects, buildsOn, path, request.Purge, request.PurgeDescribed);
        var text = Render(change, request.Body);
        var step = Write(change, text, previous: null, report, now.Value, request.DraftedBy ?? request.RequestedBy, $"Propose Change {id}: {request.Title}", []);
        return step.Outcome != SuiteOutcome.Done ? step : step with
        {
            Notices =
            [
                $"Change {id} waits at its gate. Whoever holds {request.Gate} approves it with quorfee change --approve {id}, or rejects it with --reject {id}.",
                RecordNotice([path]),
                .. step.Notices,
            ],
        };
    }

    /// <summary>Approves or rejects a proposed Change, or withdraws it: changes its status and adds the step's log entry.</summary>
    /// <param name="id">The Change's id.</param>
    /// <param name="event"><c>approved</c>, <c>rejected</c> or <c>withdrawn</c>.</param>
    /// <param name="by">Who takes the step, as the profile names them.</param>
    public ChangeResult Decide(string id, string @event, string by) => Decide(id, @event, by, decidedElsewhere: false);

    // decidedElsewhere: a standalone app's own record of a suite purge, approved by the suite's gate holder, whose
    // approval stands for the app's gate too (cli contract, decision 34), so the app's gate holder isn't checked.
    internal ChangeResult Decide(string id, string @event, string by, bool decidedElsewhere)
    {
        if (@event is not ("approved" or "rejected" or "withdrawn"))
        {
            throw new ArgumentException($"A Change can't be made {@event}.", nameof(@event));
        }

        var problems = new List<SuiteProblem>();
        Check(id, GovernanceContract.IsNumber, "the Change's id", "a number of at least four digits, such as 0001", problems);
        Check(by, GovernanceContract.IsLine, "who takes the step", "a name of 1 to 200 characters on one line", problems);
        if (problems.Count > 0)
        {
            return Refused(null, problems);
        }

        var report = Verify();
        var last = report.Entries.LastOrDefault(e => e.Record == GovernanceContract.Change && e.Id == id);
        var file = last is null ? null : DecisionLog.Full(Root, last.Path);
        if (last is null || file is null || !File.Exists(file))
        {
            if (report.Problems.Count > 0)
            {
                return LogDoesNotVerify(null, report);
            }

            return Refused(null, [new("no-such-change", null, $"There is no Change {id} in the decision log.")]);
        }

        var before = File.ReadAllBytes(file);
        var text = Encoding.UTF8.GetString(before);
        var change = Governance.Records.ReadChange(text, last.Path, problems);
        if (report.Problems.Count > 0)
        {
            return LogDoesNotVerify(change, report);
        }

        if (change is null)
        {
            return Refused(null, problems);
        }

        if (change.Status != "proposed")
        {
            return Refused(change, [new("change-final", change.Path, $"Change {id} is already {change.Status}, which is final. Changing one's mind is a new Change.")]);
        }

        if (@event == "withdrawn" && by != change.RequestedBy && by != change.DraftedBy)
        {
            return Refused(change, [new("not-requester", change.Path, $"Only whoever asked for Change {id}, {change.RequestedBy}, withdraws it. Whoever holds {change.Gate} approves or rejects it instead.")]);
        }

        // Rule 3: whoever approves or rejects holds the gate's responsibility, as the profile says (profile contract, rule 8).
        string? holderNotice = null;
        if (@event != "withdrawn" && !decidedElsewhere && Profiles.ProfileGates.Check(CatalogueRoot, by, change.Gate, $"{(@event == "approved" ? "approve" : "reject")} Change {id}", out holderNotice) is { } notHolder)
        {
            return Refused(change, [notHolder]);
        }

        var now = Now(report, problems);
        if (now is null)
        {
            return Refused(change, problems);
        }

        var decided = @event == "withdrawn"
            ? change with { Status = @event }
            : change with { Status = @event, DecidedBy = by, DecidedOn = Date(now.Value) };
        var verb = @event switch { "approved" => "Approve", "rejected" => "Reject", _ => "Withdraw" };
        // A purge's files still hold what it purges until it is applied, so approving one records none of them.
        var applies = @event == "approved" && change.Purge is null;
        var step = Write(decided, Edit(text, decided), before, report, now.Value, by, $"{verb} Change {id}: {change.Title}", applies ? change.Affects : []);
        if (step.Outcome != SuiteOutcome.Done)
        {
            return step;
        }

        var notices = new List<string>();
        if (holderNotice is not null)
        {
            notices.Add(holderNotice);
        }

        if (@event == "approved" && change.Purge is not null)
        {
            notices.Add($"Change {id} is a purge, approved but not yet applied: whoever has what it purges applies it with quorfee purge --apply {id}, giving it again on standard input. Quorfee never keeps it.");
        }
        else if (@event == "approved")
        {
            notices.Add(Recorder is null
                ? $"Approving Change {id} applies it: change {string.Join(", ", change.Affects)} in the same commit as its record and its log entry."
                : $"Approving Change {id} applies it: {string.Join(", ", change.Affects)}, as they are now, were recorded in the same change as its record and its log entry.");
        }

        notices.Add(RecordNotice([change.Path]));
        notices.AddRange(step.Notices);
        return step with { Notices = notices };
    }

    // What became of a step's history: recorded through the adapter, or left to whoever took it.
    private string RecordNotice(IReadOnlyList<string> paths) => Recorder is null
        ? $"No repository adapter records this step, so its history isn't kept: commit {string.Join(", ", paths)} and {GovernanceContract.LogPath} together, since a step's records and its log entries go in the same commit."
        : $"Recorded {string.Join(", ", paths)} and {GovernanceContract.LogPath} as one change through the repository adapter {Recorder.Name}.";

    private static bool Check(string value, Func<string, bool> allows, string what, string rule, List<SuiteProblem> problems, string code = "change-not-valid")
    {
        if (allows(value))
        {
            return true;
        }

        problems.Add(new(code, null, $"{char.ToUpperInvariant(what[0])}{what[1..]} must be {rule}, which \"{value}\" isn't."));
        return false;
    }

    // Rule 3, the part that can be checked now: the gate names a responsibility in the catalogue the suite uses.
    private void GateInCatalogue(string gate, List<SuiteProblem> problems)
    {
        var registry = RoleRegistry.Load(CatalogueRoot, []);
        if (!registry.Responsibilities.TryGetValue(gate, out var responsibility))
        {
            problems.Add(new("gate-unknown", null, $"The gate {gate} isn't a responsibility in this suite's catalogue. A gate names the responsibility whose holder decides."));
        }
        else if (responsibility.Retired)
        {
            problems.Add(new("gate-unknown", responsibility.Path, $"The gate {gate} is a retired responsibility, so nobody holds it to decide."));
        }
    }

    // The time of the step, to the second. Refused when the clock is behind the log's last entry, since time never goes
    // backwards in the log (rule 7) and quietly using another time would make the entry untrue.
    private DateTimeOffset? Now(LogReport report, List<SuiteProblem> problems)
    {
        var now = clock().ToUniversalTime();
        now = new DateTimeOffset(now.Ticks - (now.Ticks % TimeSpan.TicksPerSecond), TimeSpan.Zero);
        var last = report.Entries.LastOrDefault()?.Time;
        if (last is not null && string.CompareOrdinal(Time(now), last) < 0)
        {
            problems.Add(new("clock-behind", GovernanceContract.LogPath, $"This machine's clock says {Time(now)}, before the log's last entry, at {last}. Correct the clock, then take the step again."));
            return null;
        }

        return now;
    }

    // Rule 2: the next record of a kind takes the next number after every one of that kind in the log or its folder.
    private string NextId(LogReport report, string kind = GovernanceContract.Change)
    {
        var highest = report.Entries.Where(e => e.Record == kind).Select(e => long.Parse(e.Id, CultureInfo.InvariantCulture))
            .Concat(Records().Where(r => r.Kind == kind)
                .Select(r => Leading().Match(Path.GetFileName(r.Path)))
                .Where(m => m.Success && m.Value.Length <= 18)
                .Select(m => long.Parse(m.Value, CultureInfo.InvariantCulture)))
            .DefaultIfEmpty(0)
            .Max();
        return (highest + 1).ToString("D4", CultureInfo.InvariantCulture);
    }

    /// <summary>A file name's slug from a title: lower-case words joined by hyphens, at most 60 characters.</summary>
    internal static string Slug(string title)
    {
        var slug = NotWord().Replace(title.ToLowerInvariant(), "-").Trim('-');
        if (slug.Length > 60)
        {
            slug = slug[..60];
            var cut = slug.LastIndexOf('-');
            slug = (cut > 0 ? slug[..cut] : slug).Trim('-');
        }

        return slug.Length == 0 ? "change" : slug;
    }

    private static string Date(DateTimeOffset time) => time.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    private static string Time(DateTimeOffset time) => time.ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture);

    private static string Render(ChangeRecord change, string? body)
    {
        var fields = new List<(string, string, bool)>
        {
            ("format", GovernanceContract.ChangeFormat, false),
            ("id", change.Id, true),
            ("title", change.Title, true),
            ("why", change.Why, true),
            ("status", change.Status, false),
            ("requested-by", change.RequestedBy, true),
            ("requested-on", change.RequestedOn, true),
        };
        if (change.DraftedBy is not null)
        {
            fields.Add(("drafted-by", change.DraftedBy, true));
        }

        fields.Add(("gate", change.Gate, true));
        fields.Add(("affects", List(change.Affects), false));
        if (change.BuildsOn.Count > 0)
        {
            fields.Add(("builds-on", List(change.BuildsOn), false));
        }

        if (change.Purge is not null)
        {
            fields.Add(("purge", change.Purge, false));
            fields.Add(("purge-described", change.PurgeDescribed!, true));
        }

        body ??= $"## What changes\n\n{change.Title}\n\n## Why\n\n{change.Why}\n\n## What it affects\n\n{string.Concat(change.Affects.Select(a => $"- `{a}`\n"))}";
        body = body.Replace("\r\n", "\n", StringComparison.Ordinal).TrimStart('\n');
        return $"{FrontMatter.Render(fields)}\n{body}{(body.EndsWith('\n') ? "" : "\n")}";
    }

    private static string List(IEnumerable<string> items) => $"[{string.Join(", ", items.Select(FrontMatter.Quote))}]";

    private static string Edit(string text, ChangeRecord decided) => Edit(text, decided.Status, decided.DecidedBy, decided.DecidedOn);

    // Changes a record's status in place, adds decided-by and decided-on before its gate, and adds any other lines at
    // the end of its front matter, keeping every other line, its body and its line endings as they were.
    private static string Edit(string text, string status, string? decidedBy, string? decidedOn, params string[] more)
    {
        var newline = text.Contains("\r\n", StringComparison.Ordinal) ? "\r\n" : "\n";
        var lines = text.Replace("\r\n", "\n", StringComparison.Ordinal).Split('\n').ToList();
        var close = lines.IndexOf("---", 1);
        var at = lines.FindIndex(1, close - 1, l => l.StartsWith("status:", StringComparison.Ordinal));
        lines[at] = $"status: {status}";
        lines.InsertRange(close, more);
        if (decidedBy is not null)
        {
            var gate = lines.FindIndex(1, close - 1, l => l.StartsWith("gate:", StringComparison.Ordinal));
            lines.InsertRange(gate < 0 ? close : gate, [$"decided-by: {FrontMatter.Quote(decidedBy)}", $"decided-on: {FrontMatter.Quote(decidedOn!)}"]);
        }

        return string.Join(newline, lines);
    }

    /// <summary>
    /// A record's text with a new salt (M2-09.T1, ADR 0013): its <c>salt</c> line replaced, or added at the end of its
    /// front matter, so the log's hash of this version can't be used to test a guess at anything purged from it later.
    /// Every other line, and the line endings, are kept.
    /// </summary>
    internal static string Salted(string text)
    {
        var newline = text.Contains("\r\n", StringComparison.Ordinal) ? "\r\n" : "\n";
        var lines = text.Replace("\r\n", "\n", StringComparison.Ordinal).Split('\n').ToList();
        var close = lines.IndexOf("---", 1);
        if (lines.Count == 0 || lines[0] != "---" || close < 0)
        {
            return text;
        }

        var salt = $"salt: \"{Convert.ToHexStringLower(System.Security.Cryptography.RandomNumberGenerator.GetBytes(16))}\"";
        var at = lines.FindIndex(1, close - 1, l => l.StartsWith("salt:", StringComparison.Ordinal));
        if (at < 0)
        {
            lines.Insert(close, salt);
        }
        else
        {
            lines[at] = salt;
        }

        return string.Join(newline, lines);
    }

    /// <summary>One record written by a step: its new text, what it held before (null for a new record), and its log entry's fields.</summary>
    private sealed record Step(string Kind, string Id, string Path, string Status, string Text, byte[]? Previous, string By, string? Change = null);

    // Writes the record and appends its entry together, and records them. If any of it fails, it is put back as it was.
    private ChangeResult Write(ChangeRecord change, string text, byte[]? previous, LogReport report, DateTimeOffset now, string by, string why, IReadOnlyList<string> also)
    {
        var (entries, failure, informers) = Write([new Step(GovernanceContract.Change, change.Id, change.Path, change.Status, text, previous, by)], report, now, why, also);
        return failure is null
            ? new ChangeResult(SuiteOutcome.Done, change, entries[0], [], informers)
            : new ChangeResult(SuiteOutcome.Failed, null, null, [failure], []);
    }

    // Writes every record of a step and appends their entries, in order, together, then records them, with the files
    // in also, as one change through the recorder, if there is one. If anything fails, every record and the log are
    // put back as they were, and the failure is returned. The files in also are the owner's, and are never put back.
    private (IReadOnlyList<LogEntry> Entries, SuiteProblem? Failure, IReadOnlyList<string> Informers) Write(IReadOnlyList<Step> steps, LogReport report, DateTimeOffset now, string why, IReadOnlyList<string> also)
    {
        var entries = new List<LogEntry>();
        var lines = new StringBuilder();
        var seq = report.Entries.Count == 0 ? 0 : report.Entries[^1].Seq;
        var previousLine = report.LastLineHash;
        var files = new List<(string File, byte[] Bytes, byte[]? Previous)>();
        foreach (var step in steps)
        {
            var bytes = new UTF8Encoding(false).GetBytes(Salted(step.Text));
            var entry = new LogEntry(++seq, Time(now), step.Kind, step.Id, step.Path, step.Status, step.By, DecisionLog.HashRecord(bytes), previousLine, step.Change);
            var line = DecisionLog.Line(entry);
            previousLine = DecisionLog.HashLine(line);
            lines.Append(line).Append('\n');
            entries.Add(entry);
            files.Add((DecisionLog.Full(Root, step.Path)!, bytes, step.Previous));
        }

        var logFile = DecisionLog.Full(Root, GovernanceContract.LogPath)!;
        var logLength = File.Exists(logFile) ? new FileInfo(logFile).Length : -1;
        var written = new List<(string File, byte[]? Previous)>();
        try
        {
            foreach (var (file, bytes, previous) in files)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(file)!);
                if (previous is null)
                {
                    using var created = new FileStream(file, FileMode.CreateNew, FileAccess.Write);
                    written.Add((file, null));
                    created.Write(bytes);
                }
                else
                {
                    var staged = file + ".quorfee-step";
                    File.WriteAllBytes(staged, bytes);
                    File.Move(staged, file, overwrite: true);
                    written.Add((file, previous));
                }
            }

            Directory.CreateDirectory(Path.GetDirectoryName(logFile)!);
            using (var log = new FileStream(logFile, FileMode.Append, FileAccess.Write))
            {
                log.Write(new UTF8Encoding(false).GetBytes(lines.ToString()));
            }
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            PutBack(written, files.Select(f => f.File), logFile, logLength);
            return ([], new("step-failed", steps[0].Path, $"The step couldn't be written, so it was put back: {e.Message}"), []);
        }

        if (Recorder is null)
        {
            return (entries, null, []);
        }

        var recorded = Recorder.Record(RecordedFiles(steps.Select(s => s.Path).Append(GovernanceContract.LogPath).Concat(also)), steps[0].By, why);
        if (!recorded.Done)
        {
            PutBack(written, files.Select(f => f.File), logFile, logLength);
            return ([], new("repository-failed", steps[0].Path, $"The repository adapter {Recorder.Name} couldn't record the step, so it was put back: {recorded.Reason}"), []);
        }

        return (entries, null, recorded.Informers);
    }

    // The files a step records, each once, as they now are; a file that isn't there is recorded as gone.
    private List<RecordedFile> RecordedFiles(IEnumerable<string> paths)
    {
        var files = new List<RecordedFile>();
        foreach (var path in paths.Distinct(StringComparer.Ordinal))
        {
            var file = DecisionLog.Full(Root, path)!;
            files.Add(new(path, File.Exists(file) ? File.ReadAllBytes(file) : null));
        }

        return files;
    }

    private static void PutBack(IEnumerable<(string File, byte[]? Previous)> written, IEnumerable<string> all, string logFile, long logLength)
    {
        try
        {
            foreach (var (file, previous) in written)
            {
                if (previous is null)
                {
                    File.Delete(file);
                }
                else
                {
                    File.WriteAllBytes(file, previous);
                }
            }

            foreach (var file in all)
            {
                File.Delete(file + ".quorfee-step");
            }

            if (logLength < 0)
            {
                File.Delete(logFile);
            }
            else if (File.Exists(logFile) && new FileInfo(logFile).Length != logLength)
            {
                using var log = new FileStream(logFile, FileMode.Open, FileAccess.Write);
                log.SetLength(logLength);
            }
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            // Best effort: the failure itself is already being reported.
        }
    }

    private static ChangeResult Refused(ChangeRecord? change, IReadOnlyList<SuiteProblem> problems) =>
        new(SuiteOutcome.Refused, change, null, problems, []);

    private static ChangeResult LogDoesNotVerify(ChangeRecord? change, LogReport report) =>
        new(SuiteOutcome.Refused, change, null, report.Problems, ["Nothing is added to a decision log that doesn't verify. Put right what quorfee log reports, then take the step again."]);

    [GeneratedRegex("[^a-z0-9]+", RegexOptions.CultureInvariant)]
    private static partial Regex NotWord();

    [GeneratedRegex("^[0-9]+", RegexOptions.CultureInvariant)]
    private static partial Regex Leading();
}

// SPDX-FileCopyrightText: 2026 David Billingham (Quorfee)
//
// SPDX-License-Identifier: MPL-2.0

using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Quorfee.Core.Bundles;
using Quorfee.Core.Suites;

namespace Quorfee.Core.Governance;

/// <summary>One entry of the decision log (contracts/decision, format decision-log/2, or decision-log/1 for a line written before it): one step of one record.</summary>
/// <param name="Seq">Its place in the log, from 1.</param>
/// <param name="Time">When the step was taken, UTC to the second.</param>
/// <param name="Record"><c>change</c> or <c>decision</c>.</param>
/// <param name="Id">The record's id.</param>
/// <param name="Path">
/// The record's file, from the repository's root. A <c>decision-log/2</c> line doesn't hold it: it is where the record
/// is found by its kind and id, or empty when there is no such record. A <c>decision-log/1</c> line holds it.
/// </param>
/// <param name="Event">The record's status after the step, or <c>purged</c>.</param>
/// <param name="By">Who took the step.</param>
/// <param name="Sha256">The record file's hash just after the step, CRLF read as LF.</param>
/// <param name="Previous">The hash of the line before, or null for the first.</param>
/// <param name="Change">On a <c>purged</c> entry, the id of the purge's Change; otherwise null.</param>
/// <param name="Legacy">Whether the line is <c>decision-log/1</c>, written before <c>decision-log/2</c>.</param>
public sealed record LogEntry(long Seq, string Time, string Record, string Id, string Path, string Event, string By, string Sha256, string? Previous, string? Change = null, bool Legacy = false);

/// <summary>What reading and verifying a decision log found.</summary>
/// <param name="Entries">Every entry that could be read, in the log's order.</param>
/// <param name="Problems">Everything the verification found wrong. Empty when the log and its records agree.</param>
/// <param name="Titles">Each record's title, by path, where the record could be read.</param>
/// <param name="LastLineHash">The hash of the log's last line, which the next entry's <c>previous</c> must be; null for an empty log.</param>
public sealed record LogReport(IReadOnlyList<LogEntry> Entries, IReadOnlyList<SuiteProblem> Problems, IReadOnlyDictionary<string, string> Titles, string? LastLineHash);

/// <summary>
/// The append-only, tamper-evident decision log (M2-06.R2): writes each entry as one line of canonical JSON chained to
/// the line before, and verifies a log against its records with the rules of the decision log contract.
/// </summary>
public static class DecisionLog
{
    private static readonly UTF8Encoding Strict = new(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true);

    /// <summary>The SHA-256 of a record file's bytes, with each CRLF line ending read as LF.</summary>
    public static string HashRecord(byte[] bytes)
    {
        var lf = new List<byte>(bytes.Length);
        for (var i = 0; i < bytes.Length; i++)
        {
            if (bytes[i] == '\r' && i + 1 < bytes.Length && bytes[i + 1] == '\n')
            {
                continue;
            }

            lf.Add(bytes[i]);
        }

        return Hex(SHA256.HashData(lf.ToArray()));
    }

    /// <summary>The SHA-256 of one line of the log, as UTF-8 bytes without its line feed.</summary>
    public static string HashLine(string line) => Hex(SHA256.HashData(Strict.GetBytes(line)));

    /// <summary>
    /// An entry as its line of the log: canonical JSON (RFC 8785), without the line feed. A new entry is written in
    /// <c>decision-log/2</c>, without the record's path; a legacy entry is written as it was read.
    /// </summary>
    public static string Line(LogEntry entry)
    {
        using var stream = new MemoryStream();
        using (var w = new Utf8JsonWriter(stream))
        {
            w.WriteStartObject();
            w.WriteString("format", entry.Legacy ? GovernanceContract.LogFormat1 : GovernanceContract.LogFormat);
            w.WriteNumber("seq", entry.Seq);
            w.WriteString("time", entry.Time);
            w.WriteString("record", entry.Record);
            w.WriteString("id", entry.Id);
            if (entry.Legacy)
            {
                w.WriteString("path", entry.Path);
            }

            if (entry.Change is not null)
            {
                w.WriteString("change", entry.Change);
            }

            w.WriteString("event", entry.Event);
            w.WriteString("by", entry.By);
            w.WriteString("sha256", entry.Sha256);
            if (entry.Previous is null)
            {
                w.WriteNull("previous");
            }
            else
            {
                w.WriteString("previous", entry.Previous);
            }

            w.WriteEndObject();
        }

        using var document = JsonDocument.Parse(stream.ToArray());
        return Strict.GetString(CanonicalJson.Serialize(document.RootElement));
    }

    /// <summary>
    /// Reads a log and verifies it against its records, as the decision log contract's "What it shows" and rules say,
    /// reporting every problem found by line and entry rather than stopping at the first.
    /// </summary>
    /// <param name="root">The repository's folder. Every path in the log and every record path is from here.</param>
    /// <param name="logPath">The log, from the root.</param>
    /// <param name="records">Every Change and decision record the log must cover, by kind and path from the root.</param>
    /// <param name="earlier">An earlier copy of the log, which the log must start with byte for byte (rule 1), or null.</param>
    public static LogReport Verify(string root, string logPath, IEnumerable<(string Kind, string Path)> records, byte[]? earlier = null)
    {
        var problems = new List<SuiteProblem>();
        var file = Full(root, logPath);
        var bytes = file is not null && File.Exists(file) ? File.ReadAllBytes(file) : [];
        var recordList = records.ToList();
        var (read, lastHash) = ReadLines(bytes, logPath, problems);
        var entries = Locate(root, read, recordList);

        if (earlier is not null)
        {
            GrewAtEnd(earlier, bytes, logPath, problems);
        }

        // Each record's steps, in order, keyed by its kind and id.
        var histories = new Dictionary<(string Kind, string Id), List<LogEntry>>();
        var approved = new HashSet<string>(StringComparer.Ordinal);
        var applied = new HashSet<string>(StringComparer.Ordinal);
        LogEntry? before = null;
        foreach (var entry in entries)
        {
            var key = (entry.Record, entry.Id);
            if (!histories.TryGetValue(key, out var history))
            {
                histories[key] = history = [];
            }
            else if (entry.Legacy && history[0].Legacy && history[0].Path != entry.Path)
            {
                problems.Add(new("log-id-reused", logPath, $"Entry {entry.Seq} gives {entry.Record} {entry.Id} the file {entry.Path}, but entry {history[0].Seq} gave it {history[0].Path}. A record's id is never reused or moved."));
            }

            if (entry.Event == GovernanceContract.Purged)
            {
                Purged(history, entry, before, approved, applied, logPath, problems);
            }
            else
            {
                Follows(history.LastOrDefault(e => e.Event != GovernanceContract.Purged), entry, logPath, problems);
                if (entry.Record == GovernanceContract.Change && entry.Event == "approved")
                {
                    approved.Add(entry.Id);
                }
            }

            history.Add(entry);
            before = entry;
        }

        var titles = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var history in histories.Values)
        {
            LastStepMatches(root, history[^1], history.LastOrDefault(e => e.Event != GovernanceContract.Purged), logPath, titles, problems);
        }

        CheckRecords(root, recordList, histories, titles, problems);
        return new LogReport(entries, problems, titles, lastHash);
    }

    /// <summary>
    /// Where each entry's record is: a <c>decision-log/2</c> entry's is found by its kind and id, among the records, as
    /// the one file <c>&lt;id&gt;-&lt;slug&gt;.md</c>; so is a <c>decision-log/1</c> entry's whose path no longer holds
    /// a file, as after a purge renamed it. Empty when there is no such record.
    /// </summary>
    private static List<LogEntry> Locate(string root, List<LogEntry> entries, IReadOnlyList<(string Kind, string Path)> records)
    {
        var byId = new Dictionary<(string Kind, string Id), string>();
        foreach (var (kind, path) in records)
        {
            var name = System.IO.Path.GetFileName(path);
            var dash = name.IndexOf('-', StringComparison.Ordinal);
            var id = dash > 0 ? name[..dash] : System.IO.Path.GetFileNameWithoutExtension(name);
            if (GovernanceContract.IsNumber(id))
            {
                byId.TryAdd((kind, id), path);
            }
        }

        return [.. entries.Select(e =>
        {
            if (e.Legacy && Full(root, e.Path) is { } file && File.Exists(file))
            {
                return e;
            }

            return e with { Path = byId.TryGetValue((e.Record, e.Id), out var found) ? found : e.Legacy ? e.Path : "" };
        })];
    }

    // Rules 6 and 10 for a purged entry: its record was proposed; its Change is approved; and a purge is applied once,
    // in one step, so the purged entries naming one Change are next to each other, with the same time.
    private static void Purged(List<LogEntry> history, LogEntry entry, LogEntry? before, HashSet<string> approved, HashSet<string> applied, string logPath, List<SuiteProblem> problems)
    {
        if (history.Count == 0)
        {
            problems.Add(new("log-step-out-of-order", logPath, $"Entry {entry.Seq} purges {entry.Record} {entry.Id} before it was proposed. Its first step is proposed."));
        }

        var change = entry.Change!;
        var sameStep = before is not null && before.Event == GovernanceContract.Purged && before.Change == change && before.Time == entry.Time;
        if (!approved.Contains(change))
        {
            problems.Add(new("log-purge-not-approved", logPath, $"Entry {entry.Seq} purges {entry.Record} {entry.Id} for Change {change}, which isn't approved before it. A purge is applied only once its Change is approved."));
        }
        else if (applied.Contains(change) && !sameStep)
        {
            problems.Add(new("log-purge-applied-twice", logPath, $"Entry {entry.Seq} purges {entry.Record} {entry.Id} for Change {change}, which was applied earlier. A purge is applied once, in one step."));
        }

        applied.Add(change);
    }

    private static (List<LogEntry> Entries, string? LastHash) ReadLines(byte[] bytes, string logPath, List<SuiteProblem> problems)
    {
        var entries = new List<LogEntry>();
        if (bytes.Length == 0)
        {
            return (entries, null);
        }

        string text;
        try
        {
            text = Strict.GetString(bytes);
        }
        catch (DecoderFallbackException)
        {
            problems.Add(new("log-unreadable", logPath, "The log isn't UTF-8 text, so none of it can be trusted. Restore it from the repository's history."));
            return (entries, null);
        }

        if (!text.EndsWith('\n'))
        {
            problems.Add(new("log-line-not-canonical", logPath, "The log's last line doesn't end with a line feed. Every line, the last included, ends with one."));
        }

        var lines = text.Split('\n');
        var count = text.EndsWith('\n') ? lines.Length - 1 : lines.Length;
        string? previousHash = null;
        long? lastSeq = null;
        string? lastTime = null;
        var current = false;
        for (var n = 0; n < count; n++)
        {
            var line = lines[n];
            var number = n + 1;
            var entry = ReadEntry(line, number, logPath, problems);
            if (entry is not null)
            {
                var expected = (lastSeq ?? n) + 1;
                if (entry.Seq != expected)
                {
                    problems.Add(new("log-sequence-broken", logPath, $"Line {number} is entry {entry.Seq}, where entry {expected} should be: an entry was removed, added or moved."));
                }

                if (n > 0 && entry.Previous != previousHash)
                {
                    problems.Add(new("log-chain-broken", logPath, $"Line {number} (entry {entry.Seq}) doesn't hold the hash of the line before it: line {n} was edited, or an entry next to it was removed, added or moved."));
                }

                if (lastTime is not null && string.CompareOrdinal(entry.Time, lastTime) < 0)
                {
                    problems.Add(new("log-time-backwards", logPath, $"Line {number} (entry {entry.Seq}) was taken at {entry.Time}, before the entry before it, at {lastTime}. Time never goes backwards in the log."));
                }

                if (entry.Legacy && current)
                {
                    problems.Add(new("log-format-backwards", logPath, $"Line {number} (entry {entry.Seq}) is {GovernanceContract.LogFormat1}, after a {GovernanceContract.LogFormat} line. Once one {GovernanceContract.LogFormat} line is written, every later line is {GovernanceContract.LogFormat}."));
                }

                current |= !entry.Legacy;
                lastSeq = entry.Seq;
                lastTime = entry.Time;
                entries.Add(entry);
            }
            else
            {
                lastSeq = null;
            }

            previousHash = HashLine(line);
        }

        return (entries, previousHash);
    }

    private static LogEntry? ReadEntry(string line, int number, string logPath, List<SuiteProblem> problems)
    {
        if (line.Contains('\r', StringComparison.Ordinal))
        {
            problems.Add(new("log-line-not-canonical", logPath, $"Line {number} has a carriage return. The log's lines end with a line feed alone."));
            line = line.Replace("\r", "", StringComparison.Ordinal);
        }

        JsonDocument document;
        try
        {
            document = JsonDocument.Parse(line);
        }
        catch (JsonException)
        {
            problems.Add(new("log-entry-not-valid", logPath, $"Line {number} isn't a JSON object, so it isn't an entry. Restore the log from the repository's history."));
            return null;
        }

        using (document)
        {
            var e = document.RootElement;
            if (e.ValueKind != JsonValueKind.Object)
            {
                problems.Add(new("log-entry-not-valid", logPath, $"Line {number} isn't a JSON object, so it isn't an entry."));
                return null;
            }

            try
            {
                if (Strict.GetString(CanonicalJson.Serialize(e)) != line)
                {
                    problems.Add(new("log-line-not-canonical", logPath, $"Line {number} isn't written in canonical JSON, so its bytes aren't the ones that were hashed."));
                }
            }
            catch (FormatException)
            {
                problems.Add(new("log-line-not-canonical", logPath, $"Line {number} can't be written in canonical JSON."));
            }

            var why = new List<string>();
            var legacy = e.TryGetProperty("format", out var f) && f.ValueKind == JsonValueKind.String && f.GetString() == GovernanceContract.LogFormat1;
            var fields = legacy ? GovernanceContract.LogFields1 : GovernanceContract.LogFields;
            foreach (var property in e.EnumerateObject().Where(p => !fields.Contains(p.Name)))
            {
                why.Add($"{property.Name} isn't a field of a {(legacy ? GovernanceContract.LogFormat1 : GovernanceContract.LogFormat)} entry");
            }

            string? Text(string name, Func<string, bool> allows, string rule)
            {
                if (!e.TryGetProperty(name, out var value) || value.ValueKind != JsonValueKind.String || !allows(value.GetString()!))
                {
                    why.Add($"{name} must be {rule}");
                    return null;
                }

                return value.GetString();
            }

            var format = Text("format", f => f == GovernanceContract.LogFormat || f == GovernanceContract.LogFormat1, $"{GovernanceContract.LogFormat}, or {GovernanceContract.LogFormat1} for a line written before it");
            long seq = 0;
            if (!e.TryGetProperty("seq", out var s) || s.ValueKind != JsonValueKind.Number || !s.TryGetInt64(out seq) || seq < 1)
            {
                why.Add("seq must be a whole number from 1");
            }

            var time = Text("time", GovernanceContract.IsTime, "a UTC time to the second, such as 2026-11-04T14:00:00Z");
            var record = Text("record", r => r is GovernanceContract.Change or GovernanceContract.Decision, "change or decision");
            var id = Text("id", GovernanceContract.IsNumber, "a number of at least four digits");
            var path = legacy ? Text("path", GovernanceContract.IsPath, "a path from the repository's root") : "";
            IReadOnlyList<string> statuses = record == GovernanceContract.Decision ? GovernanceContract.DecisionStatuses : GovernanceContract.ChangeStatuses;
            if (!legacy)
            {
                statuses = [.. statuses, GovernanceContract.Purged];
            }

            var @event = Text("event", statuses.Contains, $"one of {string.Join(", ", statuses)}");
            string? change = null;
            if (@event == GovernanceContract.Purged)
            {
                change = Text("change", GovernanceContract.IsNumber, "the purge's Change id, a number of at least four digits");
            }
            else if (e.TryGetProperty("change", out _))
            {
                why.Add("change is given only on a purged entry");
            }
            var by = Text("by", GovernanceContract.IsLine, "one line of 1 to 200 characters");
            var sha = Text("sha256", GovernanceContract.IsHash, "a SHA-256 in lower-case hexadecimal");
            string? previous = null;
            if (!e.TryGetProperty("previous", out var p))
            {
                why.Add("previous must be given");
            }
            else if (seq == 1 && p.ValueKind != JsonValueKind.Null)
            {
                why.Add("previous must be null in the first entry");
            }
            else if (seq != 1 && (p.ValueKind != JsonValueKind.String || !GovernanceContract.IsHash(p.GetString()!)))
            {
                why.Add("previous must be the SHA-256 of the line before");
            }
            else if (p.ValueKind == JsonValueKind.String)
            {
                previous = p.GetString();
            }

            if (why.Count > 0)
            {
                problems.Add(new("log-entry-not-valid", logPath, $"Line {number} isn't a valid entry: {string.Join("; ", why)}."));
                return null;
            }

            _ = format;
            return new LogEntry(seq, time!, record!, id!, path!, @event!, by!, sha!, previous, change, legacy);
        }
    }

    // Rule 1: every later version of the log starts with every byte of the earlier one.
    private static void GrewAtEnd(byte[] earlier, byte[] later, string logPath, List<SuiteProblem> problems)
    {
        var same = 0;
        var line = 1;
        while (same < earlier.Length && same < later.Length && earlier[same] == later[same])
        {
            if (earlier[same] == '\n')
            {
                line++;
            }

            same++;
        }

        if (same == earlier.Length)
        {
            return;
        }

        problems.Add(new("log-rewritten", logPath, same == later.Length
            ? $"The log is shorter than the earlier copy: it stops at line {line}. The log only ever grows at its end."
            : $"Line {line} is not what the earlier copy holds. The log only ever grows at its end, so no line already written changes."));
    }

    // Rule 6: a record's first entry is proposed, and each later one follows the status order.
    private static void Follows(LogEntry? last, LogEntry entry, string logPath, List<SuiteProblem> problems)
    {
        var allowed = (entry.Record, last?.Event) switch
        {
            (_, null) => ["proposed"],
            (GovernanceContract.Change, "proposed") => ["approved", "rejected", "withdrawn"],
            (GovernanceContract.Decision, "proposed") => ["accepted", "rejected"],
            (GovernanceContract.Decision, "accepted") => ["superseded"],
            _ => Array.Empty<string>(),
        };

        if (!allowed.Contains(entry.Event))
        {
            problems.Add(new("log-step-out-of-order", logPath, last is null
                ? $"Entry {entry.Seq} is the first step of {entry.Record} {entry.Id}, so it must be proposed, not {entry.Event}."
                : allowed.Length == 0
                    ? $"Entry {entry.Seq} follows {entry.Record} {entry.Id}'s {last.Event} in entry {last.Seq}, which is final. Changing one's mind is a new record."
                    : $"Entry {entry.Seq} makes {entry.Record} {entry.Id} {entry.Event} after {last.Event} in entry {last.Seq}; only {string.Join(" or ", allowed)} can follow."));
        }
    }

    // Rule 4: each record's last entry matches it by hash, and its last entry that isn't purged by status.
    private static void LastStepMatches(string root, LogEntry last, LogEntry? lastStatus, string logPath, Dictionary<string, string> titles, List<SuiteProblem> problems)
    {
        var file = last.Path.Length == 0 ? null : Full(root, last.Path);
        if (file is null || !File.Exists(file))
        {
            problems.Add(new("log-record-missing", last.Path.Length == 0 ? logPath : last.Path, $"The log's entry {last.Seq} is for {last.Record} {last.Id}, but its file isn't there. A record is never removed; restore it."));
            return;
        }

        var bytes = File.ReadAllBytes(file);
        if (HashRecord(bytes) != last.Sha256)
        {
            problems.Add(new("record-changed", last.Path, $"This record isn't as it was after its last step, entry {last.Seq} of {logPath}: it was edited outside a Change. Put it back, or change it through a new step."));
        }

        string text;
        try
        {
            text = Strict.GetString(bytes);
        }
        catch (DecoderFallbackException)
        {
            return;
        }

        var status = Records.StatusOf(text);
        if (status is not null && lastStatus is not null && status != lastStatus.Event)
        {
            problems.Add(new("record-status-mismatch", last.Path, $"This record's status is {status}, but its last step, entry {lastStatus.Seq} of {logPath}, made it {lastStatus.Event}."));
        }

        var fields = FrontMatter.ReadFields(text, out _);
        if (fields is not null && fields.TryGetValue("title", out var title) && title.Text is not null)
        {
            titles[last.Path] = title.Text;
        }
    }

    // Rules 2, 5 and 8: every record has entries, ids aren't reused, and supersedes agrees with superseded-by.
    private static void CheckRecords(string root, IEnumerable<(string Kind, string Path)> records, Dictionary<(string Kind, string Id), List<LogEntry>> histories, Dictionary<string, string> titles, List<SuiteProblem> problems)
    {
        var seen = new Dictionary<(string Kind, string Id), string>();
        var decisions = new Dictionary<string, DecisionRecord>(StringComparer.Ordinal);
        foreach (var (kind, path) in records)
        {
            var file = Full(root, path);
            if (file is null || !File.Exists(file))
            {
                continue;
            }

            string text;
            try
            {
                text = Strict.GetString(File.ReadAllBytes(file));
            }
            catch (DecoderFallbackException)
            {
                problems.Add(new("record-unreadable", path, "This record isn't UTF-8 text."));
                continue;
            }

            string? id;
            if (kind == GovernanceContract.Change)
            {
                var change = Records.ReadChange(text, path, problems);
                id = change?.Id;
                if (change is not null)
                {
                    titles[path] = change.Title;
                }
            }
            else
            {
                var decision = Records.ReadDecision(text, path, problems);
                id = decision?.Id;
                if (decision is not null)
                {
                    titles[path] = decision.Title;
                    decisions[decision.Id] = decision;
                }
            }

            if (id is null)
            {
                continue;
            }

            if (seen.TryGetValue((kind, id), out var other))
            {
                problems.Add(new("record-id-reused", path, $"Its id, {id}, is also {other}'s. Each {kind} takes the next number, and none is reused."));
                continue;
            }

            seen[(kind, id)] = path;
            if (!histories.TryGetValue((kind, id), out var history) || history[0].Path != path)
            {
                problems.Add(new("record-not-logged", path, $"This {kind} record has no entry in the decision log. Every step of every record is logged; quorfee's commands log each one as they make it."));
            }
        }

        // A proposed or rejected decision may name what it would supersede; only an accepted one has superseded it.
        foreach (var decision in decisions.Values)
        {
            foreach (var replaced in decision.Status == "accepted" ? decision.Supersedes : [])
            {
                if (!decisions.TryGetValue(replaced, out var old) || old.SupersededBy != decision.Id)
                {
                    problems.Add(new("record-supersedes-mismatch", decision.Path, $"It supersedes decision {replaced}, but decision {replaced} doesn't say it is superseded by {decision.Id}."));
                }
            }

            if (decision.SupersededBy is { } by && (!decisions.TryGetValue(by, out var newer) || !newer.Supersedes.Contains(decision.Id) || newer.Status != "accepted"))
            {
                problems.Add(new("record-supersedes-mismatch", decision.Path, $"It says decision {by} superseded it, but decision {by} isn't an accepted decision that lists it in supersedes."));
            }
        }
    }

    /// <summary>A path from the repository's root as a full path on this machine, or null when it would leave the root.</summary>
    internal static string? Full(string root, string path)
    {
        if (Path.IsPathRooted(path) || path.Contains(':', StringComparison.Ordinal))
        {
            return null;
        }

        var full = Path.GetFullPath(Path.Combine(root, path.Replace('/', Path.DirectorySeparatorChar)));
        var rootFull = Path.GetFullPath(root).TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
        return full.StartsWith(rootFull, StringComparison.Ordinal) ? full : null;
    }

    private static string Hex(byte[] hash) => Convert.ToHexStringLower(hash);
}

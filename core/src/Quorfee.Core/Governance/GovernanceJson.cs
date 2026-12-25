// SPDX-FileCopyrightText: 2026 David Billingham (Quorfee)
//
// SPDX-License-Identifier: MPL-2.0

using System.Text.Json;

namespace Quorfee.Core.Governance;

/// <summary>
/// Writes a Change and log entries into a result, the same way for the command line (cli/1) and the tool server
/// (tool-server/1), whose schemas describe them alike.
/// </summary>
public static class GovernanceJson
{
    /// <summary>Writes a Change as the value of the current property.</summary>
    public static void WriteChange(Utf8JsonWriter w, ChangeRecord change)
    {
        w.WriteStartObject();
        w.WriteString("id", change.Id);
        w.WriteString("path", change.Path);
        w.WriteString("title", change.Title);
        w.WriteString("why", change.Why);
        w.WriteString("status", change.Status);
        w.WriteString("requestedBy", change.RequestedBy);
        w.WriteString("requestedOn", change.RequestedOn);
        if (change.DraftedBy is not null)
        {
            w.WriteString("draftedBy", change.DraftedBy);
        }

        if (change.DecidedBy is not null)
        {
            w.WriteString("decidedBy", change.DecidedBy);
            w.WriteString("decidedOn", change.DecidedOn);
        }

        if (change.Purge is not null)
        {
            w.WriteString("purge", change.Purge);
            w.WriteString("purgeDescribed", change.PurgeDescribed);
        }

        w.WriteString("gate", change.Gate);
        w.WriteStartArray("affects");
        foreach (var path in change.Affects)
        {
            w.WriteStringValue(path);
        }

        w.WriteEndArray();
        if (change.BuildsOn.Count > 0)
        {
            w.WriteStartArray("buildsOn");
            foreach (var item in change.BuildsOn)
            {
                w.WriteStringValue(item);
            }

            w.WriteEndArray();
        }

        w.WriteEndObject();
    }

    /// <summary>Writes a decision as the value of the current property.</summary>
    public static void WriteDecision(Utf8JsonWriter w, DecisionRecord decision)
    {
        w.WriteStartObject();
        w.WriteString("id", decision.Id);
        w.WriteString("path", decision.Path);
        w.WriteString("title", decision.Title);
        w.WriteString("status", decision.Status);
        if (decision.DraftedBy is not null)
        {
            w.WriteString("draftedBy", decision.DraftedBy);
        }

        if (decision.DecidedBy is not null)
        {
            w.WriteString("decidedBy", decision.DecidedBy);
            w.WriteString("decidedOn", decision.DecidedOn);
        }

        w.WriteString("gate", decision.Gate);
        if (decision.Change is not null)
        {
            w.WriteString("change", decision.Change);
        }

        if (decision.Supersedes.Count > 0)
        {
            w.WriteStartArray("supersedes");
            foreach (var id in decision.Supersedes)
            {
                w.WriteStringValue(id);
            }

            w.WriteEndArray();
        }

        if (decision.SupersededBy is not null)
        {
            w.WriteString("supersededBy", decision.SupersededBy);
        }

        w.WriteEndObject();
    }

    /// <summary>Writes log entries as the value of the current property, each with its record's title where known.</summary>
    public static void WriteEntries(Utf8JsonWriter w, IEnumerable<LogEntry> entries, IReadOnlyDictionary<string, string> titles)
    {
        w.WriteStartArray();
        foreach (var entry in entries)
        {
            w.WriteStartObject();
            w.WriteNumber("seq", entry.Seq);
            w.WriteString("time", entry.Time);
            w.WriteString("record", entry.Record);
            w.WriteString("id", entry.Id);
            w.WriteString("path", entry.Path);
            w.WriteString("event", entry.Event);
            w.WriteString("by", entry.By);
            if (entry.Change is not null)
            {
                w.WriteString("change", entry.Change);
            }

            if (titles.TryGetValue(entry.Path, out var title))
            {
                w.WriteString("title", title);
            }

            w.WriteEndObject();
        }

        w.WriteEndArray();
    }

    /// <summary>One entry as a line for people: its place, time, record, step and who took it, and the record's title.</summary>
    public static string Text(LogEntry entry, IReadOnlyDictionary<string, string> titles) =>
        $"{entry.Seq,4}  {entry.Time}  {entry.Record} {entry.Id} {entry.Event}{(entry.Change is null ? "" : $" by Change {entry.Change},")} by {entry.By}{(titles.TryGetValue(entry.Path, out var title) ? $": {title}" : "")}";
}

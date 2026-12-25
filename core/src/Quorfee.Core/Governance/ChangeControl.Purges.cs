// SPDX-FileCopyrightText: 2026 David Billingham (Quorfee)
//
// SPDX-License-Identifier: MPL-2.0

using System.Text;
using Quorfee.Core.Suites;

namespace Quorfee.Core.Governance;

/// <summary>A Change or decision record a purge rewrites: its kind, id and file now, its file after the purge, and its text after the purge.</summary>
/// <param name="Kind"><c>change</c> or <c>decision</c>.</param>
/// <param name="Id">Its id.</param>
/// <param name="Path">Its file now, from the repository's root.</param>
/// <param name="NewPath">Its file after the purge: the same, unless its name held what is purged.</param>
/// <param name="Text">Its text after the purge. It is given a new salt as it is written.</param>
public sealed record PurgedRecord(string Kind, string Id, string Path, string NewPath, string Text);

public sealed partial class ChangeControl
{
    /// <summary>Whether the purge Change with that id has been applied: a <c>purged</c> step names it.</summary>
    public static bool Applied(LogReport report, string id) =>
        report.Entries.Any(e => e.Event == GovernanceContract.Purged && e.Change == id);

    /// <summary>
    /// Applies an approved purge in one step (M2-09.T2): a <c>purged</c> entry for every record it rewrites, each with
    /// a new salt, and one for the purge's own Change, which marks it applied; recorded with <paramref name="files"/>,
    /// which the caller has already rewritten, as one change. Refused, changing nothing, when the log doesn't verify,
    /// or the Change isn't an approved purge, or it was applied already.
    /// </summary>
    /// <param name="id">The purge's Change.</param>
    /// <param name="records">The records it rewrites, other than its own.</param>
    /// <param name="files">Every other file it rewrote, renamed or removed, as paths from the root, recorded as they now are.</param>
    /// <param name="by">Who applies it.</param>
    public ChangeResult ApplyPurge(string id, IReadOnlyList<PurgedRecord> records, IReadOnlyList<string> files, string by)
    {
        var problems = new List<SuiteProblem>();
        var change = Find(id, problems);
        if (change is null)
        {
            return Refused(null, problems);
        }

        if (change.Purge is null)
        {
            return Refused(change, [new("not-a-purge", change.Path, $"Change {id} isn't a purge, so there is nothing to apply.")]);
        }

        if (change.Status != "approved")
        {
            return Refused(change, [new("not-approved", change.Path, $"Change {id} is {change.Status}. A purge is applied only once whoever holds {change.Gate} has approved it.")]);
        }

        var report = Verify();
        if (Applied(report, id))
        {
            return Refused(change, [new("already-applied", change.Path, $"Change {id} has been applied already. A purge is applied once; anything it missed is a new purge.")]);
        }

        var now = Now(report, problems);
        if (now is null)
        {
            return Refused(change, problems);
        }

        var steps = new List<Step>();
        var removed = new List<(string File, byte[] Bytes)>();
        foreach (var record in records.Where(r => !(r.Kind == GovernanceContract.Change && r.Id == id)))
        {
            var file = DecisionLog.Full(Root, record.Path)!;
            var bytes = File.ReadAllBytes(file);
            if (record.NewPath != record.Path)
            {
                removed.Add((file, bytes));
                steps.Add(new Step(record.Kind, record.Id, record.NewPath, GovernanceContract.Purged, record.Text, null, by, id));
            }
            else
            {
                steps.Add(new Step(record.Kind, record.Id, record.Path, GovernanceContract.Purged, record.Text, bytes, by, id));
            }
        }

        var own = File.ReadAllBytes(DecisionLog.Full(Root, change.Path)!);
        steps.Add(new Step(GovernanceContract.Change, id, change.Path, GovernanceContract.Purged, Encoding.UTF8.GetString(own), own, by, id));

        foreach (var (file, _) in removed)
        {
            File.Delete(file);
        }

        var also = files.Concat(records.Where(r => r.NewPath != r.Path).Select(r => r.Path)).ToList();
        var (entries, failure, informers) = Write(steps, report, now.Value, $"Apply the purge, Change {id}", also);
        if (failure is not null)
        {
            foreach (var (file, bytes) in removed)
            {
                File.WriteAllBytes(file, bytes);
            }

            return new ChangeResult(SuiteOutcome.Failed, change, null, [failure], []);
        }

        return new ChangeResult(SuiteOutcome.Done, change, entries[^1], [], [RecordNotice([.. steps.Select(s => s.Path), .. also]), .. informers]);
    }
}

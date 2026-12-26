// SPDX-FileCopyrightText: 2026 David Billingham (Quorfee)
//
// SPDX-License-Identifier: MPL-2.0

using System.Text;
using Quorfee.Core.Suites;

namespace Quorfee.Core.Governance;

/// <summary>A governance or architecture decision someone proposes, before it becomes a decision record.</summary>
/// <param name="Title">What is decided, in one line.</param>
/// <param name="Gate">The id of the responsibility whose holder decides it.</param>
/// <param name="DraftedBy">Who writes it, as the profile names them: a person, or the role an AI session acts for.</param>
/// <param name="Change">The id of the Change it comes through, if any.</param>
/// <param name="Supersedes">The accepted decisions it would replace once accepted.</param>
/// <param name="Body">The record's body for people, in Markdown. A short one is written from the title when there is none.</param>
public sealed record DecisionRequest(string Title, string Gate, string DraftedBy, string? Change = null, IReadOnlyList<string>? Supersedes = null, string? Body = null);

/// <summary>What a step on a decision did.</summary>
/// <param name="Outcome">Done, Refused or Failed.</param>
/// <param name="Decision">The decision after the step, or as it was when the step was refused, when it could be read.</param>
/// <param name="Entries">The log entries the step added: one for the decision, and one for each decision it superseded.</param>
/// <param name="Problems">Why it was refused or failed.</param>
/// <param name="Notices">What whoever took the step should know.</param>
public sealed record DecisionResult(SuiteOutcome Outcome, DecisionRecord? Decision, IReadOnlyList<LogEntry> Entries, IReadOnlyList<SuiteProblem> Problems, IReadOnlyList<string> Notices);

/// <summary>Decision records (contracts/decision, format decision/1) through the decision log (M2-06.R4).</summary>
public sealed partial class ChangeControl
{
    /// <summary>Proposes a decision: writes its record, <c>proposed</c>, and adds its first log entry.</summary>
    public DecisionResult ProposeDecision(DecisionRequest request)
    {
        var problems = new List<SuiteProblem>();
        Check(request.Title, GovernanceContract.IsLine, "title", "one line of 1 to 200 characters", problems, "decision-not-valid");
        Check(request.DraftedBy, GovernanceContract.IsLine, "who drafts it", "a name of 1 to 200 characters on one line", problems, "decision-not-valid");
        if (request.Change is not null)
        {
            Check(request.Change, GovernanceContract.IsNumber, "change", "a Change's number, of at least four digits", problems, "decision-not-valid");
        }

        var supersedes = request.Supersedes ?? [];
        foreach (var id in supersedes)
        {
            Check(id, GovernanceContract.IsNumber, "each decision it supersedes", "a decision's number, of at least four digits", problems, "decision-not-valid");
        }

        if (supersedes.Distinct(StringComparer.Ordinal).Count() != supersedes.Count)
        {
            problems.Add(new("decision-not-valid", null, "A decision lists each decision it supersedes once."));
        }

        if (Check(request.Gate, GovernanceContract.IsId, "gate", "a responsibility's id, such as approve-suite-change", problems, "decision-not-valid"))
        {
            GateInCatalogue(request.Gate, problems);
        }

        if (problems.Count > 0)
        {
            return RefusedDecision(null, problems);
        }

        var report = Verify();
        if (report.Problems.Count > 0)
        {
            return DecisionLogDoesNotVerify(null, report);
        }

        if (request.Change is { } change && !report.Entries.Any(e => e.Record == GovernanceContract.Change && e.Id == change))
        {
            problems.Add(new("no-such-change", null, $"There is no Change {change} in the decision log for this decision to come through."));
        }

        foreach (var id in supersedes)
        {
            var old = CurrentDecision(report, id, problems);
            if (old is not null && old.Status != "accepted")
            {
                problems.Add(new("decision-not-in-force", old.Path, $"Decision {id} is {old.Status}, so there's nothing in force to supersede. Only an accepted decision is superseded."));
            }
        }

        var now = problems.Count == 0 ? Now(report, problems) : null;
        if (now is null)
        {
            return RefusedDecision(null, problems);
        }

        var next = NextId(report, GovernanceContract.Decision);
        var path = $"{GovernanceContract.DecisionsFolder}/{next}-{Slug(request.Title)}.md";
        var decision = new DecisionRecord(next, request.Title, "proposed", supersedes, null, path, request.Gate, request.DraftedBy, null, null, request.Change);
        var (entries, failure, informers) = Write([new Step(GovernanceContract.Decision, next, path, "proposed", Render(decision, request.Body), null, request.DraftedBy)], report, now.Value, $"Propose decision {next}: {request.Title}", []);
        return failure is not null
            ? new DecisionResult(SuiteOutcome.Failed, null, [], [failure], [])
            : new DecisionResult(SuiteOutcome.Done, decision, entries, [], [
                $"Decision {next} waits at its gate. Whoever holds {request.Gate} accepts it with quorfee decision --accept {next}, or rejects it with --reject {next}.",
                RecordNotice([path]),
                .. informers,
            ]);
    }

    /// <summary>
    /// Accepts or rejects a proposed decision. Accepting one that supersedes others makes each of them
    /// <c>superseded</c>, naming it, in the same step, with an entry for each (the decision contract's rule 8).
    /// </summary>
    /// <param name="id">The decision's id.</param>
    /// <param name="event"><c>accepted</c> or <c>rejected</c>.</param>
    /// <param name="by">Who takes the step, as the profile names them.</param>
    public DecisionResult DecideDecision(string id, string @event, string by)
    {
        if (@event is not ("accepted" or "rejected"))
        {
            throw new ArgumentException($"A decision can't be made {@event} by deciding it.", nameof(@event));
        }

        var problems = new List<SuiteProblem>();
        Check(id, GovernanceContract.IsNumber, "the decision's id", "a number of at least four digits, such as 0001", problems, "decision-not-valid");
        Check(by, GovernanceContract.IsLine, "who takes the step", "a name of 1 to 200 characters on one line", problems, "decision-not-valid");
        if (problems.Count > 0)
        {
            return RefusedDecision(null, problems);
        }

        var report = Verify();
        if (report.Problems.Count > 0)
        {
            return DecisionLogDoesNotVerify(null, report);
        }

        var decision = CurrentDecision(report, id, problems);
        if (decision is null)
        {
            return RefusedDecision(null, problems);
        }

        if (decision.Status != "proposed")
        {
            return RefusedDecision(decision, [new("decision-final", decision.Path, $"Decision {id} is already {decision.Status}. A decision in force is replaced by proposing a new one that supersedes it.")]);
        }

        if (Profiles.ProfileGates.Check(CatalogueRoot, by, decision.Gate, $"{(@event == "accepted" ? "accept" : "reject")} decision {id}", out var holderNotice) is { } notHolder)
        {
            return RefusedDecision(decision, [notHolder]);
        }

        var now = Now(report, problems);
        if (now is null)
        {
            return RefusedDecision(decision, problems);
        }

        var date = Date(now.Value);
        var decided = decision with { Status = @event, DecidedBy = by, DecidedOn = date };
        var steps = new List<Step> { new(GovernanceContract.Decision, id, decision.Path, @event, Edit(ReadText(decision.Path), @event, by, date), Bytes(decision.Path), by) };
        if (@event == "accepted")
        {
            foreach (var replaced in decision.Supersedes)
            {
                var old = CurrentDecision(report, replaced, problems);
                if (old is not null && old.Status != "accepted")
                {
                    problems.Add(new("decision-not-in-force", old.Path, $"Decision {replaced} is {old.Status}, so decision {id} can't supersede it. Reject decision {id}, and propose one that names only decisions in force."));
                }

                if (old is not null)
                {
                    steps.Add(new(GovernanceContract.Decision, replaced, old.Path, "superseded", Edit(ReadText(old.Path), "superseded", null, null, $"superseded-by: {FrontMatter.Quote(id)}"), Bytes(old.Path), by));
                }
            }
        }

        if (problems.Count > 0)
        {
            return RefusedDecision(decision, problems);
        }

        var (entries, failure, informers) = Write(steps, report, now.Value, $"{(@event == "accepted" ? "Accept" : "Reject")} decision {id}: {decision.Title}", []);
        if (failure is not null)
        {
            return new DecisionResult(SuiteOutcome.Failed, null, [], [failure], []);
        }

        var notices = holderNotice is null ? new List<string>() : [holderNotice];
        if (@event == "accepted" && decision.Supersedes.Count > 0)
        {
            notices.Add($"Decision {id} supersedes {string.Join(", ", decision.Supersedes)}, which {(decision.Supersedes.Count == 1 ? "is" : "are")} now superseded.");
        }

        notices.Add(RecordNotice([.. steps.Select(s => s.Path)]));
        notices.AddRange(informers);
        return new DecisionResult(SuiteOutcome.Done, decided, entries, [], notices);
    }

    // The decision with this id as its record now says, found through the log.
    private DecisionRecord? CurrentDecision(LogReport report, string id, List<SuiteProblem> problems)
    {
        var last = report.Entries.LastOrDefault(e => e.Record == GovernanceContract.Decision && e.Id == id);
        var file = last is null ? null : DecisionLog.Full(Root, last.Path);
        if (last is null || file is null || !File.Exists(file))
        {
            problems.Add(new("no-such-decision", null, $"There is no decision {id} in the decision log."));
            return null;
        }

        return Governance.Records.ReadDecision(ReadText(last.Path), last.Path, problems);
    }

    private string ReadText(string path) => Encoding.UTF8.GetString(Bytes(path));

    private byte[] Bytes(string path) => File.ReadAllBytes(DecisionLog.Full(Root, path)!);

    private static string Render(DecisionRecord decision, string? body)
    {
        var fields = new List<(string, string, bool)>
        {
            ("format", GovernanceContract.DecisionFormat, false),
            ("id", decision.Id, true),
            ("title", decision.Title, true),
            ("status", decision.Status, false),
            ("drafted-by", decision.DraftedBy!, true),
            ("gate", decision.Gate, true),
        };
        if (decision.Change is not null)
        {
            fields.Add(("change", decision.Change, true));
        }

        if (decision.Supersedes.Count > 0)
        {
            fields.Add(("supersedes", List(decision.Supersedes), false));
        }

        body ??= $"## Decision\n\n{decision.Title}\n";
        body = body.Replace("\r\n", "\n", StringComparison.Ordinal).TrimStart('\n');
        return $"{FrontMatter.Render(fields)}\n{body}{(body.EndsWith('\n') ? "" : "\n")}";
    }

    private static DecisionResult RefusedDecision(DecisionRecord? decision, IReadOnlyList<SuiteProblem> problems) =>
        new(SuiteOutcome.Refused, decision, [], problems, []);

    private static DecisionResult DecisionLogDoesNotVerify(DecisionRecord? decision, LogReport report) =>
        new(SuiteOutcome.Refused, decision, [], report.Problems, ["Nothing is added to a decision log that doesn't verify. Put right what quorfee log reports, then take the step again."]);
}

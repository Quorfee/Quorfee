// SPDX-FileCopyrightText: 2026 David Billingham (Quorfee)
//
// SPDX-License-Identifier: MPL-2.0

using Quorfee.Core.Governance;
using Quorfee.Core.Suites;
using Quorfee.Core.Tests.Bundles;

namespace Quorfee.Core.Tests.Governance;

/// <summary>Decision records through the decision log (contracts/decision; M2-06.R4).</summary>
public sealed class DecisionTests : IDisposable
{
    private readonly Scratch scratch = new();
    private readonly string root;
    private DateTimeOffset now = new(2026, 10, 1, 15, 40, 0, TimeSpan.Zero);

    public DecisionTests()
    {
        root = scratch.Make("suite");
        ChangeControlTests.WriteGate(root);
    }

    public void Dispose() => scratch.Dispose();

    private ChangeControl Control() => new(root, () => now);

    private DecisionResult Propose(string title, params string[] supersedes) =>
        Control().ProposeDecision(new DecisionRequest(title, ChangeControlTests.Gate, "example-writer", Supersedes: supersedes));

    private string Text(string path) => File.ReadAllText(Path.Combine(root, path));

    private static string Codes(IEnumerable<SuiteProblem> problems) => string.Join(" ", problems.Select(p => p.Code));

    [Fact]
    public void A_decision_is_proposed_accepted_and_superseded_and_every_step_is_logged_and_queryable()
    {
        var first = Propose("Example documents are plain text");
        var proposedText = Text(first.Decision!.Path);
        now = now.AddMinutes(1);
        var accepted = Control().DecideDecision("0001", "accepted", "Example Owner");
        now = now.AddDays(30);
        var second = Propose("Example documents are plain text, one folder per year", "0001");
        now = now.AddMinutes(1);
        var replacing = Control().DecideDecision("0002", "accepted", "Example Owner");

        Assert.Equal(SuiteOutcome.Done, first.Outcome);
        Assert.Equal("decisions/0001-example-documents-are-plain-text.md", first.Decision.Path);
        Assert.StartsWith("---\nformat: decision/1\nid: \"0001\"\ntitle: \"Example documents are plain text\"\nstatus: proposed\ndrafted-by: \"example-writer\"\ngate: \"approve-example-change\"\nsalt: \"", proposedText, StringComparison.Ordinal);
        Assert.Equal(("accepted", "Example Owner", "2026-10-01"), (accepted.Decision!.Status, accepted.Decision.DecidedBy, accepted.Decision.DecidedOn));
        Assert.Contains("supersedes: [\"0001\"]\n", Text(second.Decision!.Path), StringComparison.Ordinal);
        Assert.Equal(SuiteOutcome.Done, replacing.Outcome);
        Assert.Equal(["0002 accepted", "0001 superseded"], replacing.Entries.Select(e => $"{e.Id} {e.Event}"));
        Assert.Equal(replacing.Entries[0].Time, replacing.Entries[1].Time);

        var old = Text(first.Decision.Path);
        Assert.Contains("status: superseded\n", old, StringComparison.Ordinal);
        Assert.Contains("decided-by: \"Example Owner\"\ndecided-on: \"2026-10-01\"\ngate:", old, StringComparison.Ordinal);
        Assert.Contains("superseded-by: \"0002\"\n---\n", old, StringComparison.Ordinal);

        var query = Control().Query("decision");
        Assert.Equal(SuiteOutcome.Done, query.Outcome);
        Assert.Empty(query.Problems);
        Assert.Equal(["0001 proposed", "0001 accepted", "0002 proposed", "0002 accepted", "0001 superseded"], query.Entries.Select(e => $"{e.Id} {e.Event}"));
        Assert.Equal("Example documents are plain text, one folder per year", query.Titles["decisions/0002-example-documents-are-plain-text-one-folder-per-year.md"]);
    }

    [Fact]
    public void Only_an_accepted_decision_is_superseded_and_a_decided_one_is_final()
    {
        Propose("First");
        now = now.AddMinutes(1);

        Assert.Equal("decision-not-in-force", Codes(Propose("Second", "0001").Problems));
        Assert.Equal("no-such-decision", Codes(Propose("Second", "0009").Problems));
        Assert.Equal(SuiteOutcome.Done, Control().DecideDecision("0001", "rejected", "Example Owner").Outcome);
        Assert.Equal("decision-final", Codes(Control().DecideDecision("0001", "accepted", "Example Owner").Problems));
        Assert.Empty(Control().Verify().Problems);
    }

    [Fact]
    public void A_decision_that_names_what_it_supersedes_waits_while_proposed_and_rejecting_it_leaves_the_old_one_in_force()
    {
        Propose("First");
        Control().DecideDecision("0001", "accepted", "Example Owner");
        Propose("Second", "0001");

        Assert.Empty(Control().Verify().Problems);
        Assert.Equal(SuiteOutcome.Done, Control().DecideDecision("0002", "rejected", "Example Owner").Outcome);
        Assert.Contains("status: accepted\n", Text("decisions/0001-first.md"), StringComparison.Ordinal);
        Assert.Empty(Control().Verify().Problems);
    }

    [Fact]
    public void A_decision_coming_through_a_change_names_one_that_is_in_the_log()
    {
        var refused = Control().ProposeDecision(new DecisionRequest("Through a Change", ChangeControlTests.Gate, "example-writer", Change: "0001"));
        Control().Propose(new ChangeRequest("A Change", "A reason", ["profile.md"], ChangeControlTests.Gate, "Example Owner"));
        var proposed = Control().ProposeDecision(new DecisionRequest("Through a Change", ChangeControlTests.Gate, "example-writer", Change: "0001"));

        Assert.Equal("no-such-change", Codes(refused.Problems));
        Assert.Equal(SuiteOutcome.Done, proposed.Outcome);
        Assert.Contains("change: \"0001\"\n", Text(proposed.Decision!.Path), StringComparison.Ordinal);
        Assert.Equal("0001", proposed.Decision.Id);
    }

    [Fact]
    public void Supersedes_and_superseded_by_that_disagree_are_reported()
    {
        Propose("First");
        Control().DecideDecision("0001", "accepted", "Example Owner");
        Propose("Second", "0001");
        Control().DecideDecision("0002", "accepted", "Example Owner");
        var path = Path.Combine(root, "decisions", "0001-first.md");
        File.WriteAllText(path, File.ReadAllText(path).Replace("superseded-by: \"0002\"\n", "", StringComparison.Ordinal));

        var problems = Control().Verify().Problems;

        Assert.Contains(problems, p => p.Code == "record-supersedes-mismatch" && p.Path == "decisions/0002-second.md");
        Assert.Contains(problems, p => p.Code == "record-changed" && p.Path == "decisions/0001-first.md");
    }

    [Theory]
    [InlineData("", ChangeControlTests.Gate, "example-writer")]
    [InlineData("A title", "Not An Id", "example-writer")]
    [InlineData("A title", "approve-something-unknown", "example-writer")]
    [InlineData("A title", ChangeControlTests.Gate, "two\nlines")]
    public void A_decision_that_doesn_t_meet_its_contract_is_refused_and_nothing_is_written(string title, string gate, string by)
    {
        var result = Control().ProposeDecision(new DecisionRequest(title, gate, by));

        Assert.Equal(SuiteOutcome.Refused, result.Outcome);
        Assert.All(result.Problems, p => Assert.True(p.Code is "decision-not-valid" or "gate-unknown", p.Code));
        Assert.False(Directory.Exists(Path.Combine(root, "decisions")));
    }
}

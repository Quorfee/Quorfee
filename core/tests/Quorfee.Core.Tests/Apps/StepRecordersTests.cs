// SPDX-FileCopyrightText: 2026 David Billingham (Quorfee)
//
// SPDX-License-Identifier: MPL-2.0

using Quorfee.Core.Apps;
using Quorfee.Core.Governance;
using Quorfee.Core.Repositories;
using Quorfee.Core.Suites;
using Quorfee.Core.Tests.Bundles;
using Quorfee.Core.Tests.Repositories;

namespace Quorfee.Core.Tests.Apps;

/// <summary>Each Change and decision step recorded through the suite's repository adapter, as one change (M2-07.T5).</summary>
public sealed class StepRecordersTests : IDisposable
{
    private const string Gate = "approve-suite-change";
    private static readonly RepositoryActor Sam = RepositoryActor.Person("Sam Example");
    private readonly Scratch scratch = new();
    private readonly string release;
    private readonly MemoryRepository memory = new();
    private readonly InstalledAdapter adapter;

    public StepRecordersTests()
    {
        release = TestRelease.Write(scratch.Make("release"), "1.0.0");
        adapter = memory.Installed();
    }

    public void Dispose() => scratch.Dispose();

    private SuiteRepository Suite()
    {
        var root = scratch.Make("suite");
        Tests.Governance.ChangeControlTests.WriteGate(root, Gate);
        return Provisioned.Suite(root, release, adapter);
    }

    [Fact]
    public void Proposing_and_approving_a_change_each_record_one_change_with_the_approved_files()
    {
        var suite = Suite();
        var control = StepRecorders.Control(suite.Root, [adapter], out var refusal)!;
        Assert.Null(refusal);
        Assert.Equal(adapter.Package.Id, control.Recorder!.Name);

        var proposed = control.Propose(new ChangeRequest("Add a rule", "Kindness matters.", ["rules/be-kind.md"], Gate, "Sam Example"));
        Assert.Equal(SuiteOutcome.Done, proposed.Outcome);
        var first = memory.History(suite.Root)[^1];
        Assert.Equal("Propose Change 0001: Add a rule", first.Why);
        Assert.Equal("Sam Example", first.By["name"]!.GetValue<string>());
        Assert.Equal(new[] { "changes/0001-add-a-rule.md", "decisions/log.jsonl" }, first.Paths.Order(StringComparer.Ordinal));
        Assert.Contains(proposed.Notices, n => n.Contains("as one change through the repository adapter", StringComparison.Ordinal));
        Assert.DoesNotContain(proposed.Notices, n => n.Contains("isn't kept", StringComparison.Ordinal));

        AppFixture.Write(suite.Root, "rules/be-kind.md", AppFixture.Item("be-kind"));
        var approved = control.Decide("0001", "approved", "Alex Example");
        Assert.Equal(SuiteOutcome.Done, approved.Outcome);
        var second = memory.History(suite.Root)[^1];
        Assert.Equal("Approve Change 0001: Add a rule", second.Why);
        Assert.Equal("Alex Example", second.By["name"]!.GetValue<string>());
        Assert.Equal(new[] { "changes/0001-add-a-rule.md", "decisions/log.jsonl", "rules/be-kind.md" }, second.Paths.Order(StringComparer.Ordinal));
        Assert.Equal(File.ReadAllBytes(Path.Combine(suite.Root, "decisions", "log.jsonl")), second.State["decisions/log.jsonl"]);
        Assert.Empty(control.Verify().Problems);
    }

    [Fact]
    public void Decision_steps_record_every_record_they_write()
    {
        var suite = Suite();
        var control = StepRecorders.Control(suite.Root, [adapter], out _)!;
        control.ProposeDecision(new DecisionRequest("Use one log", Gate, "Sam Example"));
        control.DecideDecision("0001", "accepted", "Sam Example");
        control.ProposeDecision(new DecisionRequest("Use two logs", Gate, "Sam Example", Supersedes: ["0001"]));
        var accepted = control.DecideDecision("0002", "accepted", "Sam Example");
        Assert.Equal(SuiteOutcome.Done, accepted.Outcome);
        var last = memory.History(suite.Root)[^1];
        Assert.Equal("Accept decision 0002: Use two logs", last.Why);
        Assert.Equal(new[] { "decisions/0001-use-one-log.md", "decisions/0002-use-two-logs.md", "decisions/log.jsonl" }, last.Paths.Order(StringComparer.Ordinal));
    }

    [Fact]
    public void A_step_the_adapter_cant_record_is_put_back()
    {
        var suite = Suite();
        var control = StepRecorders.Control(suite.Root, [adapter], out _)!;
        var log = Path.Combine(suite.Root, "decisions", "log.jsonl");
        var before = File.Exists(log) ? File.ReadAllBytes(log) : null;
        var changes = memory.History(suite.Root).Count;
        memory.Refuse["record"] = 1;

        var step = control.Propose(new ChangeRequest("Add a rule", "Kindness matters.", ["rules/be-kind.md"], Gate, "Sam Example"));
        Assert.Equal(SuiteOutcome.Failed, step.Outcome);
        Assert.Equal("repository-failed", Assert.Single(step.Problems).Code);
        Assert.False(File.Exists(Path.Combine(suite.Root, "changes", "0001-add-a-rule.md")));
        Assert.Equal(before, File.Exists(log) ? File.ReadAllBytes(log) : null);
        Assert.Equal(changes, memory.History(suite.Root).Count);
        Assert.Equal(SuiteOutcome.Done, control.Propose(new ChangeRequest("Add a rule", "Kindness matters.", ["rules/be-kind.md"], Gate, "Sam Example")).Outcome);
    }

    [Fact]
    public void An_app_inside_the_suite_records_in_the_suites_repository()
    {
        var suite = Suite();
        AppRepositories.MakeInSuite(suite, "First App", "first-app", Sam);
        var app = Path.Combine(suite.Root, "apps", "first-app");
        var control = StepRecorders.Control(app, [adapter], out _)!;
        Assert.Equal(suite.Root, control.CatalogueRoot);
        Assert.Equal(SuiteOutcome.Done, control.Propose(new ChangeRequest("Say what it is for", "Clarity.", ["app.md"], Gate, "Sam Example")).Outcome);
        Assert.Contains("apps/first-app/decisions/log.jsonl", memory.History(suite.Root)[^1].Paths);
    }

    [Fact]
    public void A_standalone_app_records_in_its_own_repository()
    {
        var suite = Suite();
        var app = Path.Combine(scratch.Path, "second-app");
        AppRepositories.MakeStandalone(suite, app, "Second App", "second-app", Sam);
        var control = StepRecorders.Control(app, [adapter], out _)!;
        Assert.Equal(SuiteOutcome.Done, control.Propose(new ChangeRequest("Say what it is for", "Clarity.", ["app.md"], Gate, "Sam Example")).Outcome);
        Assert.Contains("decisions/log.jsonl", memory.History(app)[^1].Paths);
    }

    [Fact]
    public void Without_an_adapter_the_step_is_written_and_its_history_isnt_kept()
    {
        var root = scratch.Make("plain");
        Tests.Governance.ChangeControlTests.WriteGate(root, Gate);
        var control = StepRecorders.Control(root, [adapter], out var refusal)!;
        Assert.Null(refusal);
        Assert.Null(control.Recorder);
        var step = control.Propose(new ChangeRequest("Add a rule", "Kindness matters.", ["rules/be-kind.md"], Gate, "Sam Example"));
        Assert.Equal(SuiteOutcome.Done, step.Outcome);
        Assert.Contains(step.Notices, n => n.Contains("history isn't kept", StringComparison.Ordinal));
        Assert.True(File.Exists(Path.Combine(root, "changes", "0001-add-a-rule.md")));
    }

    [Fact]
    public void A_bound_adapter_that_isnt_installed_refuses_the_step()
    {
        var suite = Suite();
        Assert.Null(StepRecorders.Control(suite.Root, [], out var refusal));
        Assert.Equal("adapter-not-installed", refusal!.Code);
    }
}

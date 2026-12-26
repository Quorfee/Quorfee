// SPDX-FileCopyrightText: 2026 David Billingham (Quorfee)
//
// SPDX-License-Identifier: MPL-2.0

using System.Text;
using Quorfee.Core.Apps;
using Quorfee.Core.Governance;
using Quorfee.Core.Repositories;
using Quorfee.Core.Suites;
using Quorfee.Core.Tests.Bundles;
using Quorfee.Core.Tests.Repositories;

namespace Quorfee.Core.Tests.Apps;

/// <summary>Information revealed by accident purged from a suite and its history, as a gated Change (M2-09.R1 to R3).</summary>
public sealed class PurgesTests : IDisposable
{
    private const string Sentence = "the riverside office closes next spring and its team moves north";
    private const string Plan = "ideas/next-year.md";
    private static readonly RepositoryActor Sam = RepositoryActor.Person("Sam Example");
    private readonly Scratch scratch = new();
    private readonly string release;

    public PurgesTests()
    {
        release = TestRelease.Write(scratch.Make("release"), "1.0.0");
    }

    public void Dispose() => scratch.Dispose();

    // A suite whose plan held the sentence across three recorded changes: written, wrapped across a line, then a
    // Change, approved, whose reason held it too.
    private (SuiteRepository Suite, MemoryRepository Memory, InstalledAdapter Adapter) Suite(bool purges = true, string text = Sentence)
    {
        var memory = new MemoryRepository { Purges = purges };
        var adapter = memory.Installed();
        var root = scratch.Make("suite");
        Tests.Governance.ChangeControlTests.WriteGate(root, Purges.Gate);
        var suite = Provisioned.Suite(root, release, adapter);
        Provisioned.Record(suite, adapter, "Start the plan.", (Plan, $"# Next year\n\nWe heard {text}.\n"));
        Provisioned.Record(suite, adapter, "Wrap the plan.", (Plan, $"# Next year\n\nWe heard {text.Replace(" and ", "\nand ", StringComparison.Ordinal)}.\n"));
        var control = StepRecorders.Control(root, [adapter], out _)!;
        var proposed = control.Propose(new ChangeRequest("Plan next year", $"Because {text}.", [Plan], Purges.Gate, "Sam Example"));
        Assert.Equal(SuiteOutcome.Done, proposed.Outcome);
        Assert.Equal(SuiteOutcome.Done, control.Decide(proposed.Change!.Id, "approved", "Sam Example").Outcome);
        return (suite, memory, adapter);
    }

    private static void Approve(SuiteRepository suite, InstalledAdapter adapter, string id) =>
        Assert.Equal(SuiteOutcome.Done, StepRecorders.Control(suite.Root, [adapter], out _)!.Decide(id, "approved", "Sam Example").Outcome);

    private static bool HoldsARun(string text, string of)
    {
        var words = of.Split(' ');
        var flat = string.Join(' ', text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
        return Enumerable.Range(0, words.Length - 2).Any(i => flat.Contains(string.Join(' ', words.Skip(i).Take(3)), StringComparison.Ordinal));
    }

    [Fact]
    public void A_purge_is_proposed_naming_where_but_never_what()
    {
        var (suite, _, adapter) = Suite();
        var report = Purges.Propose(suite.Root, Sentence, "confidential", "news about an office, not yet told", null, Sam, [adapter]);
        Assert.Equal(SuiteOutcome.Done, report.Outcome);
        var change = report.Change!;
        Assert.Equal((Purges.Title, Purges.Gate, "proposed", "confidential"), (change.Title, change.Gate, change.Status, change.Purge));
        Assert.Contains(Plan, change.Affects);
        Assert.Contains(change.Affects, a => a.StartsWith("changes/0001-", StringComparison.Ordinal));
        Assert.False(HoldsARun(File.ReadAllText(Path.Combine(suite.Root, change.Path)), Sentence));
        Assert.Contains(report.Notices, n => n.Contains($"quorfee purge --apply {change.Id}", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData("that the riverside office closes", Sentence, "purge-record-holds-it")]
    [InlineData("a sentence", "nowhere in this suite at all", "purge-not-found")]
    [InlineData("a sentence", "   ", "purge-not-valid")]
    public void A_purge_that_cant_be_proposed_is_refused(string described, string text, string code)
    {
        var (suite, _, adapter) = Suite();
        var report = Purges.Propose(suite.Root, text, "other", described, null, Sam, [adapter]);
        Assert.Equal(SuiteOutcome.Refused, report.Outcome);
        Assert.Equal(code, Assert.Single(report.Problems).Code);
        Assert.False(Directory.Exists(Path.Combine(suite.Root, "changes")) && Directory.EnumerateFiles(Path.Combine(suite.Root, "changes")).Count() > 1);
    }

    [Fact]
    public void A_kind_that_isnt_one_of_the_four_is_refused() =>
        Assert.Equal("purge-not-valid", Assert.Single(Purges.Propose(Suite().Suite.Root, Sentence, "secret", "an office", null, Sam, []).Problems).Code);

    [Fact]
    public void A_purge_is_applied_only_once_approved_and_only_once()
    {
        var (suite, _, adapter) = Suite();
        var id = Purges.Propose(suite.Root, Sentence, "confidential", "news about an office", null, Sam, [adapter]).Change!.Id;
        var before = Directory.EnumerateFiles(suite.Root, "*", SearchOption.AllDirectories).ToDictionary(f => f, File.ReadAllBytes);

        var refused = Purges.Apply(suite.Root, id, Sentence, Sam, [adapter]);
        Assert.Equal("not-approved", Assert.Single(refused.Problems).Code);
        Assert.Equal(before.Keys.Order(), Directory.EnumerateFiles(suite.Root, "*", SearchOption.AllDirectories).Order());
        Assert.All(before, f => Assert.Equal(f.Value, File.ReadAllBytes(f.Key)));
        Assert.DoesNotContain(RepositoryCheck.Check(suite.Root, [adapter]).Problems, p => p.Code == "purge-not-applied");

        Approve(suite, adapter, id);
        Assert.Contains(RepositoryCheck.Check(suite.Root, [adapter]).Problems, p => p.Code == "purge-not-applied");
        Assert.Equal(SuiteOutcome.Done, Purges.Apply(suite.Root, id, Sentence, Sam, [adapter]).Outcome);
        Assert.DoesNotContain(RepositoryCheck.Check(suite.Root, [adapter]).Problems, p => p.Code == "purge-not-applied");
        Assert.Equal("already-applied", Assert.Single(Purges.Apply(suite.Root, id, Sentence, Sam, [adapter]).Problems).Code);
        Assert.Equal("not-a-purge", Assert.Single(Purges.Apply(suite.Root, "0001", Sentence, Sam, [adapter]).Problems).Code);
    }

    [Fact]
    public void An_applied_purge_leaves_the_text_in_no_file_no_version_and_no_record()
    {
        var (suite, memory, adapter) = Suite();
        var setUp = memory.Requests.Count;
        var id = Purges.Propose(suite.Root, Sentence, "confidential", "news about an office", null, Sam, [adapter]).Change!.Id;
        Approve(suite, adapter, id);
        var applied = Purges.Apply(suite.Root, id, Sentence, Sam, [adapter]);
        Assert.Equal(SuiteOutcome.Done, applied.Outcome);
        Assert.NotEmpty(applied.Informers);

        Assert.Contains(Purges.Placeholder, File.ReadAllText(Path.Combine(suite.Root, Plan)));
        foreach (var file in Directory.EnumerateFiles(suite.Root, "*", SearchOption.AllDirectories))
        {
            Assert.False(HoldsARun(File.ReadAllText(file), Sentence), file);
        }

        foreach (var change in memory.History(suite.Root))
        {
            Assert.False(HoldsARun(change.Why, Sentence), change.Why);
            Assert.All(change.State.Values, bytes => Assert.False(HoldsARun(Encoding.UTF8.GetString(bytes), Sentence)));
        }

        // The log verifies, with a purged step for the Change that held it and, last, one marking the purge applied.
        var log = new ChangeControl(suite.Root).Verify();
        Assert.Empty(log.Problems);
        var purged = log.Entries.Where(e => e.Event == GovernanceContract.Purged).ToList();
        Assert.Equal(["0001", id], purged.Select(e => e.Id));
        Assert.All(purged, e => Assert.Equal((id, purged[0].Time), (e.Change, e.Time)));
        Assert.True(ChangeControl.Applied(log, id));

        // Since the suite was set up, only the adapter's purge was given the text; nothing else it was asked held it.
        var asked = memory.Requests.Skip(setUp).ToList();
        Assert.Contains(Sentence, Assert.Single(asked, r => r.Operation == "purge").Input["texts"]!.AsArray().Select(t => t!.GetValue<string>()));
        Assert.All(asked.Where(r => r.Operation != "purge"), r => Assert.False(HoldsARun(r.Input.ToJsonString(), Sentence)));
    }

    [Fact]
    public void An_adapter_that_cant_purge_history_leaves_the_current_files_clean_and_says_so()
    {
        var (suite, memory, adapter) = Suite(purges: false);
        var id = Purges.Propose(suite.Root, Sentence, "personal", "someone's move", null, Sam, [adapter]).Change!.Id;
        Approve(suite, adapter, id);
        var applied = Purges.Apply(suite.Root, id, Sentence, Sam, [adapter]);
        Assert.Equal(SuiteOutcome.Done, applied.Outcome);
        Assert.False(HoldsARun(File.ReadAllText(Path.Combine(suite.Root, Plan)), Sentence));
        Assert.DoesNotContain(memory.Requests, r => r.Operation == "purge");
        var history = Assert.Single(applied.Informers, i => i.Summary.Contains("can't rewrite its history", StringComparison.Ordinal));
        Assert.True(history.Options.Count >= 2);
    }

    [Fact]
    public void A_purged_credential_must_be_replaced()
    {
        var secret = "PASS" + "WORD=correct-horse-battery-staple";
        var (suite, _, adapter) = Suite(text: $"the shared login is {secret} for everyone");
        var id = Purges.Propose(suite.Root, secret, "credential", "a shared login", null, Sam, [adapter]).Change!.Id;
        Approve(suite, adapter, id);
        var applied = Purges.Apply(suite.Root, id, secret, Sam, [adapter]);
        Assert.Contains(applied.Informers, i => i.Summary.Contains("must be replaced", StringComparison.Ordinal));
        Assert.DoesNotContain(applied.Informers, i => i.Summary.Contains(secret, StringComparison.Ordinal));
    }

    [Fact]
    public void A_title_cut_short_in_a_record_file_name_is_purged_from_it()
    {
        var (suite, _, adapter) = Suite();
        var control = StepRecorders.Control(suite.Root, [adapter], out _)!;
        var told = control.Propose(new ChangeRequest($"Announce that {Sentence}", "Planning.", [Plan], Purges.Gate, "Sam Example")).Change!;
        Assert.DoesNotContain(Sentence.Replace(' ', '-'), told.Path, StringComparison.Ordinal);

        var report = Purges.Propose(suite.Root, Sentence, "confidential", "news about an office", null, Sam, [adapter]);
        Assert.Equal(SuiteOutcome.Done, report.Outcome);
        Assert.Contains("changes/0002-announce-that-purged.md", report.Change!.Affects);
        Approve(suite, adapter, report.Change.Id);
        Assert.Equal(SuiteOutcome.Done, Purges.Apply(suite.Root, report.Change.Id, Sentence, Sam, [adapter]).Outcome);
        Assert.True(File.Exists(Path.Combine(suite.Root, "changes/0002-announce-that-purged.md")));
        Assert.False(File.Exists(Path.Combine(suite.Root, told.Path)));
        Assert.Empty(new ChangeControl(suite.Root).Verify().Problems);
    }

    [Fact]
    public void A_text_a_record_holds_escaped_is_purged_and_the_log_still_verifies()
    {
        const string quoted = "the \"Zebra\" plant shuts next autumn for good";
        var (suite, _, adapter) = Suite();
        var control = StepRecorders.Control(suite.Root, [adapter], out _)!;
        var told = control.Propose(new ChangeRequest($"Say {quoted}", "Planning.", [Plan], Purges.Gate, "Sam Example")).Change!;
        Assert.Contains("\\\"Zebra\\\"", File.ReadAllText(Path.Combine(suite.Root, told.Path)), StringComparison.Ordinal);

        var id = Purges.Propose(suite.Root, quoted, "confidential", "news about a plant", null, Sam, [adapter]).Change!.Id;
        Approve(suite, adapter, id);
        Assert.Equal(SuiteOutcome.Done, Purges.Apply(suite.Root, id, quoted, Sam, [adapter]).Outcome);
        Assert.All(Directory.EnumerateFiles(suite.Root, "*", SearchOption.AllDirectories), f => Assert.DoesNotContain("Zebra", File.ReadAllText(f), StringComparison.Ordinal));
        Assert.Empty(new ChangeControl(suite.Root).Verify().Problems);
    }

    [Fact]
    public void A_purge_that_would_rename_a_file_onto_another_is_refused()
    {
        var (suite, _, adapter) = Suite();
        Provisioned.Record(suite, adapter, "Two ideas.", ("ideas/riverside-office.md", "a\n"), ("ideas/purged.md", "b\n"));
        var report = Purges.Propose(suite.Root, "riverside office", "confidential", "an office", null, Sam, [adapter]);
        var problem = Assert.Single(report.Problems);
        Assert.Equal(("purge-path-taken", "ideas/purged.md"), (problem.Code, problem.Path));
        Assert.Equal("b\n", File.ReadAllText(Path.Combine(suite.Root, "ideas/purged.md")));
    }

    [Fact]
    public void A_name_the_decision_log_holds_is_refused_saying_why()
    {
        var (suite, _, adapter) = Suite();
        var problem = Assert.Single(Purges.Propose(suite.Root, "Sam Example", "personal", "a name", null, Sam, [adapter]).Problems);
        Assert.Equal("purge-in-log", problem.Code);
        Assert.Contains("as the name of who took a step", problem.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void What_nothing_holds_is_refused_naming_what_couldnt_be_read()
    {
        // The test adapter declares proposals but refuses to list them, so the refusal says so.
        var (suite, _, adapter) = Suite();
        var problem = Assert.Single(Purges.Propose(suite.Root, "nowhere in this suite at all", "other", "a sentence", null, Sam, [adapter]).Problems);
        Assert.Equal("purge-not-found", problem.Code);
        Assert.Contains("couldn't read the suite's proposals", problem.Message, StringComparison.Ordinal);
        Assert.Contains("other branches and tags", problem.Message, StringComparison.Ordinal);
    }
}

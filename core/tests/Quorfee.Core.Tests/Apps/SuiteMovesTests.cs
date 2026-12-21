// SPDX-FileCopyrightText: 2026 David Billingham (Quorfee)
//
// SPDX-License-Identifier: MPL-2.0

using Quorfee.Core.Apps;
using Quorfee.Core.Repositories;
using Quorfee.Core.Suites;
using Quorfee.Core.Tests.Bundles;
using Quorfee.Core.Tests.Repositories;

namespace Quorfee.Core.Tests.Apps;

/// <summary>A suite moved to another repository adapter, with its whole history, as a suite-level Change (M2-07.R2).</summary>
public sealed class SuiteMovesTests : IDisposable
{
    private const string Other = "example/other";
    private static readonly RepositoryActor Sam = RepositoryActor.Person("Sam Example");
    private readonly Scratch scratch = new();
    private readonly string release;
    private readonly MemoryRepository memory = new();
    private readonly MemoryRepository other = new();
    private readonly InstalledAdapter adapter;
    private readonly InstalledAdapter otherAdapter;

    public SuiteMovesTests()
    {
        release = TestRelease.Write(scratch.Make("release"), "1.0.0");
        adapter = memory.Installed();
        otherAdapter = other.Installed(Other);
    }

    public void Dispose() => scratch.Dispose();

    private SuiteRepository Suite()
    {
        var root = scratch.Make("suite");
        Tests.Governance.ChangeControlTests.WriteGate(root, SuiteMoves.Gate);
        Provisioned.Suite(root, release, adapter);
        return new SuiteRepository(root, [adapter, otherAdapter]);
    }

    private static void Approve(SuiteRepository suite, string id) =>
        Assert.Equal(SuiteOutcome.Done, StepRecorders.Control(suite.Root, suite.Installed, out _)!.Decide(id, "approved", "Sam Example").Outcome);

    [Fact]
    public void A_suite_moves_with_its_whole_history_once_the_change_is_approved()
    {
        var suite = Suite();
        var proposed = SuiteMoves.Propose(suite, Other, Sam);
        Assert.Equal(SuiteOutcome.Done, proposed.Outcome);
        Assert.Equal("Move the suite to the repository adapter example/other", proposed.Change!.Title);
        var to = Path.Combine(scratch.Path, "moved");
        Assert.Equal("not-approved", Assert.Single(SuiteMoves.Apply(suite, proposed.Change.Id, to, Sam).Problems).Code);
        Assert.False(Directory.Exists(to));

        Approve(suite, proposed.Change.Id);
        var before = memory.History(suite.Root);
        var moved = SuiteMoves.Apply(suite, proposed.Change.Id, to, Sam);
        Assert.Equal(SuiteOutcome.Done, moved.Outcome);
        Assert.Equal(to, moved.Location);

        var after = other.History(to);
        Assert.Equal(before.Count + 1, after.Count);
        Assert.Equal(before.Select(c => (c.Why, c.Time)), after.Take(before.Count).Select(c => (c.Why, c.Time)));
        Assert.Equal(["profile.md"], after[^1].Paths);
        Assert.Equal("Move the suite to the repository adapter example/other, as Change 0001 approved.", after[^1].Why);
        Assert.Equal(Other, new SuiteRepository(to).BoundAdapter());
        Assert.Equal(adapter.Package.Id, new SuiteRepository(suite.Root).BoundAdapter());

        // Only the profile's repository binding differs between the two folders.
        var oldFiles = AppRepositories.FilesUnder(suite.Root, [".store"], "").ToDictionary(f => f.Path, f => f.Content!);
        var newFiles = AppRepositories.FilesUnder(to, [".store"], "").ToDictionary(f => f.Path, f => f.Content!);
        Assert.Equal(oldFiles.Keys.Order(), newFiles.Keys.Order());
        Assert.Equal(["profile.md"], oldFiles.Keys.Where(k => !oldFiles[k].AsSpan().SequenceEqual(newFiles[k])));
        Assert.True(RepositoryCheck.Check(to, [otherAdapter]).IsValid);
    }

    [Fact]
    public void A_move_is_refused_when_it_cant_be_done()
    {
        var suite = Suite();
        Assert.Equal("adapter-not-installed", Assert.Single(SuiteMoves.Propose(suite, "example/missing", Sam).Problems).Code);
        Assert.Equal("same-adapter", Assert.Single(SuiteMoves.Propose(suite, adapter.Package.Id, Sam).Problems).Code);

        var id = SuiteMoves.Propose(suite, Other, Sam).Change!.Id;
        Approve(suite, id);
        var full = scratch.Make("full");
        File.WriteAllText(Path.Combine(full, "x.txt"), "x");
        Assert.Equal("not-empty", Assert.Single(SuiteMoves.Apply(suite, id, full, Sam).Problems).Code);
        Assert.Equal("inside-the-suite", Assert.Single(SuiteMoves.Apply(suite, id, Path.Combine(suite.Root, "moved"), Sam).Problems).Code);

        File.WriteAllText(Path.Combine(suite.Root, "rules", "unrecorded.md"), "Not recorded.\n");
        Assert.Equal("suite-not-recorded", Assert.Single(SuiteMoves.Apply(suite, id, Path.Combine(scratch.Path, "moved"), Sam).Problems).Code);
    }

    [Fact]
    public void Only_a_move_applies()
    {
        var suite = Suite();
        var control = StepRecorders.Control(suite.Root, suite.Installed, out _)!;
        control.Propose(new Quorfee.Core.Governance.ChangeRequest("Something else", "Because.", ["profile.md"], SuiteMoves.Gate, "Sam Example"));
        Approve(suite, "0001");
        Assert.Equal("not-a-move", Assert.Single(SuiteMoves.Apply(suite, "0001", Path.Combine(scratch.Path, "moved"), Sam).Problems).Code);
    }

    [Fact]
    public void A_failed_import_removes_the_new_folder()
    {
        var suite = Suite();
        var id = SuiteMoves.Propose(suite, Other, Sam).Change!.Id;
        Approve(suite, id);
        other.Refuse["import"] = 1;
        var to = Path.Combine(scratch.Path, "moved");
        Assert.Equal(SuiteOutcome.Failed, SuiteMoves.Apply(suite, id, to, Sam).Outcome);
        Assert.False(Directory.Exists(to));
    }

    [Fact]
    public void A_binding_is_replaced_or_added_and_nothing_else_changes()
    {
        var profile = "---\nformat: profile/1\ninterview: \"done\"\nadapters:\n  repository: \"example/memory\"\n  storage: \"example/files\"\n---\n\nBody.\n";
        Assert.Equal(profile.Replace("example/memory", Other, StringComparison.Ordinal), ProfileBindings.WithBinding(profile, "repository", Other));
        var none = "---\nformat: profile/1\n---\n\nBody.\n";
        Assert.Equal(Other, ProfileBindings.Read(ProfileBindings.WithBinding(none, "repository", Other))["repository"]);
        Assert.EndsWith("\n\nBody.\n", ProfileBindings.WithBinding(none, "repository", Other), StringComparison.Ordinal);
    }
}

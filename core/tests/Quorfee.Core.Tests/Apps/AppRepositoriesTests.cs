// SPDX-FileCopyrightText: 2026 David Billingham (Quorfee)
//
// SPDX-License-Identifier: MPL-2.0

using System.Text.Json.Nodes;
using Quorfee.Core.Apps;
using Quorfee.Core.Repositories;
using Quorfee.Core.Suites;
using Quorfee.Core.Tests.Bundles;
using Quorfee.Core.Tests.Repositories;

namespace Quorfee.Core.Tests.Apps;

/// <summary>Making apps, inside a suite or standalone, and moving one out with its history (M2-07.R3, M2-07.T4).</summary>
public sealed class AppRepositoriesTests : IDisposable
{
    private static readonly RepositoryActor Sam = RepositoryActor.Person("Sam Example");
    private readonly Scratch scratch = new();
    private readonly string release;
    private readonly MemoryRepository memory = new();
    private readonly InstalledAdapter adapter;

    public AppRepositoriesTests()
    {
        release = TestRelease.Write(scratch.Make("release"), "1.0.0");
        adapter = memory.Installed();
    }

    public void Dispose() => scratch.Dispose();

    private SuiteRepository Suite(string name = "suite") => Provisioned.Suite(scratch.Make(name), release, adapter);

    [Fact]
    public void An_app_made_inside_the_suite_is_recorded_on_the_suites_version()
    {
        var suite = Suite();
        var step = AppRepositories.MakeInSuite(suite, "Golf Club", "golf-club", Sam);

        Assert.Equal(SuiteOutcome.Done, step.Outcome);
        Assert.Equal(new AppMade("golf-club", "Golf Club", "0.1.0", false, Path.Combine(suite.Root, "apps", "golf-club")), step.App);
        Assert.True(Directory.Exists(Path.Combine(suite.Root, "apps", "golf-club", "requirements")));
        var recorded = memory.History(suite.Root)[^1];
        Assert.Equal("Add the app Golf Club.", recorded.Why);
        Assert.Equal(["apps/golf-club/app.md"], recorded.Paths);
        Assert.Equal("Sam Example", recorded.By["name"]!.GetValue<string>());
        Assert.True(AppInheritance.CheckInSuite(suite.Root, "golf-club").IsValid);
    }

    [Fact]
    public void Without_an_adapter_the_app_is_made_and_its_history_isnt_kept()
    {
        var root = scratch.Make("plain");
        var suite = new SuiteRepository(root);
        suite.Init(release, "Plain", "plain", new PlaceholderProfileInterview());
        var step = AppRepositories.MakeInSuite(suite, "Golf Club", "golf-club", Sam);
        Assert.Equal(SuiteOutcome.Done, step.Outcome);
        Assert.Contains(AppRepositories.NoHistoryNotice, step.Notices);
    }

    [Fact]
    public void An_app_needs_a_suite_a_new_id_and_a_name()
    {
        var suite = Suite();
        AppRepositories.MakeInSuite(suite, "Golf Club", "golf-club", Sam);
        Assert.Equal("app-exists", Assert.Single(AppRepositories.MakeInSuite(suite, "Golf", "golf-club", Sam).Problems).Code);
        Assert.Equal("id-invalid", Assert.Single(AppRepositories.MakeInSuite(suite, "Golf", "Golf Club", Sam).Problems).Code);
        Assert.Equal("name-invalid", Assert.Single(AppRepositories.MakeInSuite(suite, "two\nlines", "two-lines", Sam).Problems).Code);
        var notASuite = new SuiteRepository(scratch.Make("nothing"), [adapter]);
        Assert.Contains(AppRepositories.MakeInSuite(notASuite, "Golf", "golf", Sam).Problems, p => p.Code == "not-a-suite");
    }

    [Fact]
    public void A_failed_record_removes_the_app_again()
    {
        var suite = Suite();
        memory.Refuse["record"] = 1;
        var step = AppRepositories.MakeInSuite(suite, "Golf Club", "golf-club", Sam);
        Assert.Equal(SuiteOutcome.Failed, step.Outcome);
        Assert.Equal("repository-failed", Assert.Single(step.Problems).Code);
        Assert.False(Directory.Exists(Path.Combine(suite.Root, "apps", "golf-club")));
    }

    [Fact]
    public void A_standalone_app_pins_the_suites_recorded_version_and_is_listed()
    {
        var suite = Suite();
        var target = Path.Combine(scratch.Path, "tennis");
        var step = AppRepositories.MakeStandalone(suite, target, "Tennis", "tennis", Sam);

        Assert.Equal(SuiteOutcome.Done, step.Outcome);
        var report = AppInheritance.CheckStandalone(target);
        Assert.True(report.IsValid, string.Join("; ", report.Problems));
        Assert.Equal("0.1.0", report.Stamp!.SuiteVersion);
        Assert.Equal("../suite", report.Stamp.Source);
        Assert.Contains(report.Stamp.Files, f => f.Path == "profile.md");
        Assert.Equal("Make the app repository for Tennis, inheriting Example Suite version 0.1.0.", memory.History(target)[^1].Why);

        var listed = SuiteDescription.ReadApps(File.ReadAllText(Path.Combine(suite.Root, "suite.md")), []);
        Assert.Equal([new StandaloneApp("tennis", "../tennis")], listed);
        Assert.Equal("List the standalone app Tennis, at ../tennis.", memory.History(suite.Root)[^1].Why);

        var app = Assert.Single(suite.Status().Apps);
        Assert.Equal(new SuiteApp("tennis", true, "0.1.0", "../tennis"), app);
    }

    [Fact]
    public void A_standalone_app_needs_the_suites_adapter_and_a_folder_of_its_own()
    {
        var suite = Suite();
        var plain = new SuiteRepository(scratch.Make("plain"));
        plain.Init(release, "Plain", "plain", new PlaceholderProfileInterview());
        Assert.Equal("no-repository-adapter", Assert.Single(AppRepositories.MakeStandalone(plain, Path.Combine(scratch.Path, "a"), "A", "a", Sam).Problems).Code);

        var full = scratch.Make("full");
        File.WriteAllText(Path.Combine(full, "keep.txt"), "the owner's");
        Assert.Equal("not-empty", Assert.Single(AppRepositories.MakeStandalone(suite, full, "A", "a", Sam).Problems).Code);
        Assert.Equal("inside-the-suite", Assert.Single(AppRepositories.MakeStandalone(suite, Path.Combine(suite.Root, "apps", "a"), "A", "a", Sam).Problems).Code);

        var elsewhere = new SuiteRepository(suite.Root);
        Assert.Equal("adapter-not-installed", Assert.Single(AppRepositories.MakeStandalone(elsewhere, Path.Combine(scratch.Path, "b"), "B", "b", Sam).Problems).Code);
    }

    [Fact]
    public void If_the_suite_cant_list_it_the_standalone_app_is_removed_and_suite_md_put_back()
    {
        var suite = Suite();
        var before = File.ReadAllText(Path.Combine(suite.Root, "suite.md"));
        var target = Path.Combine(scratch.Path, "tennis");
        var program = new FailingSecondRecord(memory);
        var step = AppRepositories.MakeStandalone(new SuiteRepository(suite.Root, [adapter with { Program = program }]), target, "Tennis", "tennis", Sam);
        Assert.Equal(SuiteOutcome.Failed, step.Outcome);
        Assert.False(Directory.Exists(target));
        Assert.Equal(before, File.ReadAllText(Path.Combine(suite.Root, "suite.md")));
    }

    [Fact]
    public void An_app_moves_out_with_its_history_and_its_suite_version()
    {
        var suite = Suite();
        AppRepositories.MakeInSuite(suite, "Golf Club", "golf-club", Sam);
        Provisioned.Record(suite, adapter, "Add a suite rule.", ("rules/be-kind.md", AppFixture.Item("be-kind")));
        Provisioned.Record(suite, adapter, "Add the club's own rule.", ("apps/golf-club/rules/tee-times.md", AppFixture.Item("tee-times")));
        Provisioned.Record(suite, adapter, "Publish 0.2.0.", ("suite.md", AppFixture.Suite("example-suite", "0.2.0")));

        var to = Path.Combine(scratch.Path, "golf");
        var step = AppRepositories.MoveOut(suite, "golf-club", to, Sam);

        Assert.Equal(SuiteOutcome.Done, step.Outcome);
        Assert.Equal(new AppMade("golf-club", "Golf Club", "0.1.0", true, to), step.App);
        var history = memory.History(to);
        Assert.Equal(["Add the app Golf Club.", "Add the club's own rule.", "Pin Example Suite version 0.1.0, which Golf Club inherits, now that it stands alone."], history.Select(c => c.Why));
        Assert.Equal(["app.md"], history[0].Paths);
        Assert.Equal(history[0].Point, Assert.Single(history[1].Parents));
        Assert.True(File.Exists(Path.Combine(to, "rules", "tee-times.md")));
        Assert.True(Directory.Exists(Path.Combine(to, "requirements")));

        var report = AppInheritance.CheckStandalone(to);
        Assert.True(report.IsValid, string.Join("; ", report.Problems));
        Assert.DoesNotContain(report.Stamp!.Files, f => f.Path == "rules/be-kind.md");

        Assert.False(Directory.Exists(Path.Combine(suite.Root, "apps", "golf-club")));
        var moved = memory.History(suite.Root)[^1];
        Assert.Equal("Move the app Golf Club out to its own repository, at ../golf, with its history.", moved.Why);
        Assert.Contains("apps/golf-club/app.md", moved.Paths);
        Assert.DoesNotContain("apps/golf-club/app.md", moved.State.Keys);
        Assert.Equal([new StandaloneApp("golf-club", "../golf")], SuiteDescription.ReadApps(File.ReadAllText(Path.Combine(suite.Root, "suite.md")), []));
    }

    [Fact]
    public void Nothing_moves_out_without_its_history()
    {
        var suite = Suite();
        AppRepositories.MakeInSuite(suite, "Golf Club", "golf-club", Sam);
        File.WriteAllText(Path.Combine(suite.Root, "apps", "golf-club", "notes.md"), "not recorded");
        var step = AppRepositories.MoveOut(suite, "golf-club", Path.Combine(scratch.Path, "golf"), Sam);
        Assert.Equal("app-not-recorded", Assert.Single(step.Problems).Code);
        Assert.Equal("app-missing", Assert.Single(AppRepositories.MoveOut(suite, "nobody", Path.Combine(scratch.Path, "x"), Sam).Problems).Code);
    }

    [Fact]
    public void An_app_on_an_earlier_version_is_checked_against_the_suite_as_it_was()
    {
        var root = scratch.Make("suite");
        AppFixture.Write(root, "rules/be-kind.md", AppFixture.Item("be-kind"));
        var suite = Provisioned.Suite(root, release, adapter);
        AppRepositories.MakeInSuite(suite, "Golf Club", "golf-club", Sam);
        Provisioned.Record(suite, adapter, "Override.", ("apps/golf-club/rules/be-kind.md", AppFixture.Item("be-kind")));
        Provisioned.Record(suite, adapter, "Retire the rule and publish 0.2.0.", ("rules/be-kind.md", null), ("suite.md", AppFixture.Suite("example-suite", "0.2.0")));

        Assert.True(AppInheritance.CheckInSuite(root, "golf-club").IsValid);
        var withHistory = AppInheritance.CheckInSuite(root, "golf-club", adapter.Open());
        Assert.Equal("overrides-inherited", Assert.Single(withHistory.Problems).Code);
        Assert.Contains(withHistory.Problems, p => p.Path == "apps/golf-club/rules/be-kind.md");
        Assert.Contains(RepositoryCheck.Check(root, [adapter]).Problems, p => p.Code == "overrides-inherited");
    }

    [Fact]
    public void A_version_the_suite_never_had_is_a_problem_and_unreadable_history_a_notice()
    {
        var suite = Suite();
        AppRepositories.MakeInSuite(suite, "Golf Club", "golf-club", Sam);
        Provisioned.Record(suite, adapter, "Publish 0.2.0.", ("suite.md", AppFixture.Suite("example-suite", "0.2.0")));
        AppFixture.Write(suite.Root, "apps/golf-club/app.md", AppFixture.App("golf-club", "example-suite", "0.0.5"));

        Assert.Equal("version-unknown", Assert.Single(AppInheritance.CheckInSuite(suite.Root, "golf-club", adapter.Open()).Problems).Code);
        Assert.Contains(AppInheritance.NoAdapterReason, Assert.Single(AppInheritance.CheckInSuite(suite.Root, "golf-club").Notices), StringComparison.Ordinal);

        AppFixture.Write(suite.Root, "apps/golf-club/app.md", AppFixture.App("golf-club", "example-suite", "0.1.0"));
        memory.Refuse["history"] = 1;
        var report = AppInheritance.CheckInSuite(suite.Root, "golf-club", adapter.Open());
        Assert.Empty(report.Problems);
        Assert.Contains("couldn't read it", Assert.Single(report.Notices), StringComparison.Ordinal);
    }

    [Fact]
    public void The_check_scans_dot_folders_but_the_adapters_own()
    {
        var suite = Suite();
        AppFixture.Write(suite.Root, ".store/secret.txt", "password = " + "hunter2hunter2");
        AppFixture.Write(suite.Root, ".tool/settings.txt", "password = " + "hunter2hunter2");

        var report = RepositoryCheck.Check(suite.Root, [adapter]);
        var secret = Assert.Single(report.Problems, p => p.Code == "secret");
        Assert.Equal(".tool/settings.txt", secret.Path);

        var withoutAdapter = RepositoryCheck.Check(suite.Root);
        Assert.DoesNotContain(withoutAdapter.Problems, p => p.Code == "secret");
        Assert.Contains(withoutAdapter.Notices, n => n.Contains(".store, .tool", StringComparison.Ordinal));
    }

    [Fact]
    public void Status_says_when_a_standalone_app_cant_be_read()
    {
        var suite = Suite();
        Provisioned.Record(suite, adapter, "List an app.", ("suite.md", AppFixture.Suite("example-suite", "0.1.0").Replace("---\n#", "apps:\n  - id: \"gone\"\n    location: \"../gone\"\n---\n#", StringComparison.Ordinal)));
        var report = suite.Status();
        Assert.Equal(new SuiteApp("gone", true, null, "../gone"), Assert.Single(report.Apps));
        Assert.Contains(report.Notices, n => n.Contains("isn't at ../gone", StringComparison.Ordinal));
        Assert.Contains(SuiteRepository.StandaloneVersionsNotice, new SuiteRepository(suite.Root).Status().Notices);
    }

    [Fact]
    public void Suite_md_keeps_everything_but_the_apps_it_replaces()
    {
        var document = "---\nformat: suite/1\nid: \"s\"\nname: \"S\"\nversion: \"0.1.0\"\napps:\n  - id: \"old\"\n    location: \"../old\"\nextra: \"kept\"\n---\n# Body\n";
        var written = SuiteDescription.WithApps(document, [new("b", "../b"), new("a", "../a")]);
        Assert.Equal([new StandaloneApp("a", "../a"), new StandaloneApp("b", "../b")], SuiteDescription.ReadApps(written, []));
        Assert.Contains("extra: \"kept\"", written, StringComparison.Ordinal);
        Assert.EndsWith("---\n# Body\n", written, StringComparison.Ordinal);
        Assert.DoesNotContain("apps:", SuiteDescription.WithApps(written, []), StringComparison.Ordinal);
    }

    // The memory repository, refusing the second record it is asked for.
    private sealed class FailingSecondRecord(MemoryRepository inner) : IAdapterProgram
    {
        private int records;

        public AdapterResponse Run(string capability, string operation, JsonObject input, string workingFolder) =>
            operation == "record" && ++records == 2
                ? new(AdapterStatus.Refused, new JsonObject { ["reason"] = "The test refuses this one." }, [])
                : inner.Run(capability, operation, input, workingFolder);
    }
}

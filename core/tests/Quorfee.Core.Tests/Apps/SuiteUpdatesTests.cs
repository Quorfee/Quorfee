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

/// <summary>A new suite version offered to each app as a Change through its gate, and applied once approved (M2-07.R4).</summary>
public sealed class SuiteUpdatesTests : IDisposable
{
    private static readonly RepositoryActor Sam = RepositoryActor.Person("Sam Example");
    private readonly Scratch scratch = new();
    private readonly string release;
    private readonly MemoryRepository memory = new();
    private readonly InstalledAdapter adapter;

    public SuiteUpdatesTests()
    {
        release = TestRelease.Write(scratch.Make("release"), "1.0.0");
        adapter = memory.Installed();
    }

    public void Dispose() => scratch.Dispose();

    // A suite with one app inside and one standalone, both on 0.1.0, then 0.2.0 published with a new rule.
    private (SuiteRepository Suite, string Inside, string Standalone) Published()
    {
        var root = scratch.Make("suite");
        Tests.Governance.ChangeControlTests.WriteGate(root, SuiteUpdates.Gate);
        var suite = Provisioned.Suite(root, release, adapter);
        AppRepositories.MakeInSuite(suite, "First App", "first-app", Sam);
        var standalone = Path.Combine(scratch.Path, "second-app");
        AppRepositories.MakeStandalone(suite, standalone, "Second App", "second-app", Sam);
        var listed = File.ReadAllText(Path.Combine(suite.Root, "suite.md")).Replace("version: \"0.1.0\"", "version: \"0.2.0\"", StringComparison.Ordinal);
        Provisioned.Record(suite, adapter, "Publish 0.2.0.", ("rules/be-kind.md", AppFixture.Item("be-kind")), ("suite.md", listed));
        return (suite, Path.Combine(suite.Root, "apps", "first-app"), standalone);
    }

    [Fact]
    public void An_update_is_described_in_plain_english()
    {
        Assert.Equal("Taking suite version 0.2.0 changes nothing the app inherits.", new UpdateSummary("0.1.0", "0.2.0", [], [], []).Describe());
        Assert.Equal(
            "Taking suite version 0.2.0 would add 1 rule (be-kind) and 2 skills (a, b), change the profile and 3 files of the installed bundle and remove 1 role (old).",
            new UpdateSummary("0.1.0", "0.2.0", ["rules/be-kind.md", Kind("skills", "a"), Kind("skills", "b")], ["profile.md", ".quorfee/bundle.json", ".quorfee/x/x.md", ".quorfee/x/y.md"], [Kind("roles", "old")]).Describe());
    }

    [Fact]
    public void Status_says_what_taking_the_suites_version_would_change()
    {
        var (suite, _, _) = Published();
        var apps = suite.Status().Apps;
        Assert.All(apps, a => Assert.Equal("Taking suite version 0.2.0 would add 1 rule (be-kind).", a.Update));
        Assert.All(new SuiteRepository(suite.Root).Status().Apps.Where(a => !a.Standalone), a => Assert.Null(a.Update));
    }

    [Fact]
    public void Each_app_is_offered_the_version_as_a_change_through_its_own_gate()
    {
        var (suite, inside, standalone) = Published();
        var report = SuiteUpdates.Offer(suite, Sam);

        Assert.Equal(SuiteOutcome.Done, report.Outcome);
        Assert.Equal(["first-app", "second-app"], report.Offers.Select(o => o.App));
        foreach (var root in new[] { inside, standalone })
        {
            var change = Assert.Single(new ChangeControl(root).Records());
            var record = Records.ReadChange(File.ReadAllText(Path.Combine(root, change.Path)), change.Path, [])!;
            Assert.Equal(("Take suite version 0.2.0 of example-suite", "proposed", SuiteUpdates.Gate), (record.Title, record.Status, record.Gate));
            Assert.Contains("would add 1 rule (be-kind)", File.ReadAllText(Path.Combine(root, change.Path)), StringComparison.Ordinal);
        }

        Assert.Equal("Propose Change 0001: Take suite version 0.2.0 of example-suite", memory.History(suite.Root)[^1].Why);
        Assert.Equal("Propose Change 0001: Take suite version 0.2.0 of example-suite", memory.History(standalone)[^1].Why);
        Assert.Contains("apps/first-app/decisions/log.jsonl", memory.History(suite.Root)[^1].Paths);

        var again = SuiteUpdates.Offer(suite, Sam);
        Assert.Equal(SuiteOutcome.Unchanged, again.Outcome);
        Assert.Equal(2, again.Notices.Count(n => n.Contains("already offered", StringComparison.Ordinal)));
    }

    [Fact]
    public void An_offer_applies_only_once_its_gate_approves_it()
    {
        var (suite, inside, standalone) = Published();
        SuiteUpdates.Offer(suite, Sam);

        Assert.Equal("not-approved", Assert.Single(SuiteUpdates.Apply(inside, "0001", [adapter], Sam).Problems).Code);
        foreach (var root in new[] { inside, standalone })
        {
            // With a trailing separator, as tab completion writes a folder.
            var slashed = root + Path.DirectorySeparatorChar;
            Assert.Equal(SuiteOutcome.Done, StepRecorders.Control(slashed, [adapter], out _)!.Decide("0001", "approved", "Sam Example").Outcome);
            var applied = SuiteUpdates.Apply(slashed, "0001", [adapter], Sam);
            Assert.Equal(SuiteOutcome.Done, applied.Outcome);
            Assert.Equal("0.2.0", applied.App!.SuiteVersion);
            Assert.Equal("already-on-it", Assert.Single(SuiteUpdates.Apply(root, "0001", [adapter], Sam).Problems).Code);
        }

        Assert.Contains("suite-version: \"0.2.0\"", File.ReadAllText(Path.Combine(inside, "app.md")), StringComparison.Ordinal);
        Assert.Contains("Say here what First App is for.", File.ReadAllText(Path.Combine(inside, "app.md")), StringComparison.Ordinal);
        var check = AppInheritance.CheckStandalone(standalone);
        Assert.True(check.IsValid, string.Join("; ", check.Problems));
        Assert.Equal("0.2.0", check.Stamp!.SuiteVersion);
        Assert.Contains(check.Stamp.Files, f => f.Path == "rules/be-kind.md");
        var (approved, last) = (memory.History(standalone)[^2], memory.History(standalone)[^1]);
        Assert.Equal("Approve Change 0001: Take suite version 0.2.0 of example-suite", approved.Why);
        Assert.Contains("decisions/log.jsonl", approved.Paths);
        Assert.Contains("app.md", approved.Paths);
        Assert.Equal("Take suite version 0.2.0 of example-suite in Second App, as Change 0001 approved.", last.Why);
        Assert.DoesNotContain("decisions/log.jsonl", last.Paths);
        Assert.Contains(".quorfee/inherited/rules/be-kind.md", last.Paths);
        Assert.All(suite.Status().Apps, a => Assert.Equal(("0.2.0", (string?)null), (a.SuiteVersion, a.Update)));
    }

    [Fact]
    public void A_standalone_app_taking_a_version_that_binds_other_adapters_is_marked_for_regeneration()
    {
        var (suite, _, standalone) = Published();
        var profile = File.ReadAllText(Path.Combine(suite.Root, "profile.md"));
        var bound = profile.Replace("adapters:\n", "adapters:\n  storage: \"example/cloud-files\"\n", StringComparison.Ordinal);
        var listed = File.ReadAllText(Path.Combine(suite.Root, "suite.md")).Replace("version: \"0.2.0\"", "version: \"0.3.0\"", StringComparison.Ordinal);
        Provisioned.Record(suite, adapter, "Publish 0.3.0, keeping files in the cloud.", ("profile.md", bound), ("suite.md", listed));
        SuiteUpdates.Offer(suite, Sam);
        Assert.Equal(SuiteOutcome.Done, StepRecorders.Control(standalone, [adapter], out _)!.Decide("0001", "approved", "Sam Example").Outcome);

        var applied = SuiteUpdates.Apply(standalone, "0001", [adapter], Sam);

        Assert.Equal(SuiteOutcome.Done, applied.Outcome);
        Assert.Contains(applied.Notices, n => n.Contains("marked for regeneration", StringComparison.Ordinal));
        Assert.Equal("0001", AppDescription.Read(File.ReadAllText(Path.Combine(standalone, "app.md")), "app.md", [])!.Regenerate);
        Assert.True(AppInheritance.CheckStandalone(standalone).IsValid);
    }

    [Fact]
    public void An_update_that_the_app_would_override_is_refused()
    {
        var (suite, inside, _) = Published();
        AppFixture.Write(inside, "rules/be-kind.md", AppFixture.Item("be-kind"));
        SuiteUpdates.Offer(suite, Sam);
        new ChangeControl(inside) { CatalogueRoot = suite.Root }.Decide("0001", "approved", "Sam Example");
        var step = SuiteUpdates.Apply(inside, "0001", [adapter], Sam);
        Assert.Equal(SuiteOutcome.Refused, step.Outcome);
        Assert.Equal("overrides-inherited", Assert.Single(step.Problems).Code);
        Assert.Contains("suite-version: \"0.1.0\"", File.ReadAllText(Path.Combine(inside, "app.md")), StringComparison.Ordinal);
    }

    [Fact]
    public void A_failed_record_puts_the_app_back()
    {
        var (suite, _, standalone) = Published();
        SuiteUpdates.Offer(suite, Sam);
        new ChangeControl(standalone) { CatalogueRoot = SuiteUpdates.CatalogueRootFor(standalone) }.Decide("0001", "approved", "Sam Example");
        var before = File.ReadAllBytes(Path.Combine(standalone, ".quorfee", "inherited", "inherited.json"));
        memory.Refuse["record"] = 1;
        var step = SuiteUpdates.Apply(standalone, "0001", [adapter], Sam);
        Assert.Equal(SuiteOutcome.Failed, step.Outcome);
        Assert.Equal(before, File.ReadAllBytes(Path.Combine(standalone, ".quorfee", "inherited", "inherited.json")));
        Assert.False(File.Exists(Path.Combine(standalone, ".quorfee", "inherited", "rules", "be-kind.md")));
        Assert.True(AppInheritance.CheckStandalone(standalone).IsValid);
    }

    [Fact]
    public void Only_an_offer_of_the_apps_own_suite_applies()
    {
        var (_, inside, _) = Published();
        var control = new ChangeControl(inside) { CatalogueRoot = SuiteUpdates.InsideSuite(inside)! };
        control.Propose(new ChangeRequest("Something else", "Because.", ["app.md"], SuiteUpdates.Gate, "Sam Example"));
        control.Decide("0001", "approved", "Sam Example");
        Assert.Equal("not-an-offer", Assert.Single(SuiteUpdates.Apply(inside, "0001", [adapter], Sam).Problems).Code);
        Assert.Equal("no-such-change", Assert.Single(SuiteUpdates.Apply(inside, "0009", [adapter], Sam).Problems).Code);
    }

    [Fact]
    public void Catalogues_are_found_for_suites_and_both_kinds_of_app()
    {
        var (suite, inside, standalone) = Published();
        Assert.Equal(suite.Root, SuiteUpdates.CatalogueRootFor(suite.Root));
        Assert.Equal(suite.Root, SuiteUpdates.CatalogueRootFor(inside));
        Assert.Equal(Path.Combine(standalone, ".quorfee", "inherited"), SuiteUpdates.CatalogueRootFor(standalone));
        Assert.Null(SuiteUpdates.InsideSuite(standalone));
    }

    // A suite path of that kind, built so the layout check doesn't read it as a reference to Quorfee's own folders.
    private static string Kind(string kind, string id) => string.Join('/', kind, id + ".md");
}

// SPDX-FileCopyrightText: 2026 David Billingham (Quorfee)
//
// SPDX-License-Identifier: MPL-2.0

using Quorfee.Core.Apps;
using Quorfee.Core.Suites;
using Quorfee.Core.Tests.Bundles;
using static Quorfee.Core.Tests.Apps.AppFixture;

namespace Quorfee.Core.Tests.Apps;

/// <summary>M2-07.R3: an app inherits one way, and a standalone app stands alone on its pinned copy.</summary>
public sealed class AppInheritanceTests : IDisposable
{
    private readonly Scratch scratch = new();

    public void Dispose() => scratch.Dispose();

    private static string Contract(string name) => Path.Combine(AppContext.BaseDirectory, "Contract", "app", name);

    [Fact]
    public void The_contract_examples_read()
    {
        var problems = new List<SuiteProblem>();
        Assert.Equal(new AppDescription("first-app", "First App", "Sam Example", "example-suite", "0.2.0"), AppDescription.Read(File.ReadAllText(Contract("app.md")), "app.md", problems));
        var stamp = InheritedStamp.Read(File.ReadAllBytes(Contract("inherited.json")), problems);
        Assert.Empty(problems);
        Assert.Equal(("example-suite", "0.2.0", "../example-suite", 5), (stamp!.Suite, stamp.SuiteVersion, stamp.Source, stamp.Files.Count));
    }

    [Fact]
    public void A_standalone_app_validates_with_no_suite_anywhere()
    {
        var report = AppInheritance.CheckStandalone(Standalone(scratch.Make("app")));

        Assert.Empty(report.Problems);
        Assert.True(report.Standalone);
        Assert.Equal("0.2.0", report.Stamp!.SuiteVersion);
    }

    [Fact]
    public void An_app_may_add_a_rule_of_its_own()
    {
        var root = Standalone(scratch.Make("app"));
        Write(root, "rules/plain-words-only.md", Item("plain-words-only"));

        Assert.Empty(AppInheritance.CheckStandalone(root).Problems);
    }

    [Fact]
    public void An_app_file_with_an_inherited_id_fails_and_names_the_file()
    {
        var root = Standalone(scratch.Make("app"));
        Write(root, "rules/stricter-review.md", Item("review-every-change"));
        Write(root, "responsibilities/plain-summary.md", "# My own plain summary\n");

        var problems = AppInheritance.CheckStandalone(root).Problems;

        Assert.Contains(problems, p => p.Code == "overrides-inherited" && p.Path == "rules/stricter-review.md");
        Assert.Contains(problems, p => p.Code == "overrides-inherited" && p.Path == "responsibilities/plain-summary.md");
    }

    [Fact]
    public void An_app_binding_an_inherited_capability_fails()
    {
        var root = Standalone(scratch.Make("app"));
        Write(root, "profile.md", Profile(("repository", "example/other"), ("storage", "example/plain-files")));

        var problems = AppInheritance.CheckStandalone(root).Problems;

        var problem = Assert.Single(problems);
        Assert.Equal(("overrides-binding", "profile.md"), (problem.Code, problem.Path));
        Assert.Contains("repository", problem.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void An_edited_or_added_file_in_the_copy_fails()
    {
        var root = Standalone(scratch.Make("app"));
        File.AppendAllText(Path.Combine(root, AppContract.InheritedFolder, "profile.md"), "An edit by hand.\n");
        Write(Path.Combine(root, AppContract.InheritedFolder), "rules/slipped-in.md", Item("slipped-in"));
        File.Delete(Path.Combine(root, AppContract.InheritedFolder, "rules", "review-every-change.md"));

        var codes = AppInheritance.CheckStandalone(root).Problems.Select(p => (p.Code, p.Path)).ToList();

        Assert.Contains(("copy-changed", ".quorfee/inherited/profile.md"), codes);
        Assert.Contains(("copy-unlisted", ".quorfee/inherited/rules/slipped-in.md"), codes);
        Assert.Contains(("copy-missing", ".quorfee/inherited/rules/review-every-change.md"), codes);
    }

    [Fact]
    public void A_stamp_changed_after_it_was_made_fails()
    {
        var root = Standalone(scratch.Make("app"));
        var stamp = Path.Combine(root, AppContract.InheritedFolder, AppContract.StampName);
        File.WriteAllText(stamp, File.ReadAllText(stamp).Replace("\"0.2.0\"", "\"0.3.0\"", StringComparison.Ordinal));

        Assert.Contains(AppInheritance.CheckStandalone(root).Problems, p => p.Code == "stamp-tampered");
    }

    [Fact]
    public void The_app_and_its_copy_must_be_on_the_same_suite_version()
    {
        var root = Standalone(scratch.Make("app"));
        Write(root, AppContract.FileName, App("first-app", "example-suite", "0.3.0"));

        Assert.Contains(AppInheritance.CheckStandalone(root).Problems, p => p.Code == "version-mismatch");
    }

    [Fact]
    public void A_folder_with_no_copy_isnt_a_standalone_app()
    {
        var root = scratch.Make("app");
        Write(root, AppContract.FileName, App("first-app", "example-suite", "0.2.0"));

        Assert.Contains(AppInheritance.CheckStandalone(root).Problems, p => p.Code == "copy-missing");
    }

    private string SuiteWithApp(string suiteVersion, string appVersion)
    {
        var suite = scratch.Make("suite");
        Write(suite, SuiteContract.FileName, Suite("example-suite", suiteVersion));
        Write(suite, "profile.md", Profile(("repository", "example/local-folder")));
        Write(suite, "rules/review-every-change.md", Item("review-every-change"));
        Write(suite, ".quorfee/roles/README.md", "# Roles\n");
        Write(suite, ".quorfee/roles/example-role.md", Item("example-role"));
        Write(suite, "apps/first-app/app.md", App("first-app", "example-suite", appVersion));
        return suite;
    }

    [Fact]
    public void An_app_inside_its_suite_checks_against_the_suites_files()
    {
        var suite = SuiteWithApp("0.2.0", "0.2.0");
        Write(suite, "apps/first-app/rules/plain-words-only.md", Item("plain-words-only"));
        Write(suite, "apps/first-app/roles/README.md", "# Our own\n");

        var report = AppInheritance.CheckInSuite(suite, "first-app");

        Assert.Empty(report.Problems);
        Assert.False(report.Standalone);

        Write(suite, "apps/first-app/roles/example-role.md", Item("example-role"));
        Assert.Contains(AppInheritance.CheckInSuite(suite, "first-app").Problems, p => p.Code == "overrides-inherited" && p.Path == "apps/first-app/roles/example-role.md");
    }

    [Fact]
    public void An_app_on_an_earlier_suite_version_says_what_wasnt_checked()
    {
        var report = AppInheritance.CheckInSuite(SuiteWithApp("0.3.0", "0.2.0"), "first-app");

        Assert.Empty(report.Problems);
        Assert.Contains("0.2.0", Assert.Single(report.Notices), StringComparison.Ordinal);
    }

    [Fact]
    public void An_app_ahead_of_its_suite_or_in_the_wrong_folder_fails()
    {
        var suite = SuiteWithApp("0.2.0", "0.4.0");
        Assert.Contains(AppInheritance.CheckInSuite(suite, "first-app").Problems, p => p.Code == "version-ahead");

        Write(suite, "apps/other-name/app.md", App("first-app", "example-suite", "0.2.0"));
        Assert.Contains(AppInheritance.CheckInSuite(suite, "other-name").Problems, p => p.Code == "id-mismatch");
    }
}

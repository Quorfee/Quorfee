// SPDX-FileCopyrightText: 2026 David Billingham (Quorfee)
//
// SPDX-License-Identifier: MPL-2.0

using System.Text.Json;
using Quorfee.Cli;
using Quorfee.Core.Apps;
using Quorfee.Core.Suites;
using Quorfee.Core.Tests.Bundles;
using static Quorfee.Core.Tests.Apps.AppFixture;

namespace Quorfee.Core.Tests.Apps;

/// <summary>M2-07.R3, R5: quorfee check on a suite and on a standalone app (the shape of M2-07.V3 and V4).</summary>
public sealed class RepositoryCheckTests : IDisposable
{
    private readonly Scratch scratch = new();

    public void Dispose() => scratch.Dispose();

    private string SuiteRoot()
    {
        var suite = scratch.Make("suite");
        Write(suite, SuiteContract.FileName, Suite("example-suite", "0.2.0"));
        Write(suite, "rules/review-every-change.md", Item("review-every-change"));
        Write(suite, "apps/first-app/app.md", App("first-app", "example-suite", "0.2.0"));
        return suite;
    }

    [Fact]
    public void A_clean_suite_and_a_clean_standalone_app_pass()
    {
        Assert.True(RepositoryCheck.Check(SuiteRoot()).IsValid);
        var app = RepositoryCheck.Check(Standalone(scratch.Make("app")));
        Assert.Equal("app", app.Kind);
        Assert.True(app.IsValid);
    }

    // M2-02.R1: check validates the suite's profile, and says when it can move to profile/2.
    [Fact]
    public void The_profile_is_checked_against_its_contract()
    {
        var suite = SuiteRoot();
        Write(suite, "profile.md", "---\nformat: profile/2\ninterview: \"setup\"\nowner-type: \"individual\"\n---\n# Profile\n");
        var report = RepositoryCheck.Check(suite);
        Assert.Contains(report.Problems, p => p.Code == "profile-not-valid" && p.Message.Contains("names its owner", StringComparison.Ordinal));

        Write(suite, "profile.md", "---\nformat: profile/1\ninterview: \"setup\"\nowner-type: \"individual\"\n---\n# Profile\n");
        report = RepositoryCheck.Check(suite);
        Assert.DoesNotContain(report.Problems, p => p.Code == "profile-not-valid");
        Assert.Contains(report.Notices, n => n.Contains("Moving it to profile/2", StringComparison.Ordinal));
    }

    [Fact]
    public void An_override_a_credential_and_a_data_export_each_fail_and_name_the_file()
    {
        var suite = SuiteRoot();
        Write(suite, "apps/first-app/rules/review-every-change.md", Item("review-every-change"));
        Write(suite, "apps/first-app/code/settings.env", "PASS" + "WORD=correct-horse-battery\n");
        Write(suite, "exports/members.xlsx", "not really a spreadsheet");

        var paths = RepositoryCheck.Check(suite).Problems.Select(p => (p.Code, p.Path)).ToList();

        Assert.Equal(
            [("overrides-inherited", "apps/first-app/rules/review-every-change.md"), ("secret", "apps/first-app/code/settings.env"), ("live-data", "exports/members.xlsx")],
            paths);
    }

    [Fact]
    public void Each_contradiction_of_what_an_app_inherits_raises_an_informer()
    {
        var suite = SuiteRoot();
        Write(suite, "apps/first-app/rules/review-every-change.md", Item("review-every-change"));
        var inSuite = RepositoryCheck.Check(suite);
        var informer = Assert.Single(inSuite.Informers);
        Assert.Equal("apps/first-app/rules/review-every-change.md", informer.Path);
        Assert.Equal(3, informer.Options.Count);
        Assert.Contains(informer.Options, o => o.Choice == informer.Recommended);
        Assert.All(informer.Options, o => Assert.False(string.IsNullOrWhiteSpace(o.Consequence)));

        var app = Standalone(scratch.Make("app"));
        Write(app, "profile.md", Profile(("repository", "example/other")));
        File.AppendAllText(Path.Combine(app, AppContract.InheritedFolder, "profile.md"), "An edit by hand.\n");
        var standalone = RepositoryCheck.Check(app);
        Assert.False(standalone.IsValid);
        Assert.Equal(["profile.md", ".quorfee/inherited"], standalone.Informers.Select(i => i.Path));
        Assert.Equal(["Drop the app's binding", "Put the copy back as last recorded"], standalone.Informers.Select(i => i.Recommended));

        var output = new StringWriter();
        var env = new CliEnvironment(output, new StringWriter(), new StringReader(""), false, scratch.Path, Path.Combine(scratch.Path, "bundle"), Path.Combine(scratch.Path, "logs"));
        Assert.Equal(1, CliApp.Run(["--json", "check", "--repository", suite + Path.DirectorySeparatorChar], env));
        using var json = JsonDocument.Parse(output.ToString());
        var written = Assert.Single(json.RootElement.GetProperty("informers").EnumerateArray().ToList());
        Assert.Equal(informer.Recommended, written.GetProperty("recommended").GetString());
        Assert.Equal(3, written.GetProperty("options").GetArrayLength());
    }

    [Fact]
    public void A_folder_that_is_neither_fails()
    {
        var report = RepositoryCheck.Check(scratch.Make("empty"));
        Assert.Null(report.Kind);
        Assert.Equal("not-a-repository", Assert.Single(report.Problems).Code);
    }

    [Fact]
    public void The_check_command_exits_1_and_names_each_problem()
    {
        var suite = SuiteRoot();
        Write(suite, ".env", "PASS" + "WORD=correct-horse-battery\n");
        var output = new StringWriter();
        var env = new CliEnvironment(output, new StringWriter(), new StringReader(""), false, scratch.Path, Path.Combine(scratch.Path, "bundle"), Path.Combine(scratch.Path, "logs"));

        var code = CliApp.Run(["--json", "check", "--repository", suite], env);

        Assert.Equal(1, code);
        using var json = JsonDocument.Parse(output.ToString());
        Assert.Equal("check", json.RootElement.GetProperty("command").GetString());
        Assert.Equal("problems", json.RootElement.GetProperty("outcome").GetString());
        Assert.Equal(".env", json.RootElement.GetProperty("problems")[0].GetProperty("path").GetString());
    }
}

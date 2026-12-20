// SPDX-FileCopyrightText: 2026 David Billingham (Quorfee)
//
// SPDX-License-Identifier: MPL-2.0

using Quorfee.Core.Suites;
using Quorfee.Core.Tests.Bundles;
using static Quorfee.Core.Tests.Apps.AppFixture;

namespace Quorfee.Core.Tests.Apps;

/// <summary>M2-07.R4: a suite lists its standalone apps in suite.md, and still reads as before.</summary>
public sealed class SuiteAppsTests : IDisposable
{
    private readonly Scratch scratch = new();

    public void Dispose() => scratch.Dispose();

    [Fact]
    public void Status_shows_the_suite_version_each_app_is_on()
    {
        var root = scratch.Make("suite");
        var repository = new SuiteRepository(root);
        repository.Init(TestRelease.Write(scratch.Make("release"), "1.0.0"), "Example Suite", "example-suite", new PlaceholderProfileInterview());
        Write(root, SuiteContract.FileName, Head.Replace("0.2.0", "0.3.0", StringComparison.Ordinal) + "apps:\n  - id: \"second-app\"\n    location: \"../second-app\"\n---\n# Example Suite\n");
        Write(root, "apps/first-app/app.md", App("first-app", "example-suite", "0.2.0"));

        var report = repository.Status();

        Assert.Equal(SuiteOutcome.Done, report.Outcome);
        Assert.Equal([new SuiteApp("first-app", false, "0.2.0", null), new SuiteApp("second-app", true, null, "../second-app")], report.Apps);
        Assert.Contains(SuiteRepository.StandaloneVersionsNotice, report.Notices);
    }

    [Fact]
    public void Status_names_an_app_folder_with_no_app_md()
    {
        var root = scratch.Make("suite");
        var repository = new SuiteRepository(root);
        repository.Init(TestRelease.Write(scratch.Make("release"), "1.0.0"), "Example Suite", "example-suite", new PlaceholderProfileInterview());
        Directory.CreateDirectory(Path.Combine(root, "apps", "loose-folder"));

        var report = repository.Status();

        Assert.Equal(SuiteOutcome.Problems, report.Outcome);
        Assert.Contains(report.Problems, p => p.Code == "app-missing" && p.Path == "apps/loose-folder/app.md");
    }

    private const string Head = "---\nformat: suite/1\nid: \"example-suite\"\nname: \"Example Suite\"\nversion: \"0.2.0\"\n";

    [Fact]
    public void A_suite_lists_its_standalone_apps_and_still_reads()
    {
        var document = Head + "apps:\n  - id: \"first-app\"\n    location: \"../first-app\"\n  - id: second-app\n    location: \"https://repositories.example/second-app\"\n---\n# Example Suite\n";
        var problems = new List<SuiteProblem>();

        Assert.Equal(new SuiteDescription("example-suite", "Example Suite", "0.2.0"), SuiteDescription.Read(document, problems));
        var apps = SuiteDescription.ReadApps(document, problems);

        Assert.Empty(problems);
        Assert.Equal([new StandaloneApp("first-app", "../first-app"), new StandaloneApp("second-app", "https://repositories.example/second-app")], apps);
    }

    [Fact]
    public void A_suite_with_no_apps_lists_none() =>
        Assert.Empty(SuiteDescription.ReadApps(Head + "---\n", []) ?? throw new InvalidOperationException());

    [Theory]
    [InlineData("apps:\n  - id: \"first-app\"\n")]
    [InlineData("apps:\n  - id: \"First App\"\n    location: \"x\"\n")]
    [InlineData("apps:\n  - id: \"a\"\n    location: \"x\"\n  - id: \"a\"\n    location: \"y\"\n")]
    [InlineData("apps: [\"first-app\"]\n")]
    public void A_bad_list_of_apps_is_refused(string apps)
    {
        var problems = new List<SuiteProblem>();

        Assert.Null(SuiteDescription.ReadApps(Head + apps + "---\n", problems));
        Assert.Contains(problems, p => p.Code == "apps-invalid");
    }
}

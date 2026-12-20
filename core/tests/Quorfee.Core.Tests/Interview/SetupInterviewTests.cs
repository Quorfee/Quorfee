// SPDX-FileCopyrightText: 2026 David Billingham (Quorfee)
//
// SPDX-License-Identifier: MPL-2.0

using Quorfee.Core.Interview;
using Quorfee.Core.Suites;
using Quorfee.Core.Tests.Bundles;

namespace Quorfee.Core.Tests.Interview;

/// <summary>The setup interview run by <c>init</c>: the flow from the installed bundle, and the profile it writes.</summary>
public sealed class SetupInterviewTests : IDisposable
{
    private static readonly string Setup = Path.Combine(AppContext.BaseDirectory, "Contract", "interview", "setup.json");

    private readonly Scratch scratch = new();

    public void Dispose() => scratch.Dispose();

    internal static string ReleaseWithInterview(Scratch scratch, string? flow = null)
    {
        var files = TestRelease.Default("1.0.0");
        files["contracts/interview/setup.json"] = flow ?? File.ReadAllText(Setup);
        return TestRelease.Write(scratch.Make("release"), "1.0.0", files);
    }

    [Fact]
    public void Init_runs_the_interview_and_writes_the_profile()
    {
        var root = scratch.Make("suite");
        var installed = new TestCatalogue(TestCatalogue.Adapter("example/local-folder", "repository", ["free", "runs-locally"]));
        var asker = new ScriptedAsker(
            ("owner-type", Reply.Choose("organisation")),
            ("app-repository", Reply.Skip),
            ("app-repository", Reply.Choose("yes")),
            ("form-factors", Reply.Choose("web", "mobile")),
            ("form-factors", Reply.Choose("web")),
            ("form-factors", Reply.Say("once a hundred people use it")),
            ("brand", Reply.Skip),
            ("look-and-feel", Reply.Say("Calm and plain, with \"large\" type.")),
            ("operating-rules", Reply.Skip));

        var report = new SuiteRepository(root).Init(ReleaseWithInterview(scratch), "Example", "example", new SetupInterview(asker, installed, NothingInstalled.Instance));

        asker.AssertFinished();
        Assert.Equal(SuiteOutcome.Done, report.Outcome);
        Assert.Equal(ProfileState.SetUp, report.Profile);
        Assert.DoesNotContain(SuiteRepository.ProfileNotSetUp, report.Notices);
        Assert.Contains(report.Notices, n => n.Contains("No adapter for hosting is installed", StringComparison.Ordinal));
        Assert.Equal(
            "---\n" +
            "format: profile/1\n" +
            "interview: \"setup\"\n" +
            "owner-type: \"organisation\"\n" +
            "adapters:\n" +
            "  repository: \"example/local-folder\"\n" +
            "answers:\n" +
            "  form-factors: [\"web\"]\n" +
            "  look-and-feel: \"Calm and plain, with \\\"large\\\" type.\"\n" +
            "planned:\n" +
            "  - question: \"form-factors\"\n" +
            "    option: \"mobile\"\n" +
            "    propose-at: \"once a hundred people use it\"\n" +
            "ask-later: [\"data-location\", \"data-format\", \"directory\", \"authentication\", \"framework\", \"brand\", \"operating-rules\", \"process-modelling\", \"project-method\", \"change-method\"]\n" +
            "---\n" +
            ProfileDocument.Body,
            File.ReadAllText(Path.Combine(root, "profile.md")));
    }

    [Fact]
    public void Stopping_part_way_saves_nothing_but_the_placeholder()
    {
        var root = scratch.Make("stopped");
        var asker = new ScriptedAsker(("owner-type", Reply.Choose("individual")));

        var report = new SuiteRepository(root).Init(ReleaseWithInterview(scratch), "Stopped", "stopped", new SetupInterview(asker, NothingInstalled.Instance, NothingInstalled.Instance));

        Assert.Equal(SuiteOutcome.Done, report.Outcome);
        Assert.Equal(ProfileState.NotSetUp, report.Profile);
        Assert.Contains(report.Notices, n => n.EndsWith("Nothing was saved.", StringComparison.Ordinal));
        Assert.Contains(SuiteRepository.ProfileNotSetUp, report.Notices);
        Assert.Equal(PlaceholderProfileInterview.Placeholder, File.ReadAllText(Path.Combine(root, "profile.md")));
    }

    [Fact]
    public void A_bundle_without_the_flow_or_with_a_broken_one_writes_the_placeholder_and_says_why()
    {
        foreach (var (release, expected) in new[]
        {
            (TestRelease.Write(scratch.Make("plain"), "1.0.0"), "has no setup interview"),
            (ReleaseWithInterview(scratch, "{\"format\": \"interview/9\"}"), "can't be read"),
        })
        {
            var root = scratch.Make(Guid.NewGuid().ToString("N"));
            var report = new SuiteRepository(root).Init(release, "Plain", "plain", new SetupInterview(new ScriptedAsker(), NothingInstalled.Instance, NothingInstalled.Instance));

            Assert.Equal(ProfileState.NotSetUp, report.Profile);
            Assert.Contains(report.Notices, n => n.Contains(expected, StringComparison.Ordinal));
        }
    }

    [Fact]
    public void A_profile_already_there_is_never_overwritten()
    {
        foreach (var (content, notice) in new[]
        {
            ("---\nformat: profile/1\ninterview: \"setup\"\nowner-type: \"individual\"\n---\n", SetupInterview.AlreadySetUp),
            ("# The owner's own notes\n", SetupInterview.NotOurs),
        })
        {
            var root = scratch.Make(Guid.NewGuid().ToString("N"));
            File.WriteAllText(Path.Combine(root, "profile.md"), content);

            var result = new SetupInterview(new ScriptedAsker(), NothingInstalled.Instance, NothingInstalled.Instance).Start(root);

            Assert.Contains(notice, result.Notices);
            Assert.Equal(content, File.ReadAllText(Path.Combine(root, "profile.md")));
        }
    }

    [Fact]
    public void An_individuals_profile_records_the_planned_platforms_with_their_points_left_to_ask_later()
    {
        var root = scratch.Make("individual");
        var asker = new ScriptedAsker(
            ("owner-type", Reply.Choose("individual")),
            ("form-factors", Reply.Choose("web", "desktop")),
            ("form-factors", Reply.Choose("desktop")),
            ("look-and-feel", Reply.Skip));

        new SuiteRepository(root).Init(ReleaseWithInterview(scratch), "Mine", "mine", new SetupInterview(asker, NothingInstalled.Instance, NothingInstalled.Instance));

        var profile = File.ReadAllText(Path.Combine(root, "profile.md"));
        Assert.Contains("answers:\n  form-factors: [\"desktop\"]\n", profile, StringComparison.Ordinal);
        Assert.Contains("planned:\n  - question: \"form-factors\"\n    option: \"web\"\nask-later:", profile, StringComparison.Ordinal);
        Assert.DoesNotContain("adapters:", profile, StringComparison.Ordinal);
    }

    [Fact]
    public void The_binding_init_provisioned_with_is_kept()
    {
        var root = scratch.Make("provisioned");
        new SuiteRepository(root).Init(ReleaseWithInterview(scratch), "Kept", "kept", new PlaceholderProfileInterview());
        File.WriteAllText(Path.Combine(root, "profile.md"), ProfileBindings.RenderBindingsOnly(new Dictionary<string, string> { ["repository"] = "example/local" }));
        Assert.False(SetupInterview.HoldsSomethingElse(root));

        var asker = new ScriptedAsker(
            ("owner-type", Reply.Choose("individual")),
            ("form-factors", Reply.Choose("web")),
            ("look-and-feel", Reply.Skip));
        var started = new SetupInterview(asker, NothingInstalled.Instance, NothingInstalled.Instance).Start(root);

        Assert.Equal(ProfileState.SetUp, started.State);
        var profile = File.ReadAllText(Path.Combine(root, "profile.md"));
        Assert.Contains("interview: \"setup\"\n", profile, StringComparison.Ordinal);
        Assert.Contains("adapters:\n  repository: \"example/local\"\n", profile, StringComparison.Ordinal);
        Assert.DoesNotContain("\"app-repository\"", profile, StringComparison.Ordinal);
    }
}

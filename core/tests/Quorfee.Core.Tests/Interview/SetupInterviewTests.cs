// SPDX-FileCopyrightText: 2026 David Billingham (Quorfee)
//
// SPDX-License-Identifier: MPL-2.0

using System.Text;
using Quorfee.Core.Interview;
using Quorfee.Core.Repositories;
using Quorfee.Core.Suites;
using Quorfee.Core.Tests.Bundles;
using Quorfee.Core.Tests.Repositories;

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

        var report = new SuiteRepository(root).Init(ReleaseWithInterview(scratch), "Example", "example", new SetupInterview(asker, installed, NothingInstalled.Instance, "Sam Example"));

        asker.AssertFinished();
        Assert.Equal(SuiteOutcome.Done, report.Outcome);
        Assert.Equal(ProfileState.SetUp, report.Profile);
        Assert.DoesNotContain(SuiteRepository.ProfileNotSetUp, report.Notices);
        Assert.Contains(report.Notices, n => n.Contains("No adapter for hosting is installed", StringComparison.Ordinal));
        Assert.Equal(
            "---\n" +
            "format: profile/2\n" +
            "interview: \"setup\"\n" +
            "owner-type: \"organisation\"\n" +
            "owner: \"Sam Example\"\n" +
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

        var report = new SuiteRepository(root).Init(ReleaseWithInterview(scratch), "Stopped", "stopped", new SetupInterview(asker, NothingInstalled.Instance, NothingInstalled.Instance, "Sam Example"));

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
            var report = new SuiteRepository(root).Init(release, "Plain", "plain", new SetupInterview(new ScriptedAsker(), NothingInstalled.Instance, NothingInstalled.Instance, "Sam Example"));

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

            var result = new SetupInterview(new ScriptedAsker(), NothingInstalled.Instance, NothingInstalled.Instance, "Sam Example").Start(root);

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

        new SuiteRepository(root).Init(ReleaseWithInterview(scratch), "Mine", "mine", new SetupInterview(asker, NothingInstalled.Instance, NothingInstalled.Instance, "Sam Example"));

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
        // Another repository adapter is installed, yet the question isn't asked: choosing another is a Change.
        var installed = new TestCatalogue(TestCatalogue.Adapter("example/other", "repository", ["free", "runs-locally"]));
        var started = new SetupInterview(asker, installed, NothingInstalled.Instance, "Sam Example").Start(root);

        asker.AssertFinished();
        Assert.Equal(ProfileState.SetUp, started.State);
        Assert.DoesNotContain(started.Notices, n => n.Contains("No adapter for repository", StringComparison.Ordinal));
        Assert.DoesNotContain(asker.Told, n => n.Contains("Where should I keep your apps?", StringComparison.Ordinal));
        Assert.Contains(
            "The suite repository was made with example/local, so it stays the profile's repository adapter, and I didn't ask \"Where should I keep your apps?\". Choosing another is a Change that moves the whole history.",
            started.Notices);
        var profile = File.ReadAllText(Path.Combine(root, "profile.md"));
        Assert.Contains("interview: \"setup\"\n", profile, StringComparison.Ordinal);
        Assert.Contains("adapters:\n  repository: \"example/local\"\n", profile, StringComparison.Ordinal);
        Assert.DoesNotContain("\"app-repository\"", profile, StringComparison.Ordinal);
    }

    private static ScriptedAsker Individual() => new(
        ("owner-type", Reply.Choose("individual")),
        ("form-factors", Reply.Choose("web")),
        ("look-and-feel", Reply.Skip));

    // A suite made through a repository adapter by init with no one to ask, as an AI tool makes one.
    private (string Root, MemoryRepository Program, InstalledAdapter Adapter) Provisioned()
    {
        var program = new MemoryRepository();
        var adapter = program.Installed();
        var root = scratch.Make("recorded");
        var made = new SuiteRepository(root, [adapter]).Init(ReleaseWithInterview(scratch), "Recorded", "recorded", new PlaceholderProfileInterview(), adapter, RepositoryActor.Person("Sam Example"));
        Assert.Equal(SuiteOutcome.Done, made.Outcome);
        return (root, program, adapter);
    }

    // M2-01.T4: quorfee interview, run later, records the profile through the suite's repository adapter, as init does.
    [Fact]
    public void A_later_interview_records_the_profile_through_the_bound_adapter()
    {
        var (root, program, adapter) = Provisioned();

        var report = new SuiteRepository(root, [adapter]).AnswerInterview(new SetupInterview(Individual(), NothingInstalled.Instance, NothingInstalled.Instance, "Sam Example"), RepositoryActor.Person("Sam Example"));

        Assert.Equal(SuiteOutcome.Done, report.Outcome);
        Assert.Equal(ProfileState.SetUp, report.Profile);
        var history = program.History(root);
        Assert.Equal(2, history.Count);
        Assert.Equal(["profile.md"], history[1].Paths);
        Assert.Equal("Sam Example", history[1].By["name"]!.GetValue<string>());
        Assert.Equal(File.ReadAllText(Path.Combine(root, "profile.md")), Encoding.UTF8.GetString(history[1].State["profile.md"]));
        Assert.Contains("interview: \"setup\"\n", File.ReadAllText(Path.Combine(root, "profile.md")), StringComparison.Ordinal);
    }

    [Fact]
    public void A_profile_the_adapter_cant_record_is_put_back_as_it_was()
    {
        var (root, program, adapter) = Provisioned();
        var before = File.ReadAllText(Path.Combine(root, "profile.md"));
        program.Refuse["record"] = 1;

        var report = new SuiteRepository(root, [adapter]).AnswerInterview(new SetupInterview(Individual(), NothingInstalled.Instance, NothingInstalled.Instance, "Sam Example"), RepositoryActor.Person("Sam Example"));

        Assert.Equal(SuiteOutcome.Failed, report.Outcome);
        Assert.Equal("repository-failed", Assert.Single(report.Problems).Code);
        Assert.Equal(before, File.ReadAllText(Path.Combine(root, "profile.md")));
        Assert.Single(program.History(root));
    }

    [Fact]
    public void With_the_bound_adapter_not_installed_the_interview_asks_nothing()
    {
        var (root, _, _) = Provisioned();
        var before = File.ReadAllText(Path.Combine(root, "profile.md"));
        var asker = new ScriptedAsker();

        var report = new SuiteRepository(root, []).AnswerInterview(new SetupInterview(asker, NothingInstalled.Instance, NothingInstalled.Instance, "Sam Example"), RepositoryActor.Person("Sam Example"));

        Assert.Equal(SuiteOutcome.Refused, report.Outcome);
        Assert.Equal("adapter-not-installed", Assert.Single(report.Problems).Code);
        Assert.Empty(asker.Asked);
        Assert.Equal(before, File.ReadAllText(Path.Combine(root, "profile.md")));
    }

    [Fact]
    public void In_a_plain_folder_the_profile_is_written_with_nothing_to_record_it()
    {
        var root = scratch.Make("plain");
        new SuiteRepository(root).Init(ReleaseWithInterview(scratch), "Plain", "plain", new PlaceholderProfileInterview());

        var report = new SuiteRepository(root, []).AnswerInterview(new SetupInterview(Individual(), NothingInstalled.Instance, NothingInstalled.Instance, "Sam Example"), RepositoryActor.Person("Sam Example"));

        Assert.Equal(SuiteOutcome.Done, report.Outcome);
        Assert.Equal(ProfileState.SetUp, report.Profile);
    }

    // Interview contract, decision 11: in a suite made as a plain folder, choosing an installed repository adapter
    // provisions the suite repository through it, as init would have.
    [Fact]
    public void Choosing_a_repository_adapter_in_a_plain_folder_provisions_the_suite_through_it()
    {
        var root = scratch.Make("plain-then-kept");
        new SuiteRepository(root).Init(ReleaseWithInterview(scratch), "Plain", "plain", new PlaceholderProfileInterview());
        var program = new MemoryRepository();
        var installed = new List<InstalledAdapter> { program.Installed() };
        var asker = new ScriptedAsker(
            ("owner-type", Reply.Choose("individual")),
            ("app-repository", Reply.Choose("example/memory")),
            ("form-factors", Reply.Choose("web")),
            ("look-and-feel", Reply.Skip));

        var report = new SuiteRepository(root, installed).AnswerInterview(new SetupInterview(asker, new InstalledRepositoryAdapters(installed), NothingInstalled.Instance, "Sam Example"), RepositoryActor.Person("Sam Example"));

        asker.AssertFinished();
        Assert.Equal(SuiteOutcome.Done, report.Outcome);
        Assert.Equal("example/memory", report.RepositoryAdapter?.Id);
        Assert.Contains(report.Notices, n => n.Contains("from now on", StringComparison.Ordinal));
        var first = Assert.Single(program.History(root));
        Assert.Contains("profile.md", first.Paths);
        Assert.Contains("suite.md", first.Paths);
        Assert.Equal(["Example memory"], asker.Asked.Single(p => p.QuestionId == "app-repository").Options.Select(o => o.Label));
    }

    [Fact]
    public void The_installed_repository_adapters_are_offered_only_for_the_repository_with_their_traits()
    {
        var catalogue = new InstalledRepositoryAdapters([new MemoryRepository().Installed()]);
        var offered = Assert.Single(catalogue.Installed("repository"));
        Assert.Equal("example/memory", offered.Id);
        Assert.True(offered.Traits.SetEquals(["free", "runs-locally"]));
        Assert.Empty(catalogue.Installed("hosting"));
    }

    // M2-02.V3, the core's half: a test-only owner type, added to the flow as a new version of the owner-type
    // catalogue adds it, is offered and recorded by the core unchanged. The contract's half is the profile
    // contract's own test.
    [Fact]
    public void A_new_owner_type_needs_no_change_to_the_core()
    {
        var flow = System.Text.Json.Nodes.JsonNode.Parse(File.ReadAllText(Setup))!;
        flow["questions"]![0]!["answer"]!["options"]!.AsArray().Add(new System.Text.Json.Nodes.JsonObject { ["id"] = "example-test-type", ["label"] = "A test-only owner type" });
        var root = scratch.Make("new-owner-type");
        var asker = new ScriptedAsker(
            ("owner-type", Reply.Choose("example-test-type")),
            ("form-factors", Reply.Choose("web")),
            ("look-and-feel", Reply.Skip));

        var report = new SuiteRepository(root).Init(ReleaseWithInterview(scratch, flow.ToJsonString()), "New type", "new-type", new SetupInterview(asker, NothingInstalled.Instance, NothingInstalled.Instance, "Sam Example"));

        asker.AssertFinished();
        Assert.Equal(ProfileState.SetUp, report.Profile);
        Assert.Contains("owner-type: \"example-test-type\"\n", File.ReadAllText(Path.Combine(root, "profile.md")), StringComparison.Ordinal);
    }
}

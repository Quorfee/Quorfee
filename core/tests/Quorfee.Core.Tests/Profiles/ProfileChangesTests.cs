// SPDX-FileCopyrightText: 2026 David Billingham (Quorfee)
//
// SPDX-License-Identifier: MPL-2.0

using Quorfee.Core.Apps;
using Quorfee.Core.Profiles;
using Quorfee.Core.Repositories;
using Quorfee.Core.Suites;
using Quorfee.Core.Tests.Apps;
using Quorfee.Core.Tests.Bundles;
using Quorfee.Core.Tests.Repositories;

namespace Quorfee.Core.Tests.Profiles;

/// <summary>A profile that is set up changes only through a Change, and an adapter change marks apps (M2-02.R2).</summary>
public sealed class ProfileChangesTests : IDisposable
{
    private const string Gate = "approve-suite-change";
    private static readonly RepositoryActor Sam = RepositoryActor.Person("Sam Example");
    private readonly Scratch scratch = new();
    private readonly MemoryRepository memory = new();
    private readonly InstalledAdapter adapter;
    private readonly string release;

    public ProfileChangesTests()
    {
        release = TestRelease.Write(scratch.Make("release"), "1.0.0");
        adapter = memory.Installed();
    }

    public void Dispose() => scratch.Dispose();

    private string Profile(string storage, bool needsApproval = true, string version = "profile/2", bool owner = true) =>
        $"---\nformat: {version}\ninterview: \"setup\"\nowner-type: \"organisation\"\n{(owner ? "owner: \"Sam Example\"\n" : "")}adapters:\n  repository: \"{adapter.Package.Id}\"\n  storage: \"{storage}\"\n"
        + (needsApproval ? "" : $"profile-changes:\n  needs-approval: false\n")
        + "---\n# Profile\n\nThe owner's own notes.\n";

    // A suite with a set-up profile and two apps inside it, each with a requirements file, all recorded.
    private SuiteRepository Suite(bool needsApproval = true, string version = "profile/2", bool owner = true)
    {
        var root = scratch.Make("suite");
        Tests.Governance.ChangeControlTests.WriteGate(root, Gate);
        var suite = Provisioned.Suite(root, release, adapter);
        Provisioned.Record(
            suite,
            adapter,
            "Set up the suite.",
            ("profile.md", Profile("example/plain-files", needsApproval, version, owner)),
            ("apps/first-app/app.md", new AppDescription("first-app", "First App", "Sam Example", "example-suite", "0.1.0").Render()),
            ("apps/first-app/requirements/requirements.md", "# First App\n\nWhat it must do.\n"),
            ("apps/second-app/app.md", new AppDescription("second-app", "Second App", "Sam Example", "example-suite", "0.1.0").Render()),
            ("apps/second-app/requirements/requirements.md", "# Second App\n\nWhat it must do.\n"));
        return suite;
    }

    private static void Approve(SuiteRepository suite, string id) =>
        Assert.Equal(SuiteOutcome.Done, StepRecorders.Control(suite.Root, suite.Installed, out _)!.Decide(id, "approved", "Sam Example").Outcome);

    private static string Read(SuiteRepository suite, string path) => File.ReadAllText(Path.Combine(suite.Root, path));

    [Fact]
    public void An_adapter_change_is_a_change_that_marks_both_apps_and_edits_no_requirements()
    {
        // M2-02.V2, as the builder's own check: verifying it is for someone other than the builder.
        var suite = Suite();
        var requirements = new[] { "apps/first-app/requirements/requirements.md", "apps/second-app/requirements/requirements.md" }.ToDictionary(p => p, p => Read(suite, p));
        var proposed = ProfileChanges.Propose(suite, Profile("example/cloud-files"), false, new Dictionary<string, string>(), "Keep files in the cloud.", Sam);

        Assert.Equal(SuiteOutcome.Done, proposed.Outcome);
        Assert.Equal(("Change the suite's profile", "proposed", Gate), (proposed.Change!.Title, proposed.Change.Status, proposed.Change.Gate));
        Assert.Equal(["profile.md", "apps/first-app/app.md", "apps/second-app/app.md"], proposed.Change.Affects);
        Assert.Equal(["The storage adapter changes from example/plain-files to example/cloud-files."], proposed.Changes);
        Assert.Equal(["first-app", "second-app"], proposed.Marked);
        Assert.False(proposed.Applied);
        Assert.Contains("example/plain-files", Read(suite, "profile.md"), StringComparison.Ordinal);

        Assert.Equal("not-approved", Assert.Single(ProfileChanges.Apply(suite, proposed.Change.Id, Sam).Problems).Code);
        Approve(suite, proposed.Change.Id);
        var applied = ProfileChanges.Apply(suite, proposed.Change.Id, Sam);

        Assert.Equal(SuiteOutcome.Done, applied.Outcome);
        Assert.True(applied.Applied);
        Assert.Contains("storage: \"example/cloud-files\"", Read(suite, "profile.md"), StringComparison.Ordinal);
        Assert.EndsWith("The owner's own notes.\n", Read(suite, "profile.md"), StringComparison.Ordinal);
        foreach (var app in new[] { "first-app", "second-app" })
        {
            var described = AppDescription.Read(Read(suite, $"apps/{app}/app.md"), "app.md", []);
            Assert.Equal(proposed.Change.Id, described!.Regenerate);
        }

        Assert.All(requirements, r => Assert.Equal(r.Value, Read(suite, r.Key)));
        var last = memory.History(suite.Root)[^1];
        Assert.Equal(["apps/first-app/app.md", "apps/second-app/app.md", "profile.md"], last.Paths);
        Assert.Equal($"Change the suite's profile, as Change {proposed.Change.Id} approved.", last.Why);
        Assert.True(RepositoryCheck.Check(suite.Root, [adapter]).IsValid);

        Assert.Equal("already-applied", Assert.Single(ProfileChanges.Apply(suite, proposed.Change.Id, Sam).Problems).Code);
    }

    [Fact]
    public void A_change_that_needs_no_approval_is_still_a_change_approved_and_applied_at_once()
    {
        var suite = Suite(needsApproval: false);
        var step = ProfileChanges.Propose(suite, Profile("example/cloud-files", needsApproval: false), false, new Dictionary<string, string>(), null, Sam);

        Assert.Equal(SuiteOutcome.Done, step.Outcome);
        Assert.True(step.Applied);
        Assert.Equal("approved", step.Change!.Status);
        Assert.Contains("storage: \"example/cloud-files\"", Read(suite, "profile.md"), StringComparison.Ordinal);
        Assert.Contains(step.Notices, n => n.Contains("doesn't make a change to it wait for approval", StringComparison.Ordinal));

        // Someone who doesn't hold the gate only proposes it.
        var kim = ProfileChanges.Propose(suite, Profile("example/plain-files", needsApproval: false), false, new Dictionary<string, string>(), null, RepositoryActor.Person("Kim Example"));
        Assert.Equal((SuiteOutcome.Done, false, "proposed"), (kim.Outcome, kim.Applied, kim.Change!.Status));
    }

    [Fact]
    public void A_change_that_isnt_one_is_refused_or_left_unchanged()
    {
        var suite = Suite();
        var same = ProfileChanges.Propose(suite, Profile("example/plain-files"), false, new Dictionary<string, string>(), null, Sam);
        Assert.Equal(SuiteOutcome.Unchanged, same.Outcome);

        var moved = Profile("example/plain-files").Replace($"repository: \"{adapter.Package.Id}\"", "repository: \"example/other\"", StringComparison.Ordinal);
        Assert.Equal("repository-is-a-move", Assert.Single(ProfileChanges.Propose(suite, moved, false, new Dictionary<string, string>(), null, Sam).Problems).Code);

        var old = Profile("example/cloud-files", version: "profile/1", owner: false);
        Assert.Equal("profile-not-latest", Assert.Single(ProfileChanges.Propose(suite, old, false, new Dictionary<string, string>(), null, Sam).Problems).Code);

        var invalid = Profile("example/cloud-files").Replace("organisation", "Not An Id", StringComparison.Ordinal);
        Assert.Equal(SuiteOutcome.Refused, ProfileChanges.Propose(suite, invalid, false, new Dictionary<string, string>(), null, Sam).Outcome);

        // One open change at a time, and one proposed against an earlier profile isn't applied.
        var first = ProfileChanges.Propose(suite, Profile("example/cloud-files"), false, new Dictionary<string, string>(), null, Sam);
        Assert.Equal(SuiteOutcome.Done, first.Outcome);
        Assert.Equal("profile-change-open", Assert.Single(ProfileChanges.Propose(suite, Profile("example/other-files"), false, new Dictionary<string, string>(), null, Sam).Problems).Code);
        Approve(suite, first.Change!.Id);
        Provisioned.Record(suite, adapter, "Edit the profile by hand.", ("profile.md", Profile("example/hand-files")));
        Assert.Equal("profile-changed-since", Assert.Single(ProfileChanges.Apply(suite, first.Change.Id, Sam).Problems).Code);
    }

    [Fact]
    public void A_profile_1_profile_moves_to_profile_2_through_a_change_that_asks_for_the_owner()
    {
        var suite = Suite(version: "profile/1", owner: false);
        var installed = Path.Combine(suite.Root, ProfileMigrations.InstalledFolder);
        Directory.CreateDirectory(installed);
        File.Copy(Path.Combine(AppContext.BaseDirectory, "Contract", "profile", "migrations", "profile-1-to-2.json"), Path.Combine(installed, "profile-1-to-2.json"));
        var asked = ProfileChanges.Propose(suite, null, true, new Dictionary<string, string>(), null, Sam);
        Assert.Equal("supply-needed", Assert.Single(asked.Problems).Code);
        Assert.Contains("(--owner)", asked.Problems[0].Message, StringComparison.Ordinal);

        var proposed = ProfileChanges.Propose(suite, null, true, new Dictionary<string, string> { ["owner"] = "Sam Example" }, null, Sam);
        Assert.Equal(SuiteOutcome.Done, proposed.Outcome);
        Assert.Contains("The profile moves from format profile/1 to profile/2.", proposed.Changes);
        Assert.Empty(proposed.Marked);
        Approve(suite, proposed.Change!.Id);
        Assert.Equal(SuiteOutcome.Done, ProfileChanges.Apply(suite, proposed.Change.Id, Sam).Outcome);
        Assert.StartsWith("---\nformat: profile/2\n", Read(suite, "profile.md"), StringComparison.Ordinal);
        Assert.Null(AppDescription.Read(Read(suite, "apps/first-app/app.md"), "app.md", [])!.Regenerate);

        Assert.Equal(SuiteOutcome.Unchanged, ProfileChanges.Propose(suite, null, true, new Dictionary<string, string>(), null, Sam).Outcome);
    }

    [Fact]
    public void A_profile_that_isnt_set_up_is_set_up_by_the_interview_not_a_change()
    {
        var root = scratch.Make("new-suite");
        var suite = Provisioned.Suite(root, release, adapter);
        Assert.Equal("profile-not-set-up", Assert.Single(ProfileChanges.Propose(suite, Profile("example/plain-files"), false, new Dictionary<string, string>(), null, Sam).Problems).Code);

        // From an AI tool, the interview answered in chat is given whole, keeping the binding init made.
        var dropped = new GivenProfile(Profile("example/plain-files").Replace($"  repository: \"{adapter.Package.Id}\"\n", "", StringComparison.Ordinal)).Start(root);
        Assert.Equal(ProfileState.NotSetUp, dropped.State);
        Assert.Contains("doesn't keep the bindings", Assert.Single(dropped.Notices), StringComparison.Ordinal);

        var report = suite.AnswerInterview(new GivenProfile(Profile("example/plain-files")), Sam);
        Assert.Equal(SuiteOutcome.Done, report.Outcome);
        Assert.Equal(ProfileState.SetUp, PlaceholderProfileInterview.StateOf(root));
        Assert.Equal(["profile.md"], memory.History(root)[^1].Paths);
    }

    [Fact]
    public void A_standalone_app_is_marked_when_it_takes_a_version_that_binds_other_adapters()
    {
        var app = AppFixture.Standalone(scratch.Make("app"));
        var text = AppDescription.WithRegenerate(File.ReadAllText(Path.Combine(app, AppContract.FileName)), "0007");
        Assert.Equal("0007", AppDescription.Read(text, "app.md", [])!.Regenerate);
        Assert.Equal("0009", AppDescription.Read(AppDescription.WithRegenerate(text, "0009"), "app.md", [])!.Regenerate);
        Assert.Contains("regenerate-invalid", AppDescription.Read(text.Replace("0007", "soon", StringComparison.Ordinal), "app.md", []) is null ? "regenerate-invalid" : "", StringComparison.Ordinal);
        Assert.True(ProfileChanges.AdaptersChange(ProfileText.Read(Profile("a/b"), [])!, ProfileText.Read(Profile("a/c"), [])!));
        Assert.False(ProfileChanges.AdaptersChange(ProfileText.Read(Profile("a/b"), [])!, ProfileText.Read(Profile("a/b", needsApproval: false), [])!));
    }
}

// SPDX-FileCopyrightText: 2026 David Billingham (Quorfee)
//
// SPDX-License-Identifier: MPL-2.0

using Quorfee.Core.Profiles;

namespace Quorfee.Core.Tests.Profiles;

/// <summary>The profile read, written, checked, migrated and compared (contracts/profile; M2-02.R1, M2-02.V1).</summary>
public sealed class ProfileTests
{
    private static readonly string Contract = Path.Combine(AppContext.BaseDirectory, "Contract", "profile");

    private static string Example(string name) => File.ReadAllText(Path.Combine(Contract, name));

    private static Profile Read(string document)
    {
        var problems = new List<string>();
        var profile = ProfileText.Read(document, problems);
        Assert.Empty(problems);
        return profile!;
    }

    private static IReadOnlyDictionary<string, ProfileMigration> Migrations()
    {
        var problems = new List<string>();
        var found = Directory.EnumerateFiles(Path.Combine(Contract, "migrations"), "profile-*-to-*.json")
            .Select(f => ProfileMigration.Parse(File.ReadAllText(f), problems)!)
            .ToDictionary(m => m.From, StringComparer.Ordinal);
        Assert.Empty(problems);
        return found;
    }

    // The AI role the example profile names, read from it: the core never names a role id (ADR 0008).
    private static string ExampleRole => Read(Example("v2/profile.md")).Gates.Single(g => g.Key == "review-security").Value.Single(h => h.AiRole is not null).AiRole!;

    private static OwnerTypes Types() => OwnerTypes.Parse(Example("owner-types.json"), [])!;

    [Theory]
    [InlineData("v1/profile.md")]
    [InlineData("v2/profile.md")]
    [InlineData("v2/individual.md")]
    public void The_contract_s_examples_read_meet_the_rules_and_write_back_the_same(string example)
    {
        var text = Example(example);
        var profile = Read(text);
        Assert.Empty(ProfileRules.Check(profile, Types(), null, null));
        Assert.Equal(text, ProfileText.Render(profile, ProfileText.BodyOf(text)));
    }

    [Fact]
    public void The_version_two_example_reads_every_field()
    {
        var profile = Read(Example("v2/profile.md"));
        Assert.Equal(("profile/2", "setup", "organisation", "Sam Example"), (profile.Format, profile.Interview, profile.OwnerType, profile.Owner));
        Assert.Equal("example/plain-files", profile.Adapters["storage"]);
        Assert.Equal(ProfileAnswer.Words("Calm and plain, with large type."), profile.Answers.Single(a => a.Key == "look-and-feel").Value);
        Assert.Equal([GateHolder.Role(ExampleRole), GateHolder.PersonNamed("Ana Example")], profile.HoldersOf("review-security"));
        Assert.Equal([GateHolder.PersonNamed("Sam Example")], profile.HoldersOf("approve-suite-change"));
        Assert.True(profile.Holds("Ana Example", "approve-security"));
        Assert.False(profile.Holds("Sam Example", "approve-security"));
        Assert.Equal(new ProfileChangeApproval("approve-suite-change", true), profile.ProfileChanges);
        Assert.False(Read(Example("v2/individual.md")).Approval.NeedsApproval);
    }

    [Fact]
    public void Profiles_that_break_the_contract_are_refused_in_plain_words()
    {
        var good = Example("v2/profile.md");
        foreach (var (from, to, expected) in new[]
        {
            ("owner: \"Sam Example\"\n", "", "names its owner"),
            ("owner-type: \"organisation\"", "owner-type: \"creative\"", "isn't in the suite's owner-type catalogue"),
            ("  storage: \"example/plain-files\"", "  storage: \"plain-files\"", "isn't an adapter's id"),
            ("  change-method: [\"example-light-review\"]", "  change-method: [\"example/light-review\"]", "names an adapter"),
            ("ask-later: [\"data-location\", \"brand\"]", "ask-later: [\"look-and-feel\"]", "both answered and left to ask later"),
            ("    option: \"desktop\"", "    option: \"web\"", "both started with and planned"),
            ("format: profile/2", "format: profile/3", "isn't one this version of Quorfee reads"),
        })
        {
            var profile = Read(good.Replace(from, to, StringComparison.Ordinal));
            Assert.Contains(ProfileRules.Check(profile, Types(), null, null), p => p.Contains(expected, StringComparison.Ordinal));
        }

        var gates = Read(good);
        Assert.Contains(ProfileRules.Check(gates, Types(), new HashSet<string> { "approve-suite-change" }, new HashSet<string>()), p => p.Contains("The gate approve-security isn't a responsibility", StringComparison.Ordinal));
        Assert.Contains(ProfileRules.Check(gates, Types(), null, new HashSet<string>()), p => p.Contains($"The AI role {ExampleRole}", StringComparison.Ordinal));

        foreach (var (from, to) in new[]
        {
            ("    - person: \"Ana Example\"\n  review", "    - team: \"security\"\n  review"),
            ("  needs-approval: true", "  needs-approval: \"yes\""),
            ("format: profile/2\n", "format: profile/2\nformat: profile/2\n"),
            ("adapters:\n", "adapters:\n\tbad: \"x/y\"\n"),
        })
        {
            var problems = new List<string>();
            Assert.Null(ProfileText.Read(good.Replace(from, to, StringComparison.Ordinal), problems));
            Assert.NotEmpty(problems);
        }
    }

    [Fact]
    public void Before_the_interview_only_the_bindings_are_allowed()
    {
        var bindings = Read("---\nformat: profile/2\nadapters:\n  repository: \"example/local\"\n---\n");
        Assert.Empty(ProfileRules.Check(bindings, Types(), null, null));
        var more = Read("---\nformat: profile/2\nowner: \"Sam\"\n---\n");
        Assert.Contains(ProfileRules.Check(more, Types(), null, null), p => p.Contains("holds only its format", StringComparison.Ordinal));
    }

    // M2-02.V1: a version N profile migrates to N+1 and validates.
    [Fact]
    public void A_version_one_profile_migrates_to_version_two_and_validates()
    {
        var old = Example("v1/profile.md");
        Assert.Equal(["owner"], ProfileMigrations.Needs(old, Migrations()).Select(s => s.Field));

        var problems = new List<string>();
        Assert.Null(ProfileMigrations.Migrate(old, Migrations(), new Dictionary<string, string>(), problems));
        Assert.Contains(problems, p => p.Contains("Who owns this suite?", StringComparison.Ordinal));

        problems.Clear();
        var migrated = ProfileMigrations.Migrate(old, Migrations(), new Dictionary<string, string> { ["owner"] = "Sam Example" }, problems);
        Assert.Empty(problems);
        var profile = Read(migrated!);
        Assert.Equal(("profile/2", "Sam Example"), (profile.Format, profile.Owner));
        Assert.Empty(ProfileRules.Check(profile, Types(), null, null));
        var before = Read(old);
        Assert.Equal(before.Adapters, profile.Adapters);
        Assert.Equal(before.Answers, profile.Answers);
        Assert.Equal(before.Planned, profile.Planned);
        Assert.Equal(before.AskLater, profile.AskLater);
        Assert.Equal(ProfileText.BodyOf(old), ProfileText.BodyOf(migrated!));
    }

    [Fact]
    public void A_profile_not_set_up_migrates_with_nothing_asked_and_one_already_there_is_left()
    {
        var bindings = "---\nformat: profile/1\nadapters:\n  repository: \"example/local\"\n---\n# Profile\n";
        Assert.Empty(ProfileMigrations.Needs(bindings, Migrations()));
        var problems = new List<string>();
        Assert.Equal("---\nformat: profile/2\nadapters:\n  repository: \"example/local\"\n---\n# Profile\n", ProfileMigrations.Migrate(bindings, Migrations(), new Dictionary<string, string>(), problems));
        Assert.Empty(ProfileMigrations.Needs(Example("v2/profile.md"), Migrations()));
        Assert.Equal(Example("v2/profile.md"), ProfileMigrations.Migrate(Example("v2/profile.md"), Migrations(), new Dictionary<string, string>(), problems));
        Assert.Null(ProfileMigrations.Migrate(Example("v1/profile.md"), new Dictionary<string, ProfileMigration>(), new Dictionary<string, string> { ["owner"] = "Sam" }, problems));
        Assert.Contains(problems, p => p.Contains("no migration from profile/1", StringComparison.Ordinal));
    }

    [Fact]
    public void Every_kind_of_step_does_what_the_contract_says()
    {
        var problems = new List<string>();
        var migration = ProfileMigration.Parse("""
            {"format":"profile-migration/1","from":"profile/1","to":"profile/2","steps":[
              {"set":"format","value":"profile/2"},
              {"rename":"owner-name","to":"owner"},
              {"remove":"old-field"},
              {"supply":"owner","ask":"Who?","when":"interview"}]}
            """, problems)!;
        var migrated = ProfileMigrations.Migrate(
            "---\nformat: profile/1\ninterview: \"setup\"\nowner-type: \"individual\"\nowner-name: \"Kim\"\nold-field:\n  x: \"y\"\n---\nBody\n",
            new Dictionary<string, ProfileMigration> { ["profile/1"] = migration },
            new Dictionary<string, string>(),
            problems);
        Assert.Empty(problems);
        Assert.Equal("---\nformat: profile/2\ninterview: \"setup\"\nowner-type: \"individual\"\nowner: \"Kim\"\n---\nBody\n", migrated);
        Assert.Null(ProfileMigration.Parse("""{"format":"profile-migration/1","from":"profile/1","to":"profile/2","steps":[{"set":"x"}]}""", problems));
    }

    [Fact]
    public void The_diff_between_two_profiles_reads_in_plain_English()
    {
        var before = Read(Example("v2/profile.md"));
        Assert.Equal([ProfileDiff.Nothing], ProfileDiff.Describe(before, before));

        var after = before with
        {
            OwnerType = "individual",
            Adapters = new SortedDictionary<string, string>(StringComparer.Ordinal) { ["repository"] = "example/local-folder", ["storage"] = "example/database", ["hosting"] = "example/host" },
            Answers = [new("form-factors", ProfileAnswer.Of("web", "mobile")), new("look-and-feel", ProfileAnswer.Words("Bright."))],
            Planned = [new("form-factors", "desktop", "after the first release")],
            AskLater = ["brand", "framework"],
            Gates = [new("approve-security", [GateHolder.PersonNamed("Kim Example")])],
            ProfileChanges = new(null, false),
        };

        Assert.Equal(
            [
                "The owner type changes from organisation to individual.",
                "The hosting adapter is now example/host.",
                "The storage adapter changes from example/plain-files to example/database.",
                "The answer to form-factors changes from web to web and mobile.",
                "The answer to look-and-feel changes from \"Calm and plain, with large type.\" to \"Bright.\".",
                "The answer to change-method is taken away (it was example-light-review).",
                "mobile is no longer planned for form-factors.",
                "desktop, planned for form-factors, is now proposed \"after the first release\" rather than when asked later.",
                "framework is left to ask later.",
                "data-location is no longer left to ask later.",
                "approve-security is now held by Kim Example, rather than Ana Example.",
                $"review-security is held by the owner again, rather than the AI role {ExampleRole} and Ana Example.",
                "A change to the profile no longer waits for approval: it is recorded and approved as it is proposed, by whoever holds approve-suite-change.",
            ],
            ProfileDiff.Describe(before, after));
    }
}

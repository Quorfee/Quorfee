// SPDX-FileCopyrightText: 2026 David Billingham (Quorfee)
//
// SPDX-License-Identifier: MPL-2.0

using Quorfee.Core.Bundles;
using Quorfee.Core.Suites;
using Quorfee.Core.Tests.Bundles;

namespace Quorfee.Core.Tests.Suites;

/// <summary>M1-02.R1: init makes a folder a suite repository, and status reports on it.</summary>
public sealed class SuiteRepositoryTests : IDisposable
{
    private readonly Scratch scratch = new();
    private readonly string release;

    public SuiteRepositoryTests()
    {
        release = TestRelease.Write(scratch.Make("release"), "1.0.0");
    }

    public void Dispose() => scratch.Dispose();

    private string Folder(string name) => Path.Combine(scratch.Path, name);

    [Fact]
    public void Init_makes_an_empty_folder_a_valid_suite_repository()
    {
        var repository = new SuiteRepository(scratch.Make("empty"));

        var report = repository.Init(release, "Example Suite", "example-suite", new PlaceholderProfileInterview());

        Assert.Equal(SuiteOutcome.Done, report.Outcome);
        Assert.Equal(new SuiteDescription("example-suite", "Example Suite", "0.1.0"), report.Suite);
        Assert.True(report.BundleValid);
        Assert.Equal(BundleTree.CheckRelease(release).Manifest!.Integrity, report.Bundle!.Integrity);
        Assert.Equal(ProfileState.NotSetUp, report.Profile);
        Assert.Equal([SuiteRepository.ProfileNotSetUp], report.Notices);
        foreach (var folder in SuiteRepository.Folders)
        {
            Assert.True(Directory.Exists(Path.Combine(repository.Root, folder)), folder);
        }

        var status = repository.Status();
        Assert.Equal(SuiteOutcome.Done, status.Outcome);
        Assert.Empty(status.Problems);
    }

    [Fact]
    public void Init_makes_a_folder_that_isnt_there_yet()
    {
        var report = new SuiteRepository(Folder(Path.Combine("new", "suite"))).Init(release, "New", "new", new PlaceholderProfileInterview());

        Assert.Equal(SuiteOutcome.Done, report.Outcome);
        Assert.True(File.Exists(Folder(Path.Combine("new", "suite", "suite.md"))));
    }

    [Fact]
    public void Init_keeps_the_owners_files_and_never_overwrites_one()
    {
        var root = scratch.Make("existing");
        File.WriteAllText(Path.Combine(root, "notes.txt"), "mine\n");
        File.WriteAllText(Path.Combine(root, "profile.md"), "---\nformat: profile/1\ninterview: \"setup\"\nowner-type: \"individual\"\n---\n# Already here\n");
        Directory.CreateDirectory(Path.Combine(root, "rules"));
        File.WriteAllText(Path.Combine(root, "rules", "a-rule.md"), "# A rule\n");

        var report = new SuiteRepository(root).Init(release, "Existing", "existing", new PlaceholderProfileInterview());

        Assert.Equal(SuiteOutcome.Done, report.Outcome);
        Assert.Equal("mine\n", File.ReadAllText(Path.Combine(root, "notes.txt")));
        Assert.Equal("---\nformat: profile/1\ninterview: \"setup\"\nowner-type: \"individual\"\n---\n# Already here\n", File.ReadAllText(Path.Combine(root, "profile.md")));
        Assert.Equal("# A rule\n", File.ReadAllText(Path.Combine(root, "rules", "a-rule.md")));
        Assert.Equal(ProfileState.SetUp, report.Profile);
        Assert.Empty(report.Notices);
    }

    [Fact]
    public void Init_refuses_a_folder_that_is_already_a_suite_and_writes_nothing()
    {
        var root = scratch.Make("twice");
        var repository = new SuiteRepository(root);
        repository.Init(release, "Twice", "twice", new PlaceholderProfileInterview());
        var before = TestRelease.Freeze(root);

        var again = repository.Init(release, "Twice", "twice", new PlaceholderProfileInterview());

        Assert.Equal(SuiteOutcome.Refused, again.Outcome);
        Assert.Contains(again.Problems, p => p.Code == "already-a-suite");
        Assert.Equal(before, TestRelease.Snapshot(root));
    }

    [Fact]
    public void Init_refuses_a_folder_with_a_bundle_but_no_suite_md()
    {
        var root = scratch.Make("installed");
        new BundleInstaller(root).Install(release);

        var report = new SuiteRepository(root).Init(release, "Installed", "installed", new PlaceholderProfileInterview());

        Assert.Equal(SuiteOutcome.Refused, report.Outcome);
        Assert.Contains(report.Problems, p => p.Code == "already-installed");
        Assert.False(File.Exists(Path.Combine(root, "suite.md")));
    }

    [Theory]
    [InlineData("Valid", "Not An Id", "id-invalid")]
    [InlineData("  ", "valid", "name-invalid")]
    [InlineData("Two\nlines", "valid", "name-invalid")]
    public void Init_refuses_a_name_or_id_the_contract_doesnt_allow(string name, string id, string code)
    {
        var report = new SuiteRepository(Folder("refused")).Init(release, name, id, new PlaceholderProfileInterview());

        Assert.Equal(SuiteOutcome.Refused, report.Outcome);
        Assert.Contains(report.Problems, p => p.Code == code);
        Assert.False(Directory.Exists(Folder("refused")));
    }

    [Fact]
    public void Init_refuses_a_tampered_release_and_writes_nothing()
    {
        File.AppendAllText(Path.Combine(release, "roles", "example-role.md"), "tampered\n");

        var report = new SuiteRepository(Folder("tampered")).Init(release, "Tampered", "tampered", new PlaceholderProfileInterview());

        Assert.Equal(SuiteOutcome.Refused, report.Outcome);
        Assert.Contains(report.Problems, p => p.Code == "file-changed" && p.Message.StartsWith("The bundle release can't be installed", StringComparison.Ordinal));
        Assert.False(Directory.Exists(Folder("tampered")));
    }

    [Fact]
    public void Init_that_fails_part_way_removes_what_it_made()
    {
        var root = scratch.Make("failing");
        File.WriteAllText(Path.Combine(root, "notes.txt"), "mine\n");
        var before = TestRelease.Snapshot(root).ToDictionary(e => e.Key, e => e.Value.Hash);

        var report = new SuiteRepository(root).Init(release, "Failing", "failing", new FailingInterview());

        Assert.Equal(SuiteOutcome.Failed, report.Outcome);
        Assert.Contains(report.Problems, p => p.Code == "step-failed");
        Assert.Equal(before, TestRelease.Snapshot(root).ToDictionary(e => e.Key, e => e.Value.Hash));
    }

    [Fact]
    public void Status_reports_a_folder_that_isnt_a_suite()
    {
        var report = new SuiteRepository(scratch.Make("plain")).Status();

        Assert.Equal(SuiteOutcome.Problems, report.Outcome);
        Assert.Contains(report.Problems, p => p.Code == "not-a-suite");
        Assert.Contains(report.Problems, p => p.Code == "not-installed");
        Assert.Null(report.Suite);
        Assert.Null(report.Bundle);
    }

    [Fact]
    public void Status_reports_a_damaged_installation_and_an_unreadable_suite_md_and_changes_nothing()
    {
        var root = scratch.Make("damaged");
        var repository = new SuiteRepository(root);
        repository.Init(release, "Damaged", "damaged", new PlaceholderProfileInterview());
        File.AppendAllText(Path.Combine(root, ".quorfee", "skills", "example-skill", "skill.md"), "edited\n");
        File.WriteAllText(Path.Combine(root, "suite.md"), "# No front matter\n");
        var before = TestRelease.Freeze(root);

        var report = repository.Status();

        Assert.Equal(SuiteOutcome.Problems, report.Outcome);
        Assert.Contains(report.Problems, p => p.Code == "file-changed" && p.Path == ".quorfee/skills/example-skill/skill.md");
        Assert.Contains(report.Problems, p => p.Code == "suite-unreadable");
        Assert.False(report.BundleValid);
        Assert.Equal("1.0.0", report.Bundle!.Version.Text);
        Assert.Equal(before, TestRelease.Snapshot(root));
    }

    [Fact]
    public void Status_says_whether_the_profile_is_set_up()
    {
        var root = scratch.Make("profile");
        var repository = new SuiteRepository(root);
        repository.Init(release, "Profile", "profile", new PlaceholderProfileInterview());
        Assert.Equal(ProfileState.NotSetUp, repository.Status().Profile);

        File.WriteAllText(Path.Combine(root, "profile.md"), "---\nformat: profile/1\ninterview: \"setup\"\nowner-type: \"individual\"\n---\n");
        Assert.Equal(ProfileState.SetUp, repository.Status().Profile);
        Assert.Empty(repository.Status().Notices);

        File.Delete(Path.Combine(root, "profile.md"));
        Assert.Equal(ProfileState.Missing, repository.Status().Profile);
        Assert.Equal(SuiteOutcome.Done, repository.Status().Outcome);
    }

    private sealed class FailingInterview : IProfileInterview
    {
        public ProfileInterviewResult Start(string repositoryRoot)
        {
            File.WriteAllText(Path.Combine(repositoryRoot, "profile.md"), "half written");
            throw new IOException("the disk is full");
        }
    }
}

// SPDX-FileCopyrightText: 2026 David Billingham (Quorfee)
//
// SPDX-License-Identifier: MPL-2.0

using Quorfee.Core.Bundles;

namespace Quorfee.Core.Tests.Bundles;

/// <summary>M1-01.V1: install into an empty repository, install again with no change, upgrade and roll back,
/// verifying the integrity hash at each step, and refusing a tampered bundle.</summary>
public sealed class BundleInstallerTests : IDisposable
{
    private readonly Scratch scratch = new();
    private readonly string repository;
    private readonly BundleInstaller installer;

    public BundleInstallerTests()
    {
        repository = scratch.Make("repository");
        installer = new BundleInstaller(repository);
    }

    public void Dispose() => scratch.Dispose();

    [Fact]
    public void Installs_into_an_empty_repository()
    {
        var release = TestRelease.Write(scratch.Make("r1"), "1.0.0");

        var result = installer.Install(release);

        Assert.Equal(BundleOutcome.Installed, result.Outcome);
        Assert.True(installer.Check().IsValid);
        Assert.Equal(BundleTree.CheckRelease(release).Manifest!.Integrity, installer.Check().Manifest!.Integrity);
        Assert.True(File.Exists(Path.Combine(installer.Root, "roles", "example-role.md")));
    }

    [Fact]
    public void Installing_again_changes_nothing_not_even_a_timestamp()
    {
        var release = TestRelease.Write(scratch.Make("r1"), "1.0.0");
        installer.Install(release);
        var before = TestRelease.Freeze(installer.Root);

        var result = installer.Install(release);

        Assert.Equal(BundleOutcome.Unchanged, result.Outcome);
        Assert.Equal(before, TestRelease.Snapshot(installer.Root));
    }

    [Fact]
    public void Upgrades_and_rolls_back_to_exactly_what_was_there()
    {
        installer.Install(TestRelease.Write(scratch.Make("r1"), "1.0.0"));
        var original = TestRelease.Snapshot(installer.Root);
        var originalIntegrity = installer.Check().Manifest!.Integrity;

        var newer = TestRelease.Write(scratch.Make("r2"), "1.1.0");
        var upgrade = installer.Upgrade(newer);

        Assert.Equal(BundleOutcome.Upgraded, upgrade.Outcome);
        Assert.Equal("1.1.0", installer.Check().Manifest!.Version.Text);
        Assert.Equal(BundleTree.CheckRelease(newer).Manifest!.Integrity, installer.Check().Manifest!.Integrity);
        Assert.True(installer.Check().IsValid);
        Assert.True(installer.CanRollBack);

        var rollBack = installer.RollBack();

        Assert.Equal(BundleOutcome.RolledBack, rollBack.Outcome);
        Assert.True(installer.Check().IsValid);
        Assert.Equal(originalIntegrity, installer.Check().Manifest!.Integrity);
        Assert.Equal(original.ToDictionary(e => e.Key, e => e.Value.Hash), TestRelease.Snapshot(installer.Root).ToDictionary(e => e.Key, e => e.Value.Hash));
        Assert.False(installer.CanRollBack);
        Assert.False(Directory.Exists(Path.Combine(installer.Root, BundleInstaller.PreviousFolder)));
    }

    [Fact]
    public void An_upgrade_removes_files_the_new_release_no_longer_has()
    {
        installer.Install(TestRelease.Write(scratch.Make("r1"), "1.0.0"));
        var files = TestRelease.Default("2.0.0");
        files.Remove(InBundle.Templates("example-template.md"));

        installer.Upgrade(TestRelease.Write(scratch.Make("r2"), "2.0.0", files));

        Assert.False(File.Exists(Path.Combine(installer.Root, "templates", "example-template.md")));
        Assert.True(installer.Check().IsValid);
    }

    [Theory]
    [InlineData("changed-file")]
    [InlineData("added-file")]
    [InlineData("removed-file")]
    [InlineData("changed-manifest")]
    public void A_tampered_release_is_refused_and_nothing_is_written(string tampering)
    {
        var release = TestRelease.Write(scratch.Make("r1"), "1.0.0");
        Tamper(release, tampering);

        var result = installer.Install(release);

        Assert.Equal(BundleOutcome.Refused, result.Outcome);
        Assert.NotEmpty(result.Problems);
        Assert.False(installer.IsInstalled);
    }

    [Fact]
    public void A_tampered_upgrade_is_refused_and_the_installation_is_left_as_it_was()
    {
        installer.Install(TestRelease.Write(scratch.Make("r1"), "1.0.0"));
        var before = TestRelease.Freeze(installer.Root);
        var release = TestRelease.Write(scratch.Make("r2"), "1.1.0");
        Tamper(release, "changed-file");

        var result = installer.Upgrade(release);

        Assert.Equal(BundleOutcome.Refused, result.Outcome);
        Assert.Contains(result.Problems, p => p.Code == "file-changed");
        Assert.Equal(before, TestRelease.Snapshot(installer.Root));
    }

    [Fact]
    public void A_damaged_installation_is_reported_not_repaired_until_reinstalled()
    {
        var release = TestRelease.Write(scratch.Make("r1"), "1.0.0");
        installer.Install(release);
        File.AppendAllText(Path.Combine(installer.Root, "skills", "example-skill", "skill.md"), "edited by hand\n");

        var check = installer.Check();
        Assert.False(check.IsValid);
        Assert.Contains(check.Problems, p => p.Code == "file-changed" && p.Path == InBundle.Skills("example-skill/skill.md"));

        var install = installer.Install(release);
        Assert.Equal(BundleOutcome.Refused, install.Outcome);
        Assert.Contains(install.Problems, p => p.Code == "installation-damaged");
        Assert.False(installer.Check().IsValid);

        var upgrade = installer.Upgrade(TestRelease.Write(scratch.Make("r2"), "1.1.0"));
        Assert.Equal(BundleOutcome.Refused, upgrade.Outcome);

        var reinstall = installer.Reinstall(release);
        Assert.Equal(BundleOutcome.Reinstalled, reinstall.Outcome);
        Assert.True(installer.Check().IsValid);
    }

    [Fact]
    public void A_file_added_to_an_installation_makes_it_damaged()
    {
        installer.Install(TestRelease.Write(scratch.Make("r1"), "1.0.0"));
        File.WriteAllText(Path.Combine(installer.Root, "roles", "extra.md"), "# Extra\n");

        Assert.Contains(installer.Check().Problems, p => p.Code == "file-unlisted" && p.Path == InBundle.Roles("extra.md"));
    }

    [Fact]
    public void Other_folders_in_dot_quorfee_are_not_part_of_the_installation()
    {
        installer.Install(TestRelease.Write(scratch.Make("r1"), "1.0.0"));
        var inherited = Path.Combine(installer.Root, "inherited");
        Directory.CreateDirectory(inherited);
        File.WriteAllText(Path.Combine(inherited, "inherited.json"), "{}\n");

        Assert.True(installer.Check().IsValid);
        installer.Upgrade(TestRelease.Write(scratch.Make("r2"), "1.1.0"));
        installer.RollBack();
        Assert.True(File.Exists(Path.Combine(inherited, "inherited.json")));
    }

    [Fact]
    public void Reinstalling_a_valid_installation_changes_nothing_not_even_a_timestamp()
    {
        var release = TestRelease.Write(scratch.Make("r1"), "1.0.0");
        installer.Install(release);
        var before = TestRelease.Freeze(installer.Root);

        var result = installer.Reinstall(release);

        Assert.Equal(BundleOutcome.Unchanged, result.Outcome);
        Assert.Equal(before, TestRelease.Snapshot(installer.Root));
    }

    [Fact]
    public void Reinstalling_a_different_release_is_refused()
    {
        installer.Install(TestRelease.Write(scratch.Make("r1"), "1.0.0"));

        var result = installer.Reinstall(TestRelease.Write(scratch.Make("r2"), "1.1.0"));

        Assert.Equal(BundleOutcome.Refused, result.Outcome);
        Assert.Contains(result.Problems, p => p.Code == "release-differs");
    }

    [Fact]
    public void Installing_a_different_release_over_one_is_refused()
    {
        installer.Install(TestRelease.Write(scratch.Make("r1"), "1.0.0"));

        var result = installer.Install(TestRelease.Write(scratch.Make("r2"), "1.1.0"));

        Assert.Equal(BundleOutcome.Refused, result.Outcome);
        Assert.Contains(result.Problems, p => p.Code == "already-installed");
    }

    [Fact]
    public void The_same_version_with_different_content_is_refused()
    {
        installer.Install(TestRelease.Write(scratch.Make("r1"), "1.0.0"));
        var files = TestRelease.Default("1.0.0");
        files[InBundle.Templates("example-template.md")] = "# Example template, released again\n";
        var release = TestRelease.Write(scratch.Make("r1b"), "1.0.0", files);

        Assert.Contains(installer.Install(release).Problems, p => p.Code == "version-reused");
        Assert.Contains(installer.Upgrade(release).Problems, p => p.Code == "version-reused");
    }

    [Fact]
    public void Upgrading_to_an_earlier_version_or_another_bundle_is_refused()
    {
        installer.Install(TestRelease.Write(scratch.Make("r1"), "1.2.0"));

        Assert.Contains(installer.Upgrade(TestRelease.Write(scratch.Make("r0"), "1.1.0")).Problems, p => p.Code == "version-earlier");
        Assert.Contains(installer.Upgrade(TestRelease.Write(scratch.Make("fork"), "9.0.0", id: "a-fork")).Problems, p => p.Code == "bundle-differs");
    }

    [Fact]
    public void Upgrading_to_the_installed_release_changes_nothing()
    {
        var release = TestRelease.Write(scratch.Make("r1"), "1.0.0");
        installer.Install(release);
        var before = TestRelease.Freeze(installer.Root);

        Assert.Equal(BundleOutcome.Unchanged, installer.Upgrade(release).Outcome);
        Assert.Equal(before, TestRelease.Snapshot(installer.Root));
        Assert.False(installer.CanRollBack);
    }

    [Fact]
    public void A_pre_release_upgrades_to_its_release()
    {
        installer.Install(TestRelease.Write(scratch.Make("r1"), "2.0.0-rc.1"));

        Assert.Equal(BundleOutcome.Upgraded, installer.Upgrade(TestRelease.Write(scratch.Make("r2"), "2.0.0")).Outcome);
    }

    [Fact]
    public void Rolling_back_with_nothing_kept_is_refused()
    {
        installer.Install(TestRelease.Write(scratch.Make("r1"), "1.0.0"));

        Assert.Contains(installer.RollBack().Problems, p => p.Code == "nothing-to-roll-back");
    }

    [Fact]
    public void A_changed_kept_installation_is_not_restored()
    {
        installer.Install(TestRelease.Write(scratch.Make("r1"), "1.0.0"));
        installer.Upgrade(TestRelease.Write(scratch.Make("r2"), "1.1.0"));
        var before = TestRelease.Freeze(installer.Root);
        File.AppendAllText(Path.Combine(installer.Root, BundleInstaller.PreviousFolder, "templates", "example-template.md"), "edited\n");

        var result = installer.RollBack();

        Assert.Equal(BundleOutcome.Refused, result.Outcome);
        Assert.Contains(result.Problems, p => p.Code == "previous-damaged");
        Assert.Equal("1.1.0", installer.Check().Manifest!.Version.Text);
        Assert.Equal(before.Where(e => !e.Key.StartsWith(BundleInstaller.PreviousFolder, StringComparison.Ordinal)), TestRelease.Snapshot(installer.Root).Where(e => !e.Key.StartsWith(BundleInstaller.PreviousFolder, StringComparison.Ordinal)));
    }

    [Fact]
    public void A_release_with_anything_beside_the_five_folders_is_refused()
    {
        var release = TestRelease.Write(scratch.Make("r1"), "1.0.0");
        Directory.CreateDirectory(Path.Combine(release, "adapters", "storage"));

        var result = installer.Install(release);

        Assert.Contains(result.Problems, p => p.Code == "unexpected-entry" && p.Path == "adapters");
        Assert.False(installer.IsInstalled);
    }

    [Fact]
    public void A_release_holding_a_link_is_refused()
    {
        var release = TestRelease.Write(scratch.Make("r1"), "1.0.0");
        var outside = Path.Combine(scratch.Path, "outside.md");
        File.WriteAllText(outside, "# Outside\n");
        try
        {
            File.CreateSymbolicLink(Path.Combine(release, "roles", "link.md"), outside);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            Assert.Skip("This machine can't make symbolic links.");
        }

        var result = installer.Install(release);

        Assert.Contains(result.Problems, p => p.Code == "link-refused" && p.Path == InBundle.Roles("link.md"));
        Assert.False(installer.IsInstalled);
    }

    [Fact]
    public void A_failed_upgrade_leaves_the_installation_and_keeps_the_earlier_rollback_copy()
    {
        installer.Install(TestRelease.Write(scratch.Make("r1"), "1.0.0"));
        installer.Upgrade(TestRelease.Write(scratch.Make("r2"), "1.1.0"));
        var before = Hashes(installer.Root);

        // The swap fails part-way: the manifest and the contracts folder are already in place when the roles folder fails.
        var failing = new BundleInstaller(repository)
        {
            BeforeMoveIn = target =>
            {
                if (Path.GetFileName(target) == "roles")
                {
                    throw new IOException("the disk is full");
                }
            },
        };
        var result = failing.Upgrade(TestRelease.Write(scratch.Make("r3"), "1.2.0"));

        Assert.Equal(BundleOutcome.Failed, result.Outcome);
        Assert.Contains(result.Problems, p => p.Code == "step-failed");
        Assert.Equal(before, Hashes(installer.Root));
        Assert.Equal("1.1.0", installer.Check().Manifest!.Version.Text);
        Assert.True(installer.CanRollBack);

        Assert.Equal(BundleOutcome.RolledBack, installer.RollBack().Outcome);
        Assert.Equal("1.0.0", installer.Check().Manifest!.Version.Text);
    }

    [Fact]
    public void Each_upgrade_keeps_the_installation_it_replaced()
    {
        installer.Install(TestRelease.Write(scratch.Make("r1"), "1.0.0"));
        installer.Upgrade(TestRelease.Write(scratch.Make("r2"), "1.1.0"));
        installer.Upgrade(TestRelease.Write(scratch.Make("r3"), "1.2.0"));

        Assert.Equal(BundleOutcome.RolledBack, installer.RollBack().Outcome);
        Assert.Equal("1.1.0", installer.Check().Manifest!.Version.Text);
        Assert.True(installer.Check().IsValid);
        string[] expected = [BundleContract.ManifestName, .. BundleContract.Folders];
        Assert.Equal(expected.Order(StringComparer.Ordinal), Directory.EnumerateFileSystemEntries(installer.Root).Select(Path.GetFileName).Order(StringComparer.Ordinal));
    }

    [Fact]
    public void A_stale_staging_folder_from_an_interrupted_step_is_cleared()
    {
        var staging = Path.Combine(installer.Root, ".staging", "roles");
        Directory.CreateDirectory(staging);
        File.WriteAllText(Path.Combine(staging, "left-over.md"), "# Left over\n");

        Assert.Equal(BundleOutcome.Installed, installer.Install(TestRelease.Write(scratch.Make("r1"), "1.0.0")).Outcome);
        Assert.False(Directory.Exists(Path.Combine(installer.Root, ".staging")));
        Assert.True(installer.Check().IsValid);
    }

    private static Dictionary<string, string> Hashes(string directory) =>
        TestRelease.Snapshot(directory).ToDictionary(e => e.Key, e => e.Value.Hash);

    private static void Tamper(string release, string tampering)
    {
        switch (tampering)
        {
            case "changed-file":
                File.AppendAllText(Path.Combine(release, "roles", "example-role.md"), "tampered\n");
                break;
            case "added-file":
                File.WriteAllText(Path.Combine(release, "skills", "extra.md"), "# Extra\n");
                break;
            case "removed-file":
                File.Delete(Path.Combine(release, "workflows", "example-workflow.md"));
                break;
            case "changed-manifest":
                var manifest = Path.Combine(release, BundleContract.ManifestName);
                File.WriteAllText(manifest, File.ReadAllText(manifest).Replace("\"1.0.0\"", "\"1.0.1\"", StringComparison.Ordinal));
                break;
        }
    }
}

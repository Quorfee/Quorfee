// SPDX-FileCopyrightText: 2026 David Billingham (Quorfee)
//
// SPDX-License-Identifier: MPL-2.0

namespace Quorfee.Core.Bundles;

/// <summary>What a step did.</summary>
public enum BundleOutcome
{
    /// <summary>The release was installed where there was none.</summary>
    Installed,

    /// <summary>The same release was already installed. Nothing was written.</summary>
    Unchanged,

    /// <summary>A damaged installation was replaced by a fresh copy of the same release.</summary>
    Reinstalled,

    /// <summary>A newer release replaced the installation, and the one it replaced was kept for rolling back.</summary>
    Upgraded,

    /// <summary>The installation from before the last upgrade was restored.</summary>
    RolledBack,

    /// <summary>The step was refused before anything was written. The installation is as it was.</summary>
    Refused,

    /// <summary>The step failed part-way, and the installation was put back as it was.</summary>
    Failed,
}

/// <summary>The result of a step: what happened, the manifest now installed if any, and the problems that stopped it.</summary>
public sealed record BundleResult(BundleOutcome Outcome, BundleManifest? Installed, IReadOnlyList<BundleProblem> Problems)
{
    public bool Succeeded => Outcome is not (BundleOutcome.Refused or BundleOutcome.Failed);
}

/// <summary>
/// Installs, reinstalls, upgrades and rolls back the bundle in one repository, under <c>.quorfee/</c>, with the
/// results the bundle contract asks for: installing again changes nothing; every step checks the release before
/// it writes; a step that fails part-way leaves the installation as it was; rolling back restores it exactly.
/// A damaged installation is reported, never repaired quietly.
/// </summary>
/// <remarks>
/// The installation an upgrade replaces is kept in <c>.quorfee/previous/</c> until the next upgrade or a roll back,
/// so rolling back needs nothing outside the repository. An upgrade that fails keeps the copy that was there.
/// </remarks>
public sealed class BundleInstaller
{
    /// <summary>The folder, inside <c>.quorfee/</c>, that keeps the installation an upgrade replaced.</summary>
    public const string PreviousFolder = "previous";

    private const string StagingFolder = ".staging";
    private const string OutgoingFolder = ".outgoing";
    private const string RetiringFolder = ".retiring";

    public BundleInstaller(string repositoryRoot)
    {
        Root = Path.GetFullPath(Path.Combine(repositoryRoot, BundleContract.InstallFolder));
    }

    /// <summary>The installation's folder, <c>.quorfee/</c> in the repository.</summary>
    public string Root { get; }

    /// <summary>
    /// For tests only: called with each entry's target just before it is moved into place, so a test can make a
    /// step fail part-way through the swap.
    /// </summary>
    internal Action<string>? BeforeMoveIn { get; init; }

    private string Previous => Path.Combine(Root, PreviousFolder);

    /// <summary>Whether a bundle is installed at all, valid or not.</summary>
    public bool IsInstalled => Entries(Root).Any(e => File.Exists(e) || Directory.Exists(e));

    /// <summary>Whether an earlier installation is kept that a roll back would restore.</summary>
    public bool CanRollBack => File.Exists(Path.Combine(Previous, BundleContract.ManifestName));

    /// <summary>Checks the current installation.</summary>
    public BundleCheck Check() => BundleTree.CheckInstallation(Root);

    /// <summary>Installs a release where none is installed. Installing the same release again changes nothing.</summary>
    public BundleResult Install(string releaseDirectory)
    {
        var release = BundleTree.CheckRelease(releaseDirectory);
        if (!release.IsValid)
        {
            return Refused(release.Problems);
        }

        if (!IsInstalled)
        {
            return Replace(releaseDirectory, release.Manifest!, keepPrevious: false, BundleOutcome.Installed);
        }

        var current = Check();
        if (!current.IsValid)
        {
            return Refused([.. current.Problems, Damaged()]);
        }

        if (SameRelease(current.Manifest!, release.Manifest!, out var clash))
        {
            return new(BundleOutcome.Unchanged, current.Manifest, []);
        }

        return Refused(clash is not null ? [clash] :
            [new("already-installed", null, $"Release {current.Manifest!.Id} {current.Manifest.Version} is installed. Use upgrade to move to {release.Manifest!.Version}.")]);
    }

    /// <summary>Replaces a damaged installation with a fresh copy of the same release.</summary>
    public BundleResult Reinstall(string releaseDirectory)
    {
        var release = BundleTree.CheckRelease(releaseDirectory);
        if (!release.IsValid)
        {
            return Refused(release.Problems);
        }

        var problems = new List<BundleProblem>();
        var installed = BundleTree.ReadManifest(Root, problems);
        if (installed is null)
        {
            return Refused([.. problems, new("release-unknown", null, "The installation's manifest can't be read, so there is no telling which release it was. Reinstalling needs it.")]);
        }

        if (installed.Id != release.Manifest!.Id || installed.Version.CompareTo(release.Manifest.Version) != 0)
        {
            return Refused([new("release-differs", null, $"Release {installed.Id} {installed.Version} is installed. Reinstalling takes the same release, not {release.Manifest.Id} {release.Manifest.Version}.")]);
        }

        if (installed.Integrity != release.Manifest.Integrity)
        {
            return Refused([ReleasedTwice(release.Manifest)]);
        }

        if (Check().IsValid)
        {
            return new(BundleOutcome.Unchanged, installed, []);
        }

        return Replace(releaseDirectory, release.Manifest, keepPrevious: false, BundleOutcome.Reinstalled);
    }

    /// <summary>Moves a valid installation to a newer release of the same bundle, keeping the one it replaces.</summary>
    public BundleResult Upgrade(string releaseDirectory)
    {
        var release = BundleTree.CheckRelease(releaseDirectory);
        if (!release.IsValid)
        {
            return Refused(release.Problems);
        }

        if (!IsInstalled)
        {
            return Refused([new("not-installed", null, "No bundle is installed. Use install.")]);
        }

        var current = Check();
        if (!current.IsValid)
        {
            return Refused([.. current.Problems, Damaged()]);
        }

        var from = current.Manifest!;
        var to = release.Manifest!;
        if (from.Id != to.Id)
        {
            return Refused([new("bundle-differs", null, $"The installed bundle is \"{from.Id}\", and this release is of \"{to.Id}\". An upgrade never moves from one bundle to another.")]);
        }

        var order = to.Version.CompareTo(from.Version);
        if (order == 0)
        {
            return SameRelease(from, to, out var clash) ? new(BundleOutcome.Unchanged, from, []) : Refused([clash!]);
        }

        if (order < 0)
        {
            return Refused([new("version-earlier", null, $"Release {to.Version} is earlier than the installed {from.Version}. Use roll back to return to the release before the last upgrade.")]);
        }

        return Replace(releaseDirectory, to, keepPrevious: true, BundleOutcome.Upgraded);
    }

    /// <summary>Restores the installation from before the last upgrade, exactly as it was.</summary>
    public BundleResult RollBack()
    {
        if (!CanRollBack)
        {
            return Refused([new("nothing-to-roll-back", null, "No earlier installation is kept. Only the last upgrade can be rolled back.")]);
        }

        var previous = BundleTree.CheckInstallation(Previous);
        if (!previous.IsValid)
        {
            return Refused([.. previous.Problems, new("previous-damaged", PreviousFolder, "The kept installation has been changed or damaged, so it can't be restored.")]);
        }

        var result = Replace(Previous, previous.Manifest!, keepPrevious: false, BundleOutcome.RolledBack);
        if (result.Succeeded)
        {
            DeleteIfPresent(Previous);
        }

        return result;
    }

    // Copies the source into a staging folder and checks the copy, then swaps it in. If the swap fails part-way,
    // the entries moved out are moved back, so the installation is never left half of each. An upgrade keeps what it
    // replaced as the new rollback copy only once the swap has succeeded, so a failed upgrade keeps the earlier one.
    private BundleResult Replace(string source, BundleManifest manifest, bool keepPrevious, BundleOutcome outcome)
    {
        var staging = Path.Combine(Root, StagingFolder);
        var outgoing = Path.Combine(Root, OutgoingFolder);
        var movedOut = new List<(string From, string To)>();
        var movedIn = new List<string>();
        try
        {
            Directory.CreateDirectory(Root);
            DeleteIfPresent(staging);
            Copy(source, staging, manifest);
            var staged = BundleTree.CheckInstallation(staging);
            if (!staged.IsValid || staged.Manifest!.Integrity != manifest.Integrity)
            {
                DeleteIfPresent(staging);
                return new(BundleOutcome.Failed, null, [.. staged.Problems, new("copy-failed", null, "The release didn't copy intact. Nothing was changed.")]);
            }

            DeleteIfPresent(outgoing);
            DeleteIfPresent(Path.Combine(Root, RetiringFolder));
            Directory.CreateDirectory(outgoing);
            foreach (var entry in Entries(Root))
            {
                var target = Path.Combine(outgoing, Path.GetFileName(entry));
                if (Move(entry, target))
                {
                    movedOut.Add((entry, target));
                }
            }

            foreach (var entry in Entries(staging))
            {
                var target = Path.Combine(Root, Path.GetFileName(entry));
                BeforeMoveIn?.Invoke(target);
                if (Move(entry, target))
                {
                    movedIn.Add(target);
                }
            }

            if (keepPrevious)
            {
                KeepAsPrevious(outgoing);
            }

            // The step has succeeded. What is left is tidying up, which a later step does again if it fails here.
            TryDelete(staging);
            TryDelete(outgoing);
            return new(outcome, manifest, []);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            foreach (var entry in movedIn)
            {
                TryDelete(entry);
            }

            var allBack = true;
            foreach (var (from, to) in movedOut)
            {
                allBack &= TryMove(to, from);
            }

            TryDelete(staging);
            if (allBack)
            {
                TryDelete(outgoing);
            }

            return new(BundleOutcome.Failed, null, [new("step-failed", null, $"The step failed part-way and the installation was put back as it was: {e.Message}")]);
        }
    }

    // Makes the installation just replaced the rollback copy. The earlier copy is renamed aside first, and is put
    // back if the new one can't take its place, so there is always one rollback copy whatever fails.
    private void KeepAsPrevious(string outgoing)
    {
        var retiring = Path.Combine(Root, RetiringFolder);
        var hadPrevious = Move(Previous, retiring);
        try
        {
            Directory.Move(outgoing, Previous);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            if (hadPrevious)
            {
                TryMove(retiring, Previous);
            }

            throw;
        }

        TryDelete(retiring);
    }

    // Copies only what the manifest lists, so nothing else can come along with a release.
    private static void Copy(string source, string target, BundleManifest manifest)
    {
        Directory.CreateDirectory(target);
        File.Copy(Path.Combine(source, BundleContract.ManifestName), Path.Combine(target, BundleContract.ManifestName));
        foreach (var file in manifest.Files)
        {
            var to = BundleTree.Resolve(target, file.Path);
            Directory.CreateDirectory(Path.GetDirectoryName(to)!);
            File.Copy(BundleTree.Resolve(source, file.Path), to);
        }
    }

    private static IEnumerable<string> Entries(string root) =>
        [Path.Combine(root, BundleContract.ManifestName), .. BundleContract.Folders.Select(f => Path.Combine(root, f))];

    private static bool Move(string from, string to)
    {
        if (Directory.Exists(from))
        {
            Directory.Move(from, to);
            return true;
        }

        if (File.Exists(from))
        {
            File.Move(from, to);
            return true;
        }

        return false;
    }

    private static void DeleteIfPresent(string path)
    {
        if (Directory.Exists(path))
        {
            Directory.Delete(path, recursive: true);
        }
        else if (File.Exists(path))
        {
            File.Delete(path);
        }
    }

    private static void TryDelete(string path)
    {
        try
        {
            DeleteIfPresent(path);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            // Best effort while putting things back; the original entries are what matter.
        }
    }

    private static bool TryMove(string from, string to)
    {
        try
        {
            Move(from, to);
            return true;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            // Best effort; a later check reports anything left out of place.
            return false;
        }
    }

    private static bool SameRelease(BundleManifest installed, BundleManifest release, out BundleProblem? clash)
    {
        clash = null;
        if (installed.Id != release.Id || installed.Version.CompareTo(release.Version) != 0)
        {
            return false;
        }

        if (installed.Integrity == release.Integrity)
        {
            return true;
        }

        clash = ReleasedTwice(release);
        return false;
    }

    private static BundleProblem ReleasedTwice(BundleManifest release) =>
        new("version-reused", null, $"Release {release.Id} {release.Version} has different content from the one installed under the same version. A version is released only once, so this release is refused.");

    private static BundleProblem Damaged() =>
        new("installation-damaged", null, "The installed bundle has been changed or damaged. Nothing was changed; reinstall the same release to repair it.");

    private static BundleResult Refused(IReadOnlyList<BundleProblem> problems) => new(BundleOutcome.Refused, null, problems);
}

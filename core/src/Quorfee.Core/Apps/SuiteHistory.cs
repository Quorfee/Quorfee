// SPDX-FileCopyrightText: 2026 David Billingham (Quorfee)
//
// SPDX-License-Identifier: MPL-2.0

using Quorfee.Core.Bundles;
using Quorfee.Core.Repositories;
using Quorfee.Core.Suites;

namespace Quorfee.Core.Apps;

/// <summary>
/// Reads what an app inherits from a suite at one suite version, through the suite's repository adapter (M2-07.R3).
/// A suite version is found by what <c>suite.md</c> says, never by an adapter's point (the repository capability's
/// rule 2): its files are those of the change that first gave <c>suite.md</c> that version.
/// </summary>
public static class SuiteHistory
{
    /// <summary>
    /// What an app inherits, as paths in the suite: the profile, the suite's own rules, roles, responsibilities,
    /// skills, workflows and theme, and the installed bundle (contracts/app, the inherited copy).
    /// </summary>
    public static readonly IReadOnlyList<string> InheritedRoots =
    [
        "profile.md", "pins.json", "rules", "roles", "responsibilities", "skills", "workflows", "theme",
        $"{BundleContract.InstallFolder}/{BundleContract.ManifestName}",
        .. BundleContract.Folders.Select(f => $"{BundleContract.InstallFolder}/{f}"),
    ];

    /// <summary>
    /// The point of the change that first gave <c>suite.md</c> the suite version <paramref name="version"/>. Null with
    /// <paramref name="never"/> true when the suite never had it; null with a <paramref name="reason"/> when the
    /// adapter couldn't say.
    /// </summary>
    public static string? FindVersion(RepositoryAdapter adapter, string suiteRoot, string version, out bool never, out string? reason)
    {
        never = false;
        reason = null;
        if (!SemanticVersion.TryParse(version, out var wanted))
        {
            never = true;
            return null;
        }

        var history = adapter.History(suiteRoot, SuiteContract.FileName);
        if (!history.Done)
        {
            reason = Why(history);
            return null;
        }

        string? found = null;
        foreach (var change in history.Value!)
        {
            if (!change.Paths.Contains(SuiteContract.FileName))
            {
                continue;
            }

            var read = adapter.Read(suiteRoot, [SuiteContract.FileName], change.Point);
            if (!read.Done)
            {
                reason = Why(read);
                return null;
            }

            if (!read.Value!.TryGetValue(SuiteContract.FileName, out var bytes))
            {
                continue;
            }

            var suite = SuiteDescription.Read(System.Text.Encoding.UTF8.GetString(bytes), []);
            if (suite is null || !SemanticVersion.TryParse(suite.Version, out var at))
            {
                continue;
            }

            var order = at!.CompareTo(wanted);
            if (order == 0)
            {
                found = change.Point;
            }
            else if (order < 0)
            {
                // Newest first, and a suite version only moves forward: nothing earlier can have it.
                break;
            }
        }

        never = found is null;
        return found;
    }

    /// <summary>What an app inherits from the suite at <paramref name="point"/>, or as accepted now when it is null.</summary>
    public static RepositoryOutcome<IReadOnlyDictionary<string, byte[]>> ReadInherited(RepositoryAdapter adapter, string suiteRoot, string? point) =>
        adapter.Read(suiteRoot, InheritedRoots, point);

    /// <summary>Writes files, by their paths, under <paramref name="folder"/>.</summary>
    public static void Write(IReadOnlyDictionary<string, byte[]> files, string folder)
    {
        foreach (var (path, bytes) in files)
        {
            var target = Path.GetFullPath(Path.Combine(folder, path));
            if (!target.StartsWith(Path.GetFullPath(folder) + Path.DirectorySeparatorChar, StringComparison.Ordinal))
            {
                throw new IOException($"{path} isn't a path inside the repository.");
            }

            // Every path was checked above to stay inside the folder, so this isn't traversal.
            Directory.CreateDirectory(Path.GetDirectoryName(target)!);
            File.WriteAllBytes(target, bytes); // nosemgrep
        }
    }

    /// <summary>A fresh, empty folder for scratch work, removed by <see cref="Remove"/>.</summary>
    public static string Scratch()
    {
        var folder = Path.Combine(Path.GetTempPath(), $"quorfee-{Guid.NewGuid():N}");
        Directory.CreateDirectory(folder);
        return folder;
    }

    /// <summary>Removes a folder, if it is there. Best effort.</summary>
    public static void Remove(string folder)
    {
        try
        {
            if (Directory.Exists(folder))
            {
                Directory.Delete(folder, recursive: true);
            }
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            // A scratch folder left behind is the operating system's to clear.
        }
    }

    /// <summary>Why an adapter call didn't do what was asked, in words.</summary>
    public static string Why<T>(RepositoryOutcome<T> outcome) =>
        outcome.Status == AdapterStatus.NeedsChoice ? string.Join(" ", outcome.Informers) : outcome.Reason ?? "it gave no reason.";
}

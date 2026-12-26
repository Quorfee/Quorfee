// SPDX-FileCopyrightText: 2026 David Billingham (Quorfee)
//
// SPDX-License-Identifier: MPL-2.0

using Quorfee.Core.Governance;
using Quorfee.Core.Profiles;
using Quorfee.Core.Repositories;
using Quorfee.Core.Suites;

namespace Quorfee.Core.Apps;

/// <summary>What <see cref="RepositoryCheck"/> found.</summary>
/// <param name="Kind"><c>suite</c> or <c>app</c>, or null when the folder is neither.</param>
public sealed record CheckReport(string? Kind, IReadOnlyList<SuiteProblem> Problems, IReadOnlyList<string> Notices)
{
    public bool IsValid => Kind is not null && Problems.Count == 0;

    /// <summary>The informers raised where an app contradicts what it inherits: a choice someone must make (M2-07.R3).</summary>
    public IReadOnlyList<SuiteInformer> Informers { get; init; } = [];
}

/// <summary>
/// The checks <c>quorfee check</c> runs on a suite or app repository for M2-07: every app against what it inherits
/// (M2-07.R3), and no secret or live data anywhere in it (M2-07.R5). The rules a suite sets come with M2-04, which
/// adds its checks here. Changes nothing.
/// </summary>
public static class RepositoryCheck
{
    /// <param name="root">The suite or app repository.</param>
    /// <param name="installed">
    /// The repository adapters installed where quorfee looks for them. The one the profile binds reads the suite's
    /// earlier versions, and names its own folders, which the scan leaves out.
    /// </param>
    public static CheckReport Check(string root, IReadOnlyList<InstalledAdapter>? installed = null)
    {
        root = Path.TrimEndingDirectorySeparator(Path.GetFullPath(root));
        var problems = new List<SuiteProblem>();
        var notices = new List<string>();
        string? kind;
        InstalledAdapter? adapter;
        if (File.Exists(Path.Combine(root, SuiteContract.FileName)))
        {
            kind = "suite";
            adapter = Bound(installed, Path.Combine(root, "profile.md"));
            // The folder is the repository the person running Quorfee chose, and the file name is fixed, so this isn't
            // traversal.
            SuiteDescription.Read(File.ReadAllText(Path.Combine(root, SuiteContract.FileName)), problems); // nosemgrep
            CheckProfile(root, problems, notices);
            var apps = Path.Combine(root, AppContract.AppsFolder);
            if (Directory.Exists(apps))
            {
                foreach (var app in Directory.EnumerateDirectories(apps).Order(StringComparer.Ordinal))
                {
                    var report = AppInheritance.CheckInSuite(root, Path.GetFileName(app), adapter?.Open());
                    problems.AddRange(report.Problems.Where(p => p.Code != "suite-unreadable"));
                    notices.AddRange(report.Notices);
                }
            }
        }
        else if (File.Exists(Path.Combine(root, AppContract.FileName)))
        {
            kind = "app";

            // A standalone app keeps the suite's binding in its inherited copy, and binds a repository adapter itself only
            // if the suite binds none.
            adapter = Bound(installed, Path.Combine(root, "profile.md")) ?? Bound(installed, Path.Combine(root, AppContract.InheritedFolder, "profile.md"));
            var report = AppInheritance.CheckStandalone(root);
            problems.AddRange(report.Problems);
            notices.AddRange(report.Notices);
        }
        else
        {
            problems.Add(new("not-a-repository", null, $"There is no {SuiteContract.FileName} or {AppContract.FileName} here, so this folder is neither a suite repository nor an app repository. Use quorfee init to make it a suite."));
            return new(null, problems, notices);
        }

        problems.AddRange(PurgesWaiting(root));
        var skipped = new List<string>();
        problems.AddRange(RepositoryScan.Scan(root, adapter?.Declaration.OwnFolders, skipped));
        if (skipped.Count > 0)
        {
            notices.Add($"No repository adapter is installed here to say which folders are its own, so these folders, whose names start with a dot, weren't scanned for secrets and live data: {string.Join(", ", skipped.Order(StringComparer.Ordinal))}.");
        }

        return new(kind, problems, notices) { Informers = InheritanceInformers.For(problems) };
    }

    // The suite's profile, against the profile contract (M2-02.R1). The placeholder, with no front matter, isn't a
    // profile yet, and status says so. A profile/1 profile is still read, and a notice says it can move to profile/2.
    private static void CheckProfile(string root, List<SuiteProblem> problems, List<string> notices)
    {
        var path = Path.Combine(root, PlaceholderProfileInterview.FileName);

        // As above: a fixed file name in the chosen repository.
        if (!File.Exists(path) || !FrontMatter.StartsWithFence(File.ReadAllText(path))) // nosemgrep
        {
            return;
        }

        var read = new List<string>();
        var profile = ProfileText.Read(File.ReadAllText(path), read); // nosemgrep
        if (profile is null)
        {
            problems.AddRange(read.Select(r => new SuiteProblem("profile-not-valid", PlaceholderProfileInterview.FileName, r)));
            return;
        }

        problems.AddRange(ProfileRules.Check(profile, root));
        if (profile.Format == Profile.Format1)
        {
            notices.Add(profile.IsSetUp
                ? $"The profile is {Profile.Format1}, which Quorfee still reads. Moving it to {Profile.Format2} records who owns the suite, so the profile can say who holds each gate."
                : $"The profile is {Profile.Format1}, which Quorfee still reads. The setup interview writes {Profile.Format2} when it runs.");
        }
    }

    /// <summary>
    /// The repository adapter an app repository binds, by its id: in its own profile, or, when the suite binds it, in its
    /// inherited copy's. Null when neither binds one.
    /// </summary>
    public static string? AppBinding(string appRoot)
    {
        foreach (var profile in new[] { Path.Combine(appRoot, "profile.md"), Path.Combine(appRoot, AppContract.InheritedFolder, "profile.md") })
        {
            // The folder is the repository the person running Quorfee chose, and the file names are fixed, so this
            // isn't traversal.
            if (File.Exists(profile) && ProfileBindings.Read(File.ReadAllText(profile)).TryGetValue(ProfileBindings.Repository, out var id)) // nosemgrep
            {
                return id;
            }
        }

        return null;
    }

    // Each approved purge not yet applied (M2-09.T2): until it is, what it purges is still there to read. A log that
    // doesn't verify is quorfee log's to report, so it is read here only for the purged steps it holds.
    private static IEnumerable<SuiteProblem> PurgesWaiting(string root)
    {
        if (!File.Exists(Path.Combine(root, GovernanceContract.LogPath)))
        {
            yield break;
        }

        var control = new ChangeControl(root);
        var log = control.Verify();
        foreach (var (_, path) in control.Records().Where(r => r.Kind == GovernanceContract.Change))
        {
            // The path is one Records() listed, directly in the repository's changes folder, so this isn't traversal.
            var change = Records.ReadChange(File.ReadAllText(Path.Combine(root, path)), path, []); // nosemgrep
            if (change is { Purge: not null, Status: "approved" } && !ChangeControl.Applied(log, change.Id))
            {
                yield return new("purge-not-applied", path, $"Change {change.Id} is a purge that has been approved but not applied, so what it purges is still there. Whoever has it applies it with quorfee purge --apply {change.Id}, giving it on standard input.");
            }
        }
    }

    // The installed repository adapter a profile binds; null when it binds none, or that one isn't installed.
    private static InstalledAdapter? Bound(IReadOnlyList<InstalledAdapter>? installed, string profile)
    {
        if (installed is null || !File.Exists(profile))
        {
            return null;
        }

        // The folder is the repository the person running Quorfee chose, and the file name is fixed, so this isn't
        // traversal.
        return ProfileBindings.Read(File.ReadAllText(profile)).TryGetValue(ProfileBindings.Repository, out var id) // nosemgrep
            ? installed.FirstOrDefault(a => a.Package.Id == id)
            : null;
    }
}

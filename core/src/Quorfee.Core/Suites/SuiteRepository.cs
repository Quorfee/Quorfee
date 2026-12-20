// SPDX-FileCopyrightText: 2026 David Billingham (Quorfee)
//
// SPDX-License-Identifier: MPL-2.0

using Quorfee.Core.Apps;
using Quorfee.Core.Bundles;

namespace Quorfee.Core.Suites;

/// <summary>What a step on a suite repository did.</summary>
public enum SuiteOutcome
{
    /// <summary>The step did what was asked.</summary>
    Done,

    /// <summary>There was nothing to change. Nothing was written.</summary>
    Unchanged,

    /// <summary>A status check found problems. Nothing was written.</summary>
    Problems,

    /// <summary>The step was refused before anything was written.</summary>
    Refused,

    /// <summary>The step failed part-way, and what it had done was put back.</summary>
    Failed,
}

/// <summary>The result of a step or a status check on a suite repository.</summary>
public sealed record SuiteReport(
    SuiteOutcome Outcome,
    SuiteDescription? Suite,
    BundleManifest? Bundle,
    bool BundleValid,
    bool CanRollBack,
    ProfileState? Profile,
    IReadOnlyList<SuiteProblem> Problems,
    IReadOnlyList<string> Notices)
{
    /// <summary>The suite's apps, inside it and standalone, sorted by id (M2-07.R4). Empty when it has none.</summary>
    public IReadOnlyList<SuiteApp> Apps { get; init; } = [];
}

/// <summary>One of a suite's apps, as <c>quorfee status</c> shows it.</summary>
/// <param name="Id">The app's id.</param>
/// <param name="Standalone">Whether it is a standalone app repository, listed in <c>suite.md</c>, rather than inside the suite.</param>
/// <param name="SuiteVersion">The suite version it is on; null when it can't be read here.</param>
/// <param name="Location">A standalone app's location, as <c>suite.md</c> lists it.</param>
public sealed record SuiteApp(string Id, bool Standalone, string? SuiteVersion, string? Location);

/// <summary>
/// Makes a folder a suite repository and reports on one (M1-02.R1, ADR 0009). Until the repository capability
/// lands (M2-07), the folder is the repository: nothing is provisioned through an adapter.
/// </summary>
public sealed class SuiteRepository
{
    /// <summary>The suite's folders that <see cref="Init"/> makes, when they aren't there yet (ADR 0009).</summary>
    public static readonly IReadOnlyList<string> Folders = ["rules", "roles", "responsibilities", "skills", "workflows", "theme", "changes", "decisions", "apps"];

    /// <summary>The notice for a profile that isn't set up.</summary>
    public const string ProfileNotSetUp = "The profile isn't set up yet. Run quorfee interview in a terminal to answer Quorfee's setup interview, which writes it.";

    public SuiteRepository(string root)
    {
        Root = Path.GetFullPath(root);
        Installer = new BundleInstaller(Root);
    }

    /// <summary>The repository's folder.</summary>
    public string Root { get; }

    /// <summary>The installer for the repository's bundle, under <c>.quorfee/</c>.</summary>
    public BundleInstaller Installer { get; }

    private string SuiteFile => Path.Combine(Root, SuiteContract.FileName);

    /// <summary>
    /// Makes the folder a suite repository: installs the release, writes <c>suite.md</c>, makes the suite's folders
    /// and starts the profile interview. Refused, writing nothing, if the folder is already a suite or the release,
    /// name or id isn't allowed. If a step fails part-way, everything this call made is removed again.
    /// </summary>
    public SuiteReport Init(string releaseDirectory, string name, string id, IProfileInterview interview)
    {
        var problems = new List<SuiteProblem>();
        if (!SuiteContract.IsName(name))
        {
            problems.Add(new("name-invalid", null, $"\"{name}\" can't be a suite's name: it must be one line of at most 200 characters, not only spaces."));
        }

        if (!SuiteContract.IsId(id))
        {
            problems.Add(new("id-invalid", null, $"\"{id}\" can't be a suite's id: it must be lower-case kebab case, such as my-suite, of at most {SuiteContract.IdMaxLength} characters."));
        }

        if (File.Exists(SuiteFile))
        {
            problems.Add(new("already-a-suite", SuiteContract.FileName, $"This folder already has a {SuiteContract.FileName}, so it is already a suite repository. Use quorfee status to see it."));
        }
        else if (Installer.IsInstalled)
        {
            problems.Add(new("already-installed", BundleContract.InstallFolder, "This folder already has a bundle installed. Use quorfee status to see it, or quorfee upgrade to change it."));
        }

        var release = BundleTree.CheckRelease(releaseDirectory);
        problems.AddRange(release.Problems.Select(p => new SuiteProblem(p.Code, p.Path is null ? releaseDirectory : Path.Combine(releaseDirectory, p.Path), $"The bundle release can't be installed: {p.Message}")));
        if (problems.Count > 0)
        {
            return Report(SuiteOutcome.Refused, null, problems, []);
        }

        var made = new List<string>();
        try
        {
            if (!Directory.Exists(Root))
            {
                Directory.CreateDirectory(Root);
                made.Add(Root);
            }

            var dotQuorfee = Path.Combine(Root, BundleContract.InstallFolder);
            var hadDotQuorfee = Directory.Exists(dotQuorfee);
            var install = Installer.Install(releaseDirectory);
            if (!install.Succeeded)
            {
                Undo(made);
                return Report(install.Outcome == BundleOutcome.Failed ? SuiteOutcome.Failed : SuiteOutcome.Refused, null, install.Problems.Select(SuiteProblem.From).ToList(), []);
            }

            made.AddRange(hadDotQuorfee
                ? [Path.Combine(dotQuorfee, BundleContract.ManifestName), .. BundleContract.Folders.Select(f => Path.Combine(dotQuorfee, f))]
                : [dotQuorfee]);

            var suite = new SuiteDescription(id, name, SuiteContract.FirstVersion);
            using (var file = new FileStream(SuiteFile, FileMode.CreateNew, FileAccess.Write))
            {
                made.Add(SuiteFile);
                file.Write(System.Text.Encoding.UTF8.GetBytes(suite.Render()));
            }

            foreach (var folder in Folders.Select(f => Path.Combine(Root, f)).Where(f => !Directory.Exists(f) && !File.Exists(f)))
            {
                Directory.CreateDirectory(folder);
                made.Add(folder);
            }

            var profile = Path.Combine(Root, PlaceholderProfileInterview.FileName);
            if (!File.Exists(profile))
            {
                made.Add(profile);
            }

            var started = interview.Start(Root);
            return Report(SuiteOutcome.Done, null, [], started.State == ProfileState.SetUp ? started.Notices : [.. started.Notices, ProfileNotSetUp]);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            Undo(made);
            return Report(SuiteOutcome.Failed, null, [new("step-failed", null, $"Making the suite repository failed part-way, and what was made was removed again: {e.Message}")], []);
        }
    }

    /// <summary>Reports on the repository and changes nothing.</summary>
    public SuiteReport Status()
    {
        var problems = new List<SuiteProblem>();
        if (!File.Exists(SuiteFile))
        {
            problems.Add(new("not-a-suite", SuiteContract.FileName, $"There is no {SuiteContract.FileName} here, so this folder isn't a suite repository. Use quorfee init to make it one."));
        }

        if (!Installer.IsInstalled)
        {
            problems.Add(new("not-installed", BundleContract.InstallFolder, "No bundle is installed here. Use quorfee init to install one."));
        }
        else
        {
            problems.AddRange(Installer.Check().Problems.Select(SuiteProblem.From));
        }

        var report = Report(SuiteOutcome.Done, null, problems, [], checkSuite: true);
        var notices = report.Profile switch
        {
            ProfileState.NotSetUp => [ProfileNotSetUp],
            ProfileState.Missing when File.Exists(SuiteFile) => ["There is no profile.md yet. Run quorfee interview in a terminal to answer Quorfee's setup interview, which writes it."],
            _ => Array.Empty<string>(),
        };
        return report with { Outcome = report.Problems.Count == 0 ? SuiteOutcome.Done : SuiteOutcome.Problems, Notices = [.. notices, .. report.Notices] };
    }

    /// <summary>
    /// A report on the repository as it now is, with the outcome, problems and notices given. With
    /// <paramref name="checkSuite"/>, a suite description that isn't valid adds its problems.
    /// </summary>
    public SuiteReport Report(SuiteOutcome outcome, BundleManifest? bundle, IReadOnlyList<SuiteProblem> problems, IReadOnlyList<string> notices, bool checkSuite = false)
    {
        var all = problems.ToList();
        SuiteDescription? suite = null;
        if (File.Exists(SuiteFile))
        {
            var suiteProblems = new List<SuiteProblem>();
            suite = SuiteDescription.Read(File.ReadAllText(SuiteFile), suiteProblems);
            if (checkSuite)
            {
                all.AddRange(suiteProblems);
            }
        }

        var (apps, appProblems, appNotices) = ReadApps();
        if (checkSuite)
        {
            all.AddRange(appProblems);
        }

        var check = Installer.IsInstalled ? Installer.Check() : null;
        var manifest = bundle ?? check?.Manifest ?? (Installer.IsInstalled ? BundleTree.ReadManifest(Installer.Root, []) : null);
        return new(
            outcome,
            suite,
            manifest,
            check?.IsValid ?? false,
            Installer.CanRollBack,
            Directory.Exists(Root) ? PlaceholderProfileInterview.StateOf(Root) : null,
            all,
            checkSuite ? [.. notices, .. appNotices] : notices)
        {
            Apps = apps,
        };
    }

    /// <summary>The notice for standalone apps, whose suite versions are read through the repository adapter.</summary>
    public const string StandaloneVersionsNotice =
        "The suite versions of standalone app repositories are read through the suite's repository adapter, which this version of quorfee doesn't reach yet (M2-07), so they aren't shown.";

    // The apps inside the suite, from apps/<id>/app.md, and the standalone ones suite.md lists, sorted by id.
    private (IReadOnlyList<SuiteApp> Apps, List<SuiteProblem> Problems, List<string> Notices) ReadApps()
    {
        var apps = new List<SuiteApp>();
        var problems = new List<SuiteProblem>();
        var notices = new List<string>();
        var folder = Path.Combine(Root, AppContract.AppsFolder);
        if (Directory.Exists(folder))
        {
            foreach (var appRoot in Directory.EnumerateDirectories(folder).Order(StringComparer.Ordinal))
            {
                var id = Path.GetFileName(appRoot);
                var file = Path.Combine(appRoot, AppContract.FileName);
                var path = $"{AppContract.AppsFolder}/{id}/{AppContract.FileName}";
                if (!File.Exists(file))
                {
                    problems.Add(new("app-missing", path, $"There is no {AppContract.FileName} in {AppContract.AppsFolder}/{id}/, so there is no telling which app it is."));
                    apps.Add(new(id, false, null, null));
                    continue;
                }

                var app = AppDescription.Read(File.ReadAllText(file), path, problems);
                apps.Add(new(id, false, app?.SuiteVersion, null));
            }
        }

        if (File.Exists(SuiteFile))
        {
            var listed = SuiteDescription.ReadApps(File.ReadAllText(SuiteFile), problems) ?? [];
            foreach (var app in listed)
            {
                if (apps.Any(a => a.Id == app.Id))
                {
                    problems.Add(new("apps-invalid", SuiteContract.FileName, $"{SuiteContract.FileName} lists {app.Id} as a standalone app, but it is also inside the suite, under {AppContract.AppsFolder}/."));
                    continue;
                }

                apps.Add(new(app.Id, true, null, app.Location));
            }

            if (listed.Count > 0)
            {
                notices.Add(StandaloneVersionsNotice);
            }
        }

        return ([.. apps.OrderBy(a => a.Id, StringComparer.Ordinal)], problems, notices);
    }

    // Removes what a failed step made, newest first. Best effort: what can't be removed is left, and a later
    // status check reports it.
    private static void Undo(List<string> made)
    {
        for (var i = made.Count - 1; i >= 0; i--)
        {
            try
            {
                if (Directory.Exists(made[i]))
                {
                    Directory.Delete(made[i], recursive: true);
                }
                else if (File.Exists(made[i]))
                {
                    File.Delete(made[i]);
                }
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            {
                // Left for status to report.
            }
        }
    }
}

// SPDX-FileCopyrightText: 2026 David Billingham (Quorfee)
//
// SPDX-License-Identifier: MPL-2.0

using Quorfee.Core.Apps;
using Quorfee.Core.Bundles;
using Quorfee.Core.Repositories;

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

    /// <summary>The repository adapter the profile binds, and whether it is installed; null when it binds none.</summary>
    public SuiteRepositoryAdapter? RepositoryAdapter { get; init; }
}

/// <summary>The repository adapter a suite's profile binds (M2-07.R1).</summary>
/// <param name="Id">The adapter's id, as the profile binds it.</param>
/// <param name="Name">Its name, when it is installed.</param>
/// <param name="Installed">Whether it is installed where quorfee looks for adapters.</param>
public sealed record SuiteRepositoryAdapter(string Id, string? Name, bool Installed);

/// <summary>One of a suite's apps, as <c>quorfee status</c> shows it.</summary>
/// <param name="Id">The app's id.</param>
/// <param name="Standalone">Whether it is a standalone app repository, listed in <c>suite.md</c>, rather than inside the suite.</param>
/// <param name="SuiteVersion">The suite version it is on; null when it can't be read here.</param>
/// <param name="Location">A standalone app's location, as <c>suite.md</c> lists it.</param>
public sealed record SuiteApp(string Id, bool Standalone, string? SuiteVersion, string? Location)
{
    /// <summary>
    /// For an app on an earlier suite version, what taking the suite's version would change, in plain English
    /// (M2-07.R4); null when it is on the suite's version, or that can't be read here.
    /// </summary>
    public string? Update { get; init; }
}

/// <summary>
/// Makes a folder a suite repository and reports on one (M1-02.R1, ADR 0009), provisioned through the repository
/// adapter the owner prefers or, with no preference, the free one on their own machine (M2-07.R2).
/// </summary>
public sealed class SuiteRepository
{
    /// <summary>The suite's folders that <see cref="Init"/> makes, when they aren't there yet (ADR 0009).</summary>
    public static readonly IReadOnlyList<string> Folders = ["rules", "roles", "responsibilities", "skills", "workflows", "theme", "changes", "decisions", "apps"];

    /// <summary>The notice for a profile that isn't set up.</summary>
    public const string ProfileNotSetUp = "The profile isn't set up yet. Run quorfee interview in a terminal to answer Quorfee's setup interview, which writes it.";

    /// <param name="root">The repository's folder.</param>
    /// <param name="installed">The repository adapters installed where quorfee looks for them, for reports.</param>
    public SuiteRepository(string root, IReadOnlyList<InstalledAdapter>? installed = null)
    {
        Root = Path.TrimEndingDirectorySeparator(Path.GetFullPath(root));
        Installer = new BundleInstaller(Root);
        Installed = installed ?? [];
    }

    /// <summary>The repository adapters installed where quorfee looks for them.</summary>
    public IReadOnlyList<InstalledAdapter> Installed { get; }

    /// <summary>The repository's folder.</summary>
    public string Root { get; }

    /// <summary>The installer for the repository's bundle, under <c>.quorfee/</c>.</summary>
    public BundleInstaller Installer { get; }

    private string SuiteFile => Path.Combine(Root, SuiteContract.FileName);

    private string ProfileFile => Path.Combine(Root, PlaceholderProfileInterview.FileName);

    /// <summary>The repository adapter the profile binds, by its id; null when it binds none.</summary>
    public string? BoundAdapter() =>
        File.Exists(ProfileFile) && ProfileBindings.Read(File.ReadAllText(ProfileFile)).TryGetValue(ProfileBindings.Repository, out var id) ? id : null;

    /// <summary>
    /// Exports the whole repository, history included, through its adapter, in the neutral history format, into
    /// <paramref name="to"/> (M2-07.R2). Changes nothing in the repository.
    /// </summary>
    public (SuiteOutcome Outcome, IReadOnlyList<SuiteProblem> Problems, IReadOnlyList<string> Notices) Export(InstalledAdapter adapter, string to)
    {
        var exported = adapter.Open().Export(Root, to);
        return exported.Status switch
        {
            AdapterStatus.Done => (SuiteOutcome.Done, [], [$"Exported {exported.Value.Changes} changes and {exported.Value.Proposals} proposals to {to}, in the neutral history format.", .. exported.Informers.Select(i => i.ToString())]),
            AdapterStatus.Failed => (SuiteOutcome.Failed, [new("export-failed", null, $"The repository adapter {adapter.Package.Id} couldn't export the repository: {exported.Reason}")], []),
            _ => (SuiteOutcome.Refused, [new("export-refused", null, exported.Status == AdapterStatus.NeedsChoice ? string.Join(" ", exported.Informers) : exported.Reason!)], []),
        };
    }

    // Every file in the folder, but those in the adapter's own folders, to be recorded as they are now.
    private List<RepositoryFileChange> FilesToRecord(RepositoryDeclaration declaration)
    {
        var own = declaration.OwnFolders.ToHashSet(StringComparer.Ordinal);
        return [.. Directory.EnumerateFiles(Root, "*", SearchOption.AllDirectories)
            .Select(f => Path.GetRelativePath(Root, f).Replace('\\', '/'))
            .Where(p => !own.Contains(p.Split('/')[0]))
            .Order(StringComparer.Ordinal)
            .Select(p => new RepositoryFileChange(p, File.ReadAllBytes(Path.Combine(Root, p))))];
    }

    /// <summary>
    /// Makes the folder a suite repository: installs the release, writes <c>suite.md</c>, makes the suite's folders
    /// and starts the profile interview. Refused, writing nothing, if the folder is already a suite or the release,
    /// name or id isn't allowed. If a step fails part-way, everything this call made is removed again.
    /// </summary>
    /// <remarks>
    /// With an <paramref name="adapter"/>, the suite repository is provisioned through it (M2-07.R2): its binding is
    /// written to the profile before the interview starts, and every file in the folder but the adapter's own is
    /// recorded as the first change, by <paramref name="by"/>. Without one, the folder is the repository.
    /// </remarks>
    public SuiteReport Init(string releaseDirectory, string name, string id, IProfileInterview interview, InstalledAdapter? adapter = null, RepositoryActor? by = null)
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

        if (adapter is not null && File.Exists(ProfileFile))
        {
            problems.Add(new("profile-exists", PlaceholderProfileInterview.FileName, $"This folder already has a {PlaceholderProfileInterview.FileName}, so the repository adapter can't be recorded in it. Move it aside, or make the suite in another folder."));
        }

        var release = BundleTree.CheckRelease(releaseDirectory);
        problems.AddRange(release.Problems.Select(p => new SuiteProblem(p.Code, p.Path is null ? releaseDirectory : Path.Combine(releaseDirectory, p.Path), $"The bundle release can't be installed: {p.Message}")));
        if (problems.Count > 0)
        {
            return Report(SuiteOutcome.Refused, null, problems, []);
        }

        var made = new List<string>();
        var before = Directory.Exists(Root) ? Directory.EnumerateFileSystemEntries(Root).ToHashSet(StringComparer.Ordinal) : null;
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

            if (!File.Exists(ProfileFile))
            {
                made.Add(ProfileFile);
            }

            if (adapter is not null)
            {
                // Provisioned before the profile is written (M2-07.R2): the binding goes in first, and the interview keeps it.
                File.WriteAllText(ProfileFile, ProfileBindings.RenderBindingsOnly(new Dictionary<string, string> { [ProfileBindings.Repository] = adapter.Package.Id }), new System.Text.UTF8Encoding(false));
            }

            var started = interview.Start(Root);
            var notices = started.State == ProfileState.SetUp ? started.Notices : [.. started.Notices, ProfileNotSetUp];
            if (adapter is null)
            {
                return Report(SuiteOutcome.Done, null, [], notices);
            }

            var recorded = adapter.Open().Record(Root, by ?? RepositoryActor.Person(Environment.UserName), "Make the suite repository.", FilesToRecord(adapter.Declaration));
            if (!recorded.Done)
            {
                Undo(made);
                UndoNew(before);
                var why = recorded.Status == AdapterStatus.NeedsChoice ? string.Join(" ", recorded.Informers) : recorded.Reason;
                return Report(SuiteOutcome.Failed, null, [new("repository-failed", null, $"The repository adapter {adapter.Package.Id} couldn't record the suite, so what was made was removed again: {why}")], []);
            }

            return Report(SuiteOutcome.Done, null, [], [.. notices, .. recorded.Informers.Select(i => i.ToString())]);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            Undo(made);
            UndoNew(before);
            return Report(SuiteOutcome.Failed, null, [new("step-failed", null, $"Making the suite repository failed part-way, and what was made was removed again: {e.Message}")], []);
        }
    }

    /// <summary>
    /// Starts the profile interview in a suite made earlier, as <c>quorfee interview</c> does, and records the profile
    /// it writes through the repository adapter the profile binds, by <paramref name="by"/>, as <c>quorfee init</c>
    /// records it (M2-01.T4). Refused, asking nothing, when the bound adapter isn't installed here, since the profile's
    /// history couldn't be kept. If the adapter can't record it, <c>profile.md</c> is put back as it was. With no
    /// adapter bound, the suite is a plain folder, and the profile is written as before, unless the owner chose one of
    /// the installed repository adapters in the interview: the suite repository is then provisioned through it, with
    /// every file but the adapter's own recorded as the first change, as <c>init</c> provisions it (M2-07.R2).
    /// </summary>
    public SuiteReport AnswerInterview(IProfileInterview interview, RepositoryActor by)
    {
        InstalledAdapter? adapter = null;
        var provisioned = false;
        if (BoundAdapter() is { } bound)
        {
            adapter = Installed.FirstOrDefault(a => a.Package.Id == bound);
            if (adapter is null)
            {
                return Report(SuiteOutcome.Refused, null, [new("adapter-not-installed", PlaceholderProfileInterview.FileName, $"The profile binds the repository adapter {bound}, which isn't installed here, so the profile's history couldn't be kept and the setup interview didn't run. Install it beside quorfee, or name its folder with --adapters.")], []);
            }
        }

        var before = File.Exists(ProfileFile) ? File.ReadAllBytes(ProfileFile) : null;
        var entries = Directory.EnumerateFileSystemEntries(Root).ToHashSet(StringComparer.Ordinal);
        var started = interview.Start(Root);
        if (started.State != ProfileState.SetUp)
        {
            return Report(SuiteOutcome.Unchanged, null, [], [.. started.Notices, ProfileNotSetUp]);
        }

        if (adapter is null && BoundAdapter() is { } chosen)
        {
            adapter = Installed.FirstOrDefault(a => a.Package.Id == chosen);
            provisioned = adapter is not null;
        }

        if (adapter is null)
        {
            return Report(SuiteOutcome.Done, null, [], started.Notices);
        }

        var recorded = provisioned
            ? adapter.Open().Record(Root, by, $"Keep the suite's history through {adapter.Package.Id}, as the owner chose in the setup interview.", FilesToRecord(adapter.Declaration))
            : adapter.Open().Record(Root, by, "Record the owner's answers to the setup interview in the profile.", [new RepositoryFileChange(PlaceholderProfileInterview.FileName, File.ReadAllBytes(ProfileFile))]);
        if (!recorded.Done)
        {
            // Whatever the adapter made in the folder on a failed provisioning, such as its own folder, goes too.
            if (provisioned)
            {
                entries.Add(ProfileFile);
                UndoNew(entries);
            }

            if (before is null)
            {
                File.Delete(ProfileFile);
            }
            else
            {
                File.WriteAllBytes(ProfileFile, before);
            }

            var why = recorded.Status == AdapterStatus.NeedsChoice ? string.Join(" ", recorded.Informers) : recorded.Reason;
            return Report(SuiteOutcome.Failed, null, [new("repository-failed", PlaceholderProfileInterview.FileName, $"The repository adapter {adapter.Package.Id} couldn't record the profile, so profile.md was put back as it was and your answers weren't saved: {why}")], []);
        }

        IReadOnlyList<string> made = provisioned ? [$"The suite repository's history is kept through {adapter.Package.Name} ({adapter.Package.Id}) from now on: everything in it was recorded as its first change. Moving to another later is a Change that moves the whole history."] : [];
        return Report(SuiteOutcome.Done, null, [], [.. started.Notices, .. made, .. recorded.Informers.Select(i => i.ToString())]);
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
            RepositoryAdapter = BoundAdapter() is { } bound
                ? new SuiteRepositoryAdapter(bound, Installed.FirstOrDefault(a => a.Package.Id == bound)?.Package.Name, Installed.Any(a => a.Package.Id == bound))
                : null,
        };
    }

    /// <summary>The notice for standalone apps when the suite's repository adapter, which reads their versions, can't be reached.</summary>
    public const string StandaloneVersionsNotice =
        "The suite versions of standalone app repositories are read through the suite's repository adapter, and none is installed here, so they aren't shown.";

    /// <summary>The repository adapter the profile binds, when it is installed; null otherwise.</summary>
    public InstalledAdapter? BoundInstalled() => BoundAdapter() is { } id ? Installed.FirstOrDefault(a => a.Package.Id == id) : null;

    /// <summary>
    /// The folder of a standalone app the suite lists. Until repositories are shared across machines (M4-09), a
    /// location is a folder on this machine, from the suite's folder.
    /// </summary>
    public string LocationOf(string location) => Path.GetFullPath(location, Root);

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
            var adapter = listed.Count > 0 ? BoundInstalled()?.Open() : null;
            foreach (var app in listed)
            {
                if (apps.Any(a => a.Id == app.Id))
                {
                    problems.Add(new("apps-invalid", SuiteContract.FileName, $"{SuiteContract.FileName} lists {app.Id} as a standalone app, but it is also inside the suite, under {AppContract.AppsFolder}/."));
                    continue;
                }

                apps.Add(new(app.Id, true, adapter is null ? null : StandaloneVersion(adapter, app, notices), app.Location));
            }

            if (listed.Count > 0 && adapter is null)
            {
                notices.Add(StandaloneVersionsNotice);
            }
        }

        return ([.. apps.Select(WithUpdate).OrderBy(a => a.Id, StringComparer.Ordinal)], problems, notices);
    }

    // An app on an earlier suite version, with what taking the suite's version would change.
    private SuiteApp WithUpdate(SuiteApp app)
    {
        var adapter = BoundInstalled();
        var suite = File.Exists(SuiteFile) ? SuiteDescription.Read(File.ReadAllText(SuiteFile), []) : null;
        if (adapter is null || suite is null || app.SuiteVersion is null
            || !Bundles.SemanticVersion.TryParse(app.SuiteVersion, out var on) || !Bundles.SemanticVersion.TryParse(suite.Version, out var at) || on!.CompareTo(at) >= 0)
        {
            return app;
        }

        return app with { Update = SuiteUpdates.Summarise(adapter.Open(), Root, app.SuiteVersion, suite.Version, out _)?.Describe() };
    }

    // A standalone app's suite version, from its app.md as recorded in its own repository, read through the suite's
    // repository adapter. Null, with a notice, when it can't be read.
    private string? StandaloneVersion(RepositoryAdapter adapter, StandaloneApp app, List<string> notices)
    {
        var folder = LocationOf(app.Location);
        if (!Directory.Exists(folder))
        {
            notices.Add($"The standalone app {app.Id} isn't at {app.Location}, so its suite version isn't known here.");
            return null;
        }

        var read = adapter.Read(folder, [AppContract.FileName]);
        var appProblems = new List<SuiteProblem>();
        var description = read.Done && read.Value!.TryGetValue(AppContract.FileName, out var bytes)
            ? AppDescription.Read(System.Text.Encoding.UTF8.GetString(bytes), $"{app.Location}/{AppContract.FileName}", appProblems)
            : null;
        if (description is null)
        {
            notices.Add($"The suite version of the standalone app {app.Id}, at {app.Location}, can't be read: {(read.Done ? appProblems.FirstOrDefault()?.Message ?? $"its repository has no {AppContract.FileName}." : SuiteHistory.Why(read))}");
            return null;
        }

        if (description.Id != app.Id)
        {
            notices.Add($"{SuiteContract.FileName} lists {app.Id} at {app.Location}, but the app there has the id {description.Id}.");
        }

        return description.SuiteVersion;
    }

    // Removes what a step left at the repository's root that wasn't there before it, such as an adapter's own store.
    private void UndoNew(HashSet<string>? before)
    {
        if (before is null || !Directory.Exists(Root))
        {
            return;
        }

        Undo([.. Directory.EnumerateFileSystemEntries(Root).Where(e => !before.Contains(e))]);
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

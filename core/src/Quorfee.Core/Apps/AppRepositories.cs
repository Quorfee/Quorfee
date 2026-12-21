// SPDX-FileCopyrightText: 2026 David Billingham (Quorfee)
//
// SPDX-License-Identifier: MPL-2.0

using System.Text;
using Quorfee.Core.Repositories;
using Quorfee.Core.Suites;

namespace Quorfee.Core.Apps;

/// <summary>An app that a step made or moved.</summary>
/// <param name="Location">The app's folder: inside the suite, or the standalone app repository.</param>
public sealed record AppMade(string Id, string Name, string SuiteVersion, bool Standalone, string Location);

/// <summary>What a step on an app did.</summary>
public sealed record AppStep(SuiteOutcome Outcome, AppMade? App, IReadOnlyList<SuiteProblem> Problems, IReadOnlyList<string> Notices)
{
    public static AppStep Refused(params SuiteProblem[] problems) => new(SuiteOutcome.Refused, null, problems, []);
}

/// <summary>
/// Makes an app, inside its suite or as a standalone app repository, and moves an app out of its suite with its
/// history (M2-07.R3), each recorded through the suite's repository adapter. An app has the same layout either way
/// (ADR 0009), so moving one out is a move, not a conversion.
/// </summary>
public static class AppRepositories
{
    /// <summary>The app's folders that making an app makes (ADR 0009, the app layout).</summary>
    public static readonly IReadOnlyList<string> Folders =
        ["requirements", "memory/decisions", "tests", "code", "rules", "roles", "responsibilities", "skills", "changes", "backlog"];

    /// <summary>The notice for an app made in a suite with no repository adapter.</summary>
    public const string NoHistoryNotice = "The suite has no repository adapter, so the app's history isn't kept.";

    /// <summary>
    /// Makes the app <paramref name="id"/> inside the suite, under <c>apps/&lt;id&gt;/</c>, on the suite's current version,
    /// and records it through the suite's repository adapter, by <paramref name="by"/>, who owns it.
    /// </summary>
    public static AppStep MakeInSuite(SuiteRepository suite, string name, string id, RepositoryActor by)
    {
        var problems = new List<SuiteProblem>();
        var description = ReadSuite(suite, problems);
        CheckNew(suite, name, id, problems);
        var adapter = AdapterFor(suite, required: false, problems);
        if (problems.Count > 0)
        {
            return new(SuiteOutcome.Refused, null, problems, []);
        }

        var appRoot = Path.Combine(suite.Root, AppContract.AppsFolder, id);
        var app = new AppDescription(id, name, by.Name, description!.Id, description.Version);
        try
        {
            MakeLayout(appRoot, app);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            SuiteHistory.Remove(appRoot);
            return new(SuiteOutcome.Failed, null, [new("step-failed", null, $"Making the app failed part-way, and what was made was removed again: {e.Message}")], []);
        }

        var made = new AppMade(id, name, description.Version, false, appRoot);
        if (adapter is null)
        {
            return new(SuiteOutcome.Done, made, [], [NoHistoryNotice]);
        }

        var files = FilesUnder(appRoot, [], $"{AppContract.AppsFolder}/{id}/");
        var recorded = adapter.Open().Record(suite.Root, by, $"Add the app {name}.", files);
        if (!recorded.Done)
        {
            SuiteHistory.Remove(appRoot);
            return new(SuiteOutcome.Failed, null, [new("repository-failed", null, $"The repository adapter {adapter.Package.Id} couldn't record the app, so what was made was removed again: {SuiteHistory.Why(recorded)}")], []);
        }

        return new(SuiteOutcome.Done, made, [], [.. recorded.Informers.Select(i => i.ToString())]);
    }

    /// <summary>
    /// Makes a standalone app repository at <paramref name="appRoot"/>, a new or empty folder, holding a pinned copy of
    /// what it inherits from the suite at its current version (contracts/app, the inherited copy), and lists it in
    /// the suite's <c>suite.md</c>. Both are recorded through the suite's repository adapter, which keeps the app's
    /// repository too. If either can't be recorded, the app's folder is removed and <c>suite.md</c> put back.
    /// </summary>
    public static AppStep MakeStandalone(SuiteRepository suite, string appRoot, string name, string id, RepositoryActor by)
    {
        appRoot = Path.TrimEndingDirectorySeparator(Path.GetFullPath(appRoot));
        var problems = new List<SuiteProblem>();
        var description = ReadSuite(suite, problems);
        CheckNew(suite, name, id, problems);
        CheckTarget(suite, appRoot, problems);
        var adapter = AdapterFor(suite, required: true, problems);
        if (problems.Count > 0)
        {
            return new(SuiteOutcome.Refused, null, problems, []);
        }

        var open = adapter!.Open();
        var inherited = ReadAtVersion(open, suite, description!.Version, problems);
        if (inherited is null)
        {
            return new(SuiteOutcome.Refused, null, problems, []);
        }

        var app = new AppDescription(id, name, by.Name, description.Id, description.Version);
        var existed = Directory.Exists(appRoot);
        try
        {
            MakeLayout(appRoot, app);
            WriteCopy(appRoot, description.Id, description.Version, Relative(appRoot, suite.Root), inherited);
            var recorded = open.Record(appRoot, by, $"Make the app repository for {name}, inheriting {description.Name} version {description.Version}.", FilesUnder(appRoot, adapter.Declaration.OwnFolders, ""));
            if (!recorded.Done)
            {
                Clear(appRoot, existed);
                return new(SuiteOutcome.Failed, null, [new("repository-failed", null, $"The repository adapter {adapter.Package.Id} couldn't record the app repository, so it was removed again: {SuiteHistory.Why(recorded)}")], []);
            }

            var location = Relative(suite.Root, appRoot);
            var listed = List(suite, open, by, id, location, $"List the standalone app {name}, at {location}.", [], problems);
            if (!listed)
            {
                Clear(appRoot, existed);
                return new(SuiteOutcome.Failed, null, problems, []);
            }

            return new(SuiteOutcome.Done, new AppMade(id, name, description.Version, true, appRoot), [], [.. recorded.Informers.Select(i => i.ToString())]);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            Clear(appRoot, existed);
            return new(SuiteOutcome.Failed, null, [new("step-failed", null, $"Making the app repository failed part-way, and what was made was removed again: {e.Message}")], []);
        }
    }

    /// <summary>
    /// Moves the app <paramref name="appId"/> out of the suite to <paramref name="to"/>, a new or empty folder, with its
    /// history (M2-07.R3): every recorded change to the app, by whom, when and why, built in its own repository
    /// through the suite's repository adapter, then a pinned copy of what it inherits at its suite version. The suite
    /// then records the app's folder removed and lists it as a standalone app. The app's recorded history stays in
    /// the suite's history too: nothing recorded is rewritten.
    /// </summary>
    public static AppStep MoveOut(SuiteRepository suite, string appId, string to, RepositoryActor by)
    {
        to = Path.GetFullPath(to);
        var problems = new List<SuiteProblem>();
        var description = ReadSuite(suite, problems);
        var folder = $"{AppContract.AppsFolder}/{appId}";
        var appRoot = Path.Combine(suite.Root, AppContract.AppsFolder, appId);
        AppDescription? app = null;
        if (!AppContract.IsId(appId) || !File.Exists(Path.Combine(appRoot, AppContract.FileName)))
        {
            problems.Add(new("app-missing", folder, $"There is no app {appId} inside this suite, under {folder}/."));
        }
        else
        {
            // The id was checked to be an app id, lower-case kebab case with no separator, and the file name is fixed, so
            // this isn't traversal.
            app = AppDescription.Read(File.ReadAllText(Path.Combine(appRoot, AppContract.FileName)), $"{folder}/{AppContract.FileName}", problems); // nosemgrep
        }

        CheckTarget(suite, to, problems);
        var adapter = AdapterFor(suite, required: true, problems);
        if (problems.Count > 0)
        {
            return new(SuiteOutcome.Refused, null, problems, []);
        }

        var open = adapter!.Open();
        var recordedFiles = open.Read(suite.Root, [folder]);
        if (!recordedFiles.Done)
        {
            return AppStep.Refused(new SuiteProblem("repository-failed", null, $"The repository adapter {adapter.Package.Id} couldn't read the app's recorded files: {SuiteHistory.Why(recordedFiles)}"));
        }

        var onDisk = FilesUnder(appRoot, [], $"{folder}/").ToDictionary(f => f.Path, f => f.Content!, StringComparer.Ordinal);
        if (!Same(recordedFiles.Value!, onDisk))
        {
            return AppStep.Refused(new SuiteProblem("app-not-recorded", folder, $"The app's files in {folder}/ aren't as last recorded. Record or undo those changes first, so that nothing moves out without its history."));
        }

        var inherited = ReadAtVersion(open, suite, app!.SuiteVersion, problems);
        if (inherited is null)
        {
            return new(SuiteOutcome.Refused, null, problems, []);
        }

        var existed = Directory.Exists(to);
        var export = SuiteHistory.Scratch();
        var kept = SuiteHistory.Scratch();
        try
        {
            var exported = open.Export(suite.Root, export);
            if (!exported.Done)
            {
                return new(SuiteOutcome.Failed, null, [new("repository-failed", null, $"The repository adapter {adapter.Package.Id} couldn't export the suite's history: {SuiteHistory.Why(exported)}")], []);
            }

            HistoryFilter.Keep(export, kept, $"{folder}/");
            Directory.CreateDirectory(to);
            var imported = open.Import(to, kept);
            if (!imported.Done)
            {
                Clear(to, existed);
                return new(SuiteOutcome.Failed, null, [new("repository-failed", null, $"The repository adapter {adapter.Package.Id} couldn't build the app's repository from its history, so it was removed again: {SuiteHistory.Why(imported)}")], []);
            }

            MakeFolders(to);
            var copy = WriteCopy(to, description!.Id, app.SuiteVersion, Relative(to, suite.Root), inherited);
            var pinned = open.Record(to, by, $"Pin {description!.Name} version {app.SuiteVersion}, which {app.Name} inherits, now that it stands alone.", copy);
            if (!pinned.Done)
            {
                Clear(to, existed);
                return new(SuiteOutcome.Failed, null, [new("repository-failed", null, $"The repository adapter {adapter.Package.Id} couldn't record the app's inherited copy, so its repository was removed again: {SuiteHistory.Why(pinned)}")], []);
            }

            var location = Relative(suite.Root, to);
            var removals = recordedFiles.Value!.Keys.Select(p => new RepositoryFileChange(p, null)).ToList();
            Directory.Delete(appRoot, recursive: true);
            if (!List(suite, open, by, appId, location, $"Move the app {app.Name} out to its own repository, at {location}, with its history.", removals, problems))
            {
                SuiteHistory.Write(onDisk, suite.Root);
                MakeFolders(appRoot);
                Clear(to, existed);
                return new(SuiteOutcome.Failed, null, problems, []);
            }

            return new(SuiteOutcome.Done, new AppMade(appId, app.Name, app.SuiteVersion, true, to), [], [$"Moved {imported.Value.Changes} recorded changes to {app.Name} into its own repository."]);
        }
        finally
        {
            SuiteHistory.Remove(export);
            SuiteHistory.Remove(kept);
        }
    }

    // The suite's description, which must be valid.
    private static SuiteDescription? ReadSuite(SuiteRepository suite, List<SuiteProblem> problems)
    {
        var file = Path.Combine(suite.Root, SuiteContract.FileName);
        var description = File.Exists(file) ? SuiteDescription.Read(File.ReadAllText(file), []) : null;
        if (description is null)
        {
            problems.Add(new("not-a-suite", SuiteContract.FileName, $"There is no readable {SuiteContract.FileName} here, so this folder isn't a suite repository, and an app needs one to inherit from."));
        }

        return description;
    }

    // A new app's name and id are allowed, and no app of the suite has the id yet (the app contract's rule 1).
    private static void CheckNew(SuiteRepository suite, string name, string id, List<SuiteProblem> problems)
    {
        if (!AppContract.IsLine(name))
        {
            problems.Add(new("name-invalid", null, $"\"{name}\" can't be an app's name: it must be one line of at most 200 characters."));
        }

        if (!AppContract.IsId(id))
        {
            problems.Add(new("id-invalid", null, $"\"{id}\" can't be an app's id: it must be lower-case kebab case, such as my-app, of at most 64 characters."));
            return;
        }

        var file = Path.Combine(suite.Root, SuiteContract.FileName);
        var listed = File.Exists(file) ? SuiteDescription.ReadApps(File.ReadAllText(file), []) ?? [] : [];
        if (Directory.Exists(Path.Combine(suite.Root, AppContract.AppsFolder, id)) || listed.Any(a => a.Id == id))
        {
            problems.Add(new("app-exists", null, $"The suite already has an app with the id {id}. An app's id is never shared, inside the suite or standalone."));
        }
    }

    // A standalone app's folder is new or empty, and outside the suite's.
    private static void CheckTarget(SuiteRepository suite, string folder, List<SuiteProblem> problems)
    {
        var root = suite.Root.TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
        if (folder == suite.Root || folder.StartsWith(root, StringComparison.Ordinal) || root.StartsWith(folder.TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar, StringComparison.Ordinal))
        {
            problems.Add(new("inside-the-suite", folder, $"{folder} is inside the suite's folder, or holds it. A standalone app repository is a folder of its own."));
        }
        else if (File.Exists(folder) || (Directory.Exists(folder) && Directory.EnumerateFileSystemEntries(folder).Any()))
        {
            problems.Add(new("not-empty", folder, $"{folder} isn't an empty folder. A standalone app repository starts in a new or empty one."));
        }
    }

    // The repository adapter the suite's profile binds, installed here. A standalone app needs it, to read the suite's
    // history; an app inside a suite needs it only when the suite binds one.
    internal static InstalledAdapter? AdapterFor(SuiteRepository suite, bool required, List<SuiteProblem> problems)
    {
        var bound = suite.BoundAdapter();
        var adapter = suite.BoundInstalled();
        if (bound is not null && adapter is null)
        {
            problems.Add(new("adapter-not-installed", "profile.md", $"The profile binds the repository adapter {bound}, which isn't installed here. Install it beside quorfee, or name its folder with --adapters."));
        }
        else if (bound is null && required)
        {
            problems.Add(new("no-repository-adapter", "profile.md", "The suite has no repository adapter. A standalone app holds a pinned copy of a suite version, read from the suite's history, and is kept through the same adapter, so the suite needs one: make it with quorfee init while an adapter is installed."));
        }

        return adapter;
    }

    // What an app inherits from the suite at a suite version, read through the adapter.
    private static IReadOnlyDictionary<string, byte[]>? ReadAtVersion(RepositoryAdapter adapter, SuiteRepository suite, string version, List<SuiteProblem> problems)
    {
        var point = SuiteHistory.FindVersion(adapter, suite.Root, version, out var never, out var reason);
        if (point is null)
        {
            problems.Add(never
                ? new("version-not-recorded", SuiteContract.FileName, $"Suite version {version} isn't in the suite's recorded history, so there is nothing to inherit from it yet. Record the suite first.")
                : new("repository-failed", null, $"The repository adapter {adapter.Id} couldn't read the suite's history: {reason}"));
            return null;
        }

        var inherited = SuiteHistory.ReadInherited(adapter, suite.Root, point);
        if (!inherited.Done)
        {
            problems.Add(new("repository-failed", null, $"The repository adapter {adapter.Id} couldn't read what the app inherits: {SuiteHistory.Why(inherited)}"));
            return null;
        }

        return inherited.Value;
    }

    private static void MakeLayout(string appRoot, AppDescription app)
    {
        Directory.CreateDirectory(appRoot);
        MakeFolders(appRoot);
        using var file = new FileStream(Path.Combine(appRoot, AppContract.FileName), FileMode.CreateNew, FileAccess.Write);
        file.Write(Encoding.UTF8.GetBytes(app.Render()));
    }

    private static void MakeFolders(string appRoot)
    {
        foreach (var folder in Folders)
        {
            Directory.CreateDirectory(Path.Combine(appRoot, folder));
        }
    }

    // Writes the inherited copy and its stamp under the app's root, and returns them as files to record.
    private static List<RepositoryFileChange> WriteCopy(string appRoot, string suite, string version, string source, IReadOnlyDictionary<string, byte[]> inherited)
    {
        var copy = Path.Combine(appRoot, AppContract.InheritedFolder);
        SuiteHistory.Write(inherited, copy);
        var stamp = InheritedStamp.Render(suite, version, AppContract.IsSource(source) ? source : null, inherited);
        File.WriteAllBytes(Path.Combine(copy, AppContract.StampName), stamp);
        return
        [
            .. inherited.Select(f => new RepositoryFileChange($"{AppContract.InheritedFolder}/{f.Key}", f.Value)),
            new RepositoryFileChange($"{AppContract.InheritedFolder}/{AppContract.StampName}", stamp),
        ];
    }

    // Lists a standalone app in suite.md, and records that with any other file changes. Puts suite.md back if it
    // can't be recorded.
    private static bool List(SuiteRepository suite, RepositoryAdapter adapter, RepositoryActor by, string id, string location, string why, List<RepositoryFileChange> also, List<SuiteProblem> problems)
    {
        var file = Path.Combine(suite.Root, SuiteContract.FileName);
        var before = File.ReadAllBytes(file);
        var text = Encoding.UTF8.GetString(before);
        var apps = (SuiteDescription.ReadApps(text, []) ?? []).Where(a => a.Id != id).Append(new StandaloneApp(id, location)).ToList();
        var after = Encoding.UTF8.GetBytes(SuiteDescription.WithApps(text, apps));
        File.WriteAllBytes(file, after);
        var recorded = adapter.Record(suite.Root, by, why, [.. also, new RepositoryFileChange(SuiteContract.FileName, after)]);
        if (!recorded.Done)
        {
            File.WriteAllBytes(file, before);
            problems.Add(new("repository-failed", null, $"The repository adapter {adapter.Id} couldn't record the change to the suite, so it was put back: {SuiteHistory.Why(recorded)}"));
            return false;
        }

        return true;
    }

    // Every file under a folder but the adapter's own folders, as files to record, at their paths with the prefix.
    internal static List<RepositoryFileChange> FilesUnder(string folder, IReadOnlyCollection<string> own, string prefix) =>
        [.. Directory.EnumerateFiles(folder, "*", SearchOption.AllDirectories)
            .Select(f => Path.GetRelativePath(folder, f).Replace('\\', '/'))
            .Where(p => !own.Contains(p.Split('/')[0]))
            .Order(StringComparer.Ordinal)
            .Select(p => new RepositoryFileChange(prefix + p, File.ReadAllBytes(Path.Combine(folder, p))))];

    internal static bool Same(IReadOnlyDictionary<string, byte[]> a, IReadOnlyDictionary<string, byte[]> b) =>
        a.Count == b.Count && a.All(f => b.TryGetValue(f.Key, out var other) && f.Value.AsSpan().SequenceEqual(other));

    // A path from one folder to another, with forward slashes, as a location or a stamp's source.
    internal static string Relative(string from, string to) => Path.GetRelativePath(from, to).Replace('\\', '/');

    // Removes what a step made in a folder: the folder itself if the step made it, otherwise everything in it.
    internal static void Clear(string folder, bool existed)
    {
        if (!existed)
        {
            SuiteHistory.Remove(folder);
            return;
        }

        foreach (var entry in Directory.Exists(folder) ? Directory.EnumerateFileSystemEntries(folder).ToList() : [])
        {
            if (Directory.Exists(entry))
            {
                SuiteHistory.Remove(entry);
            }
            else
            {
                File.Delete(entry);
            }
        }
    }
}

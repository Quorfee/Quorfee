// SPDX-FileCopyrightText: 2026 David Billingham (Quorfee)
//
// SPDX-License-Identifier: MPL-2.0

using Quorfee.Core.Bundles;
using Quorfee.Core.Repositories;
using Quorfee.Core.Suites;

namespace Quorfee.Core.Apps;

/// <summary>The result of checking an app against what it inherits.</summary>
/// <param name="App">The app's description, when it could be read.</param>
/// <param name="Standalone">Whether the app is a standalone app repository, with its own inherited copy.</param>
/// <param name="Stamp">A standalone app's inherited copy's stamp, when it could be read.</param>
public sealed record AppReport(AppDescription? App, bool Standalone, InheritedStamp? Stamp, IReadOnlyList<SuiteProblem> Problems, IReadOnlyList<string> Notices)
{
    public bool IsValid => Problems.Count == 0;
}

/// <summary>
/// Checks an app against what it inherits (contracts/app, M2-07.R3): its description, a standalone app's pinned copy
/// and stamp, and that inheritance goes one way. A standalone app is checked against its copy alone, so nothing needs
/// the suite to be reachable. Changes nothing.
/// </summary>
public static partial class AppInheritance
{
    /// <summary>
    /// The notice for an app inside a suite that is on an earlier suite version than the suite's own, when the suite's
    /// files at that version can't be read: {3} says why.
    /// </summary>
    public const string EarlierVersionNotice =
        "{0} is on suite version {1}, and the suite is at {2}. Checking it against the suite's files as they were at {1} needs them read from the repository's history, through the repository adapter, and {3} So whether it adds to them without overriding them wasn't checked.";

    /// <summary>The reason for <see cref="EarlierVersionNotice"/> when the suite has no repository adapter that can be reached.</summary>
    public const string NoAdapterReason = "the suite has no repository adapter installed here.";

    /// <summary>Checks the standalone app repository at <paramref name="appRoot"/> against its inherited copy.</summary>
    public static AppReport CheckStandalone(string appRoot)
    {
        appRoot = Path.TrimEndingDirectorySeparator(Path.GetFullPath(appRoot));
        var problems = new List<SuiteProblem>();
        var app = ReadApp(appRoot, AppContract.FileName, problems);
        var copy = Path.Combine(appRoot, AppContract.InheritedFolder);
        var stampFile = Path.Combine(copy, AppContract.StampName);
        if (!File.Exists(stampFile))
        {
            problems.Add(new("copy-missing", $"{AppContract.InheritedFolder}/{AppContract.StampName}", "There is no inherited copy here, so this isn't a standalone app repository. An app inside a suite is checked from the suite."));
            return new(app, true, null, problems, []);
        }

        // The folder is the repository the person running Quorfee chose, and the file name is fixed, so this isn't
        // traversal.
        var stamp = InheritedStamp.Read(File.ReadAllBytes(stampFile), problems); // nosemgrep
        if (stamp is null)
        {
            return new(app, true, null, problems, []);
        }

        stamp.CheckCopy(copy, problems);
        if (app is not null && app.Suite != stamp.Suite)
        {
            problems.Add(new("suite-mismatch", AppContract.FileName, $"{AppContract.FileName} says the app inherits from {app.Suite}, but its inherited copy is of {stamp.Suite}."));
        }

        if (app is not null && app.SuiteVersion != stamp.SuiteVersion)
        {
            problems.Add(new("version-mismatch", AppContract.FileName, $"{AppContract.FileName} says the app is on suite version {app.SuiteVersion}, but its inherited copy is of version {stamp.SuiteVersion}. Both move together, through a Change in the app."));
        }

        CheckOneWay(appRoot, copy, "", problems);
        return new(app, true, stamp, problems, []);
    }

    /// <summary>
    /// Checks the app with id <paramref name="appId"/> inside the suite at <paramref name="suiteRoot"/>, under
    /// <c>apps/&lt;id&gt;/</c>, against the suite's own files: as they are now, or, for an app on an earlier suite
    /// version, as they were at that version, read through the suite's repository <paramref name="adapter"/>.
    /// </summary>
    public static AppReport CheckInSuite(string suiteRoot, string appId, RepositoryAdapter? adapter = null)
    {
        suiteRoot = Path.GetFullPath(suiteRoot);
        var folder = $"{AppContract.AppsFolder}/{appId}";
        var appRoot = Path.Combine(suiteRoot, AppContract.AppsFolder, appId);
        var problems = new List<SuiteProblem>();
        var notices = new List<string>();
        var app = ReadApp(appRoot, $"{folder}/{AppContract.FileName}", problems);
        if (app is null)
        {
            return new(null, false, null, problems, notices);
        }

        if (app.Id != appId)
        {
            problems.Add(new("id-mismatch", $"{folder}/{AppContract.FileName}", $"The app in {folder}/ has the id {app.Id}. An app's folder is named after its id."));
        }

        if (Directory.Exists(Path.Combine(appRoot, AppContract.InheritedFolder)))
        {
            problems.Add(new("copy-inside-suite", $"{folder}/{AppContract.InheritedFolder}", $"The app in {folder}/ has an inherited copy, but an app inside its suite reads the suite's own files and keeps no copy."));
        }

        var suiteProblems = new List<SuiteProblem>();
        var suiteFile = Path.Combine(suiteRoot, SuiteContract.FileName);
        // The folder is the repository the person running Quorfee chose, and the file name is fixed, so this isn't
        // traversal.
        var suite = File.Exists(suiteFile) ? SuiteDescription.Read(File.ReadAllText(suiteFile), suiteProblems) : null; // nosemgrep
        if (suite is null)
        {
            problems.Add(new("suite-unreadable", SuiteContract.FileName, $"The suite's {SuiteContract.FileName} can't be read, so the app in {folder}/ can't be checked against it."));
            return new(app, false, null, problems, notices);
        }

        if (app.Suite != suite.Id)
        {
            problems.Add(new("suite-mismatch", $"{folder}/{AppContract.FileName}", $"The app in {folder}/ says it inherits from {app.Suite}, but it is inside {suite.Id}."));
            return new(app, false, null, problems, notices);
        }

        SemanticVersion.TryParse(app.SuiteVersion, out var appVersion);
        SemanticVersion.TryParse(suite.Version, out var suiteVersion);
        var order = appVersion!.CompareTo(suiteVersion);
        if (order > 0)
        {
            problems.Add(new("version-ahead", $"{folder}/{AppContract.FileName}", $"The app in {folder}/ says it is on suite version {app.SuiteVersion}, but the suite is only at {suite.Version}."));
        }
        else if (order < 0)
        {
            CheckAtEarlierVersion(suiteRoot, appRoot, folder, app, suite, adapter, problems, notices);
        }
        else
        {
            CheckOneWay(appRoot, suiteRoot, $"{folder}/", problems);
        }

        return new(app, false, null, problems, notices);
    }

    // Reads the suite's inherited files at the app's suite version from the repository's history, and checks the app
    // against them. A version the suite never had is a problem (the app contract's rule 3); history that can't be read
    // is a notice, since the app may still be right.
    private static void CheckAtEarlierVersion(string suiteRoot, string appRoot, string folder, AppDescription app, SuiteDescription suite, RepositoryAdapter? adapter, List<SuiteProblem> problems, List<string> notices)
    {
        string Notice(string reason) => string.Format(System.Globalization.CultureInfo.InvariantCulture, EarlierVersionNotice, app.Name, app.SuiteVersion, suite.Version, reason);
        if (adapter is null)
        {
            notices.Add(Notice(NoAdapterReason));
            return;
        }

        var point = SuiteHistory.FindVersion(adapter, suiteRoot, app.SuiteVersion, out var never, out var reason);
        if (point is null)
        {
            if (never)
            {
                problems.Add(new("version-unknown", $"{folder}/{AppContract.FileName}", $"The app in {folder}/ says it is on suite version {app.SuiteVersion}, but the suite's history never had that version."));
            }
            else
            {
                notices.Add(Notice($"the repository adapter {adapter.Id} couldn't read it: {reason}"));
            }

            return;
        }

        var inherited = SuiteHistory.ReadInherited(adapter, suiteRoot, point);
        if (!inherited.Done)
        {
            notices.Add(Notice($"the repository adapter {adapter.Id} couldn't read it: {SuiteHistory.Why(inherited)}"));
            return;
        }

        var scratch = SuiteHistory.Scratch();
        try
        {
            SuiteHistory.Write(inherited.Value!, scratch);
            CheckOneWay(appRoot, scratch, $"{folder}/", problems);
        }
        finally
        {
            SuiteHistory.Remove(scratch);
        }
    }

    private static AppDescription? ReadApp(string appRoot, string path, List<SuiteProblem> problems)
    {
        var file = Path.Combine(appRoot, AppContract.FileName);
        if (!File.Exists(file))
        {
            problems.Add(new("app-missing", path, $"There is no {AppContract.FileName} at {path}, so there is no telling which app this is."));
            return null;
        }

        return AppDescription.Read(File.ReadAllText(file), path, problems);
    }

    /// <summary>
    /// The problems an app at <paramref name="appRoot"/> would have against inherited files at
    /// <paramref name="inheritedRoot"/>: each app file that overrides one of them, and each binding it changes. Paths in
    /// the problems start with <paramref name="prefix"/>.
    /// </summary>
    public static IReadOnlyList<SuiteProblem> Overrides(string appRoot, string inheritedRoot, string prefix)
    {
        var problems = new List<SuiteProblem>();
        CheckOneWay(appRoot, inheritedRoot, prefix, problems);
        return problems;
    }

    // Inheritance is one way (the app contract's rules 2 and 3): an app file with the same id as an inherited one, of
    // the same kind, or an app binding a capability the inherited profile already binds, fails. The inherited files
    // are the suite's own (or the copy's) and the bundle the suite installed, under .quorfee/.
    private static void CheckOneWay(string appRoot, string inheritedRoot, string prefix, List<SuiteProblem> problems)
    {
        foreach (var kind in AppContract.AddedKinds)
        {
            var inherited = Ids(Path.Combine(inheritedRoot, kind))
                .Concat(Ids(Path.Combine(inheritedRoot, BundleContract.InstallFolder, kind)))
                .Select(i => i.Id)
                .ToHashSet(StringComparer.Ordinal);
            foreach (var (id, file) in Ids(Path.Combine(appRoot, kind)))
            {
                if (inherited.Contains(id))
                {
                    var path = $"{prefix}{kind}/{Path.GetRelativePath(Path.Combine(appRoot, kind), file).Replace('\\', '/')}";
                    problems.Add(new("overrides-inherited", path, $"{path} has the id {id}, which the app already inherits from its suite. An app adds to what it inherits and never replaces it: drop this file, give what it adds a new id, or propose the change to the suite through a suite-level Change."));
                }
            }
        }

        var inheritedBindings = Bindings(Path.Combine(inheritedRoot, "profile.md"));
        foreach (var capability in Bindings(Path.Combine(appRoot, "profile.md")).Keys.Where(inheritedBindings.ContainsKey).Order(StringComparer.Ordinal))
        {
            problems.Add(new("overrides-binding", $"{prefix}profile.md", $"The app binds the {capability} capability, which it already inherits bound to {inheritedBindings[capability]}. An inherited binding is never changed in the app: drop it, or propose the change to the suite through a suite-level Change."));
        }
    }

    // Each Markdown file's id under a folder: its front matter's id where it gives one, otherwise its file name. A
    // README is for people and has no id.
    private static IEnumerable<(string Id, string File)> Ids(string folder)
    {
        if (!Directory.Exists(folder))
        {
            yield break;
        }

        foreach (var file in Directory.EnumerateFiles(folder, "*.md", SearchOption.AllDirectories).Order(StringComparer.Ordinal))
        {
            if (string.Equals(Path.GetFileName(file), "README.md", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            var text = File.ReadAllText(file);
            var fields = FrontMatter.StartsWithFence(text) ? FrontMatter.ReadFields(text, out _) : null;
            var id = fields is not null && fields.TryGetValue("id", out var value) && value.Text is { Length: > 0 } given
                ? given
                : Path.GetFileNameWithoutExtension(file);
            yield return (id, file);
        }
    }

    // A profile's capability bindings (contracts/profile). None when there is no profile, or it binds nothing.
    private static IReadOnlyDictionary<string, string> Bindings(string profile) =>
        File.Exists(profile) ? ProfileBindings.Read(File.ReadAllText(profile)) : new Dictionary<string, string>();
}

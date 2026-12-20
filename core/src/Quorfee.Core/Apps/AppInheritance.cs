// SPDX-FileCopyrightText: 2026 David Billingham (Quorfee)
//
// SPDX-License-Identifier: MPL-2.0

using System.Text.RegularExpressions;
using Quorfee.Core.Bundles;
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
    /// <summary>The notice for an app inside a suite that is on an earlier suite version than the suite's own.</summary>
    public const string EarlierVersionNotice =
        "{0} is on suite version {1}, and the suite is at {2}. Checking it against the suite's files as they were at {1} needs them read from the repository's history, through the repository adapter (M2-07), so whether it adds to them without overriding them wasn't checked.";

    /// <summary>Checks the standalone app repository at <paramref name="appRoot"/> against its inherited copy.</summary>
    public static AppReport CheckStandalone(string appRoot)
    {
        appRoot = Path.GetFullPath(appRoot);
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
    /// <c>apps/&lt;id&gt;/</c>, against the suite's own files.
    /// </summary>
    public static AppReport CheckInSuite(string suiteRoot, string appId)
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
            notices.Add(string.Format(System.Globalization.CultureInfo.InvariantCulture, EarlierVersionNotice, app.Name, app.SuiteVersion, suite.Version));
        }
        else
        {
            CheckOneWay(appRoot, suiteRoot, $"{folder}/", problems);
        }

        return new(app, false, null, problems, notices);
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

    // A profile's capability bindings: the indented "capability: adapter" lines under its front matter's "adapters:"
    // (contracts/profile). None when there is no profile, or it binds nothing.
    private static Dictionary<string, string> Bindings(string profile)
    {
        var bindings = new Dictionary<string, string>(StringComparer.Ordinal);
        if (!File.Exists(profile))
        {
            return bindings;
        }

        var lines = File.ReadAllText(profile).Replace("\r\n", "\n", StringComparison.Ordinal).Split('\n');
        if (lines.Length == 0 || lines[0] != "---")
        {
            return bindings;
        }

        var inAdapters = false;
        for (var n = 1; n < lines.Length && lines[n] != "---"; n++)
        {
            if (!lines[n].StartsWith(' '))
            {
                inAdapters = lines[n].TrimEnd() == "adapters:";
                continue;
            }

            var binding = Binding().Match(lines[n]);
            if (inAdapters && binding.Success)
            {
                bindings[binding.Groups[1].Value] = binding.Groups[2].Value.Trim().Trim('"', '\'');
            }
        }

        return bindings;
    }

    [GeneratedRegex("^ +([a-z][a-z0-9-]*): *(\\S.*)$", RegexOptions.CultureInvariant)]
    private static partial Regex Binding();
}

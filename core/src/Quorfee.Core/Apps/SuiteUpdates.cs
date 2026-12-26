// SPDX-FileCopyrightText: 2026 David Billingham (Quorfee)
//
// SPDX-License-Identifier: MPL-2.0

using System.Text;
using System.Text.RegularExpressions;
using Quorfee.Core.Bundles;
using Quorfee.Core.Governance;
using Quorfee.Core.Repositories;
using Quorfee.Core.Suites;

namespace Quorfee.Core.Apps;

/// <summary>What taking a newer suite version would change in what an app inherits.</summary>
/// <param name="From">The suite version the app is on.</param>
/// <param name="To">The suite version it would take.</param>
public sealed record UpdateSummary(string From, string To, IReadOnlyList<string> Added, IReadOnlyList<string> Changed, IReadOnlyList<string> Removed)
{
    /// <summary>The summary in plain English (M2-07.R4).</summary>
    public string Describe()
    {
        var clauses = new List<string>();
        foreach (var (verb, paths) in new[] { ("add", Added), ("change", Changed), ("remove", Removed) })
        {
            var things = Things(paths, verb);
            if (things.Count > 0)
            {
                clauses.Add($"{verb} {Join(things)}");
            }
        }

        return clauses.Count == 0
            ? $"Taking suite version {To} changes nothing the app inherits."
            : $"Taking suite version {To} would {Join(clauses)}.";
    }

    // The kinds of thing an app inherits, by folder, as people say them.
    private static readonly (string Folder, string One, string Many)[] Kinds =
    [
        ("rules", "rule", "rules"), ("roles", "role", "roles"), ("responsibilities", "responsibility", "responsibilities"),
        ("skills", "skill", "skills"), ("workflows", "workflow", "workflows"), ("theme", "theme file", "theme files"),
    ];

    private static List<string> Things(IReadOnlyList<string> paths, string verb)
    {
        var things = new List<string>();
        if (paths.Contains("profile.md"))
        {
            things.Add("the profile");
        }

        if (paths.Contains("pins.json"))
        {
            things.Add("the pins");
        }

        foreach (var (folder, one, many) in Kinds)
        {
            var names = paths.Where(p => p.StartsWith(folder + "/", StringComparison.Ordinal)).Select(p => Path.GetFileNameWithoutExtension(p)).ToList();
            if (names.Count > 0)
            {
                var shown = names.Count > 5 ? $"{string.Join(", ", names.Take(5))} and {names.Count - 5} more" : string.Join(", ", names);
                things.Add($"{names.Count} {(names.Count == 1 ? one : many)} ({shown})");
            }
        }

        var bundle = paths.Count(p => p.StartsWith(BundleContract.InstallFolder + "/", StringComparison.Ordinal));
        if (bundle > 0)
        {
            things.Add($"{bundle} {(bundle == 1 ? "file" : "files")} of the installed bundle");
        }

        return things;
    }

    private static string Join(List<string> items) => items.Count switch
    {
        1 => items[0],
        2 => $"{items[0]} and {items[1]}",
        _ => $"{string.Join(", ", items.Take(items.Count - 1))} and {items[^1]}",
    };
}

/// <summary>One offer of a new suite version to an app: the Change proposed in it.</summary>
public sealed record UpdateOffer(string App, string SuiteVersion, string Change, string Path);

/// <summary>What offering a new suite version to the suite's apps did.</summary>
public sealed record OfferReport(SuiteOutcome Outcome, IReadOnlyList<UpdateOffer> Offers, IReadOnlyList<SuiteProblem> Problems, IReadOnlyList<string> Notices);

/// <summary>
/// Offers a new suite version to each of the suite's apps as a Change through the app's own gate, and applies one the
/// gate approved (M2-07.R4). Until M3-10 lands, the gate is the owner's approval, recorded in the app's Change record.
/// </summary>
public static partial class SuiteUpdates
{
    /// <summary>The responsibility whose holder approves an app's Change, from the bundle's catalogue.</summary>
    public const string Gate = "approve-app-change";

    /// <summary>
    /// What taking suite version <paramref name="to"/> would change for an app on <paramref name="from"/>, read from the
    /// suite's history through its adapter. Null, with the <paramref name="reason"/>, when either can't be read.
    /// </summary>
    public static UpdateSummary? Summarise(RepositoryAdapter adapter, string suiteRoot, string from, string to, out string? reason)
    {
        var before = ReadAt(adapter, suiteRoot, from, out reason);
        var after = before is null ? null : ReadAt(adapter, suiteRoot, to, out reason);
        if (before is null || after is null)
        {
            return null;
        }

        return new(
            from,
            to,
            [.. after.Keys.Where(p => !before.ContainsKey(p)).Order(StringComparer.Ordinal)],
            [.. after.Keys.Where(p => before.TryGetValue(p, out var old) && !old.AsSpan().SequenceEqual(after[p])).Order(StringComparer.Ordinal)],
            [.. before.Keys.Where(p => !after.ContainsKey(p)).Order(StringComparer.Ordinal)]);
    }

    /// <summary>
    /// Proposes, in each app that is on an earlier version than the suite's, a Change to take the suite's version,
    /// gated by <see cref="Gate"/>, and records it through the repository adapter: the suite's for an app inside it,
    /// and the app's own, which is the same adapter, for a standalone app. An app already offered that version is
    /// left as it is.
    /// </summary>
    public static OfferReport Offer(SuiteRepository suite, RepositoryActor by, Func<DateTimeOffset>? clock = null)
    {
        var problems = new List<SuiteProblem>();
        var notices = new List<string>();
        var offers = new List<UpdateOffer>();
        var file = Path.Combine(suite.Root, SuiteContract.FileName);
        var description = File.Exists(file) ? SuiteDescription.Read(File.ReadAllText(file), []) : null;
        if (description is null)
        {
            return new(SuiteOutcome.Refused, [], [new("not-a-suite", SuiteContract.FileName, $"There is no readable {SuiteContract.FileName} here, so there is no suite version to offer.")], []);
        }

        var installed = suite.BoundInstalled();
        if (suite.BoundAdapter() is { } bound && installed is null)
        {
            return new(SuiteOutcome.Refused, [], [new("adapter-not-installed", "profile.md", $"The profile binds the repository adapter {bound}, which isn't installed here. Install it beside quorfee, or name its folder with --adapters.")], []);
        }

        var adapter = installed?.Open();
        if (adapter is not null && SuiteHistory.FindVersion(adapter, suite.Root, description.Version, out _, out _) is null)
        {
            return new(SuiteOutcome.Refused, [], [new("version-not-recorded", SuiteContract.FileName, $"Suite version {description.Version} isn't in the suite's recorded history, so it can't be offered yet. Record the suite first.")], []);
        }

        var status = suite.Status();
        foreach (var app in status.Apps)
        {
            if (app.SuiteVersion is null || !SemanticVersion.TryParse(app.SuiteVersion, out var on) || !SemanticVersion.TryParse(description.Version, out var at) || on!.CompareTo(at) >= 0)
            {
                continue;
            }

            var appRoot = app.Standalone ? suite.LocationOf(app.Location!) : Path.Combine(suite.Root, AppContract.AppsFolder, app.Id);
            var control = StepRecorders.Control(appRoot, suite.Installed, out var refusal, clock);
            if (control is null)
            {
                problems.Add(refusal! with { Message = $"{app.Id}: {refusal.Message}" });
                continue;
            }

            var title = Title(description.Version, description.Id);
            if (OpenOffer(control, title) is { } existing)
            {
                notices.Add($"{app.Id} was already offered suite version {description.Version}, as Change {existing}.");
                continue;
            }

            var summary = adapter is null ? null : Summarise(adapter, suite.Root, app.SuiteVersion, description.Version, out _);
            var said = summary?.Describe() ?? $"What taking suite version {description.Version} would change can't be read without the suite's repository adapter.";
            var affects = app.Standalone ? new[] { AppContract.FileName, $"{AppContract.InheritedFolder}/{AppContract.StampName}" } : [AppContract.FileName];
            var body = $"# {title}\n\n{description.Name} has published suite version {description.Version}. {app.Id} is on {app.SuiteVersion}.\n\n{said}\n\nApproving this Change takes the new version: `quorfee update --apply <this Change's id>` in the app then replaces {(app.Standalone ? "the inherited copy and " : "")}the suite version in {AppContract.FileName}, in one recorded change. The app may stay on {app.SuiteVersion} for as long as its owner chooses: reject this Change to say so.\n";
            var proposed = control.Propose(new ChangeRequest(title, $"Suite version {description.Version} is published, and the app is on {app.SuiteVersion}.", affects, Gate, by.Name, null, [$"Suite version {description.Version} of {description.Id}"], body));
            if (proposed.Outcome != SuiteOutcome.Done)
            {
                problems.AddRange(proposed.Problems.Select(p => p with { Message = $"{app.Id}: {p.Message}" }));
                continue;
            }

            if (control.Recorder is null)
            {
                notices.Add(AppRepositories.NoHistoryNotice);
            }

            offers.Add(new(app.Id, description.Version, proposed.Change!.Id, proposed.Change.Path));
            notices.Add($"{app.Id}: whoever holds {Gate} approves Change {proposed.Change.Id} with quorfee change --approve {proposed.Change.Id} in the app, then takes the version with quorfee update --apply {proposed.Change.Id}.");
        }

        var outcome = problems.Count > 0 ? SuiteOutcome.Problems : offers.Count == 0 ? SuiteOutcome.Unchanged : SuiteOutcome.Done;
        if (offers.Count == 0 && problems.Count == 0 && notices.Count == 0)
        {
            notices.Add($"Every app the suite can read is on suite version {description.Version} already, so there is nothing to offer.");
        }

        return new(outcome, offers, problems, notices);
    }

    /// <summary>
    /// Applies the approved Change <paramref name="changeId"/> in the app at <paramref name="appRoot"/>, which offers a
    /// newer suite version: replaces a standalone app's inherited copy and its stamp with the suite's files at that
    /// version, moves <c>app.md</c>'s suite version on, and records them as one change through the repository
    /// adapter. Approving the Change recorded its record and log entry already. Refused, changing nothing, when the Change isn't approved, the app
    /// would then override what it inherits, or the suite's history can't be read.
    /// </summary>
    public static AppStep Apply(string appRoot, string changeId, IReadOnlyList<InstalledAdapter> installed, RepositoryActor by)
    {
        appRoot = Path.TrimEndingDirectorySeparator(Path.GetFullPath(appRoot));
        var problems = new List<SuiteProblem>();
        var appFile = Path.Combine(appRoot, AppContract.FileName);
        if (!File.Exists(appFile))
        {
            return AppStep.Refused(new SuiteProblem("app-missing", AppContract.FileName, $"There is no {AppContract.FileName} here, so this folder isn't an app."));
        }

        // The file name is fixed, so this isn't traversal.
        var appText = File.ReadAllText(appFile); // nosemgrep
        var app = AppDescription.Read(appText, AppContract.FileName, problems);
        var inside = InsideSuite(appRoot);
        var standalone = inside is null;
        var suiteRoot = inside ?? SourceOf(appRoot, problems);
        if (app is null || suiteRoot is null)
        {
            return new(SuiteOutcome.Refused, null, problems, []);
        }

        var control = new ChangeControl(appRoot) { CatalogueRoot = standalone ? Path.Combine(appRoot, AppContract.InheritedFolder) : suiteRoot };
        var change = control.Find(changeId, problems);
        if (change is null)
        {
            return new(SuiteOutcome.Refused, null, problems, []);
        }

        var match = OfferTitle().Match(change.Title);
        if (!match.Success || match.Groups["suite"].Value != app.Suite)
        {
            return AppStep.Refused(new SuiteProblem("not-an-offer", change.Path, $"Change {changeId} doesn't offer a version of {app.Suite}: its title isn't \"{Title("<version>", app.Suite)}\"."));
        }

        var version = match.Groups["version"].Value;
        if (change.Status != "approved")
        {
            return AppStep.Refused(new SuiteProblem("not-approved", change.Path, $"Change {changeId} is {change.Status}. A suite version reaches an app only once the app's gate approves it: quorfee change --approve {changeId}."));
        }

        if (!SemanticVersion.TryParse(version, out var wanted) || !SemanticVersion.TryParse(app.SuiteVersion, out var current) || current!.CompareTo(wanted) >= 0)
        {
            return AppStep.Refused(new SuiteProblem("already-on-it", AppContract.FileName, $"{app.Name} is on suite version {app.SuiteVersion} already, so Change {changeId} has nothing left to apply."));
        }

        var bound = standalone ? RepositoryCheck.AppBinding(appRoot) : new SuiteRepository(suiteRoot).BoundAdapter();
        var adapter = bound is null ? null : installed.FirstOrDefault(a => a.Package.Id == bound);
        if (adapter is null)
        {
            return AppStep.Refused(new SuiteProblem(bound is null ? "no-repository-adapter" : "adapter-not-installed", null, bound is null
                ? "The suite has no repository adapter, so the suite's files at the new version can't be read from its history."
                : $"The repository adapter {bound} isn't installed here. Install it beside quorfee, or name its folder with --adapters."));
        }

        var open = adapter.Open();
        var point = SuiteHistory.FindVersion(open, suiteRoot, version, out var never, out var reason);
        var inherited = point is null ? null : SuiteHistory.ReadInherited(open, suiteRoot, point);
        if (inherited is null || !inherited.Done)
        {
            return AppStep.Refused(new SuiteProblem("repository-failed", null, never
                ? $"Suite version {version} isn't in the suite's recorded history."
                : $"The repository adapter {adapter.Package.Id} couldn't read the suite at version {version}: {reason ?? SuiteHistory.Why(inherited!)}"));
        }

        var prefix = standalone ? "" : $"{AppContract.AppsFolder}/{app.Id}/";
        var scratch = SuiteHistory.Scratch();
        try
        {
            SuiteHistory.Write(inherited.Value!, scratch);
            var overrides = AppInheritance.Overrides(appRoot, scratch, prefix);
            if (overrides.Count > 0)
            {
                return new(SuiteOutcome.Refused, null, overrides, [$"Suite version {version} brings files the app already has its own of. Drop or rename the app's, then apply Change {changeId} again."]);
            }
        }
        finally
        {
            SuiteHistory.Remove(scratch);
        }

        // What is written, and what it replaces, so a failed record can put it all back.
        var writes = new Dictionary<string, byte[]?>(StringComparer.Ordinal)
        {
            [AppContract.FileName] = Encoding.UTF8.GetBytes(AppDescription.WithSuiteVersion(appText, version)),
        };
        var regenerate = false;
        if (standalone)
        {
            var copy = Path.Combine(appRoot, AppContract.InheritedFolder);
            foreach (var old in Directory.EnumerateFiles(copy, "*", SearchOption.AllDirectories))
            {
                writes[$"{AppContract.InheritedFolder}/{Path.GetRelativePath(copy, old).Replace('\\', '/')}"] = null;
            }

            foreach (var (path, bytes) in inherited.Value!)
            {
                writes[$"{AppContract.InheritedFolder}/{path}"] = bytes;
            }

            // A standalone app is marked for regeneration when the version it takes binds other adapters (M2-02.R2).
            // The file name is fixed, inside the app's own inherited copy, so this isn't traversal.
            var oldProfile = Path.Combine(copy, Profiles.ProfileText.FileName);
            var was = File.Exists(oldProfile) ? Profiles.ProfileText.Read(File.ReadAllText(oldProfile), []) : null; // nosemgrep
            var now = inherited.Value!.TryGetValue(Profiles.ProfileText.FileName, out var newProfile) ? Profiles.ProfileText.Read(Encoding.UTF8.GetString(newProfile), []) : null;
            if (was is not null && now is not null && Profiles.ProfileChanges.AdaptersChange(was, now))
            {
                writes[AppContract.FileName] = Encoding.UTF8.GetBytes(AppDescription.WithRegenerate(AppDescription.WithSuiteVersion(appText, version), changeId));
                regenerate = true;
            }

            // The file name is fixed, so this isn't traversal.
            var stamp = InheritedStamp.Read(File.ReadAllBytes(Path.Combine(copy, AppContract.StampName)), []); // nosemgrep
            writes[$"{AppContract.InheritedFolder}/{AppContract.StampName}"] = InheritedStamp.Render(app.Suite, version, stamp?.Source, inherited.Value!);
        }

        // Every path was made here, from fixed names, the verified log and the inherited paths the contract checked, so this
        // isn't traversal.
        var before = writes.Keys.ToDictionary(p => p, p => File.Exists(Path.Combine(appRoot, p)) ? File.ReadAllBytes(Path.Combine(appRoot, p)) : null, StringComparer.Ordinal); // nosemgrep
        Put(appRoot, writes);
        var recorded = open.Record(standalone ? appRoot : suiteRoot, by, $"Take suite version {version} of {app.Suite} in {app.Name}, as Change {changeId} approved.", [.. writes.OrderBy(w => w.Key, StringComparer.Ordinal).Select(w => new RepositoryFileChange(prefix + w.Key, w.Value))]);
        if (!recorded.Done)
        {
            Put(appRoot, before);
            return new(SuiteOutcome.Failed, null, [new("repository-failed", null, $"The repository adapter {adapter.Package.Id} couldn't record the update, so the app was put back: {SuiteHistory.Why(recorded)}")], []);
        }

        var notices = recorded.Informers.Select(i => i.ToString()).ToList();
        if (regenerate)
        {
            notices.Add($"Suite version {version} binds other adapters, so {app.Name} is marked for regeneration, with regenerate: \"{changeId}\" in {AppContract.FileName}. Its requirements are unchanged.");
        }

        return new(SuiteOutcome.Done, new AppMade(app.Id, app.Name, version, standalone, appRoot), [], notices);
    }

    /// <summary>The title of a Change that offers suite version <paramref name="version"/> of suite <paramref name="suite"/>.</summary>
    public static string Title(string version, string suite) => $"Take suite version {version} of {suite}";

    /// <summary>The suite an app's folder is inside, as <c>apps/&lt;id&gt;/</c>; null for a standalone app.</summary>
    public static string? InsideSuite(string appRoot)
    {
        var apps = Path.GetDirectoryName(Path.GetFullPath(appRoot).TrimEnd(Path.DirectorySeparatorChar));
        var suite = apps is null ? null : Path.GetDirectoryName(apps);
        return apps is not null && suite is not null && Path.GetFileName(apps) == AppContract.AppsFolder && File.Exists(Path.Combine(suite, SuiteContract.FileName))
            ? suite
            : null;
    }

    /// <summary>
    /// Where a repository's catalogue of responsibilities is: the suite for an app inside one, the inherited copy for a
    /// standalone app, and otherwise the repository itself.
    /// </summary>
    public static string CatalogueRootFor(string root)
    {
        root = Path.TrimEndingDirectorySeparator(Path.GetFullPath(root));
        if (!File.Exists(Path.Combine(root, AppContract.FileName)))
        {
            return root;
        }

        return InsideSuite(root) ?? (Directory.Exists(Path.Combine(root, AppContract.InheritedFolder)) ? Path.Combine(root, AppContract.InheritedFolder) : root);
    }

    // What an app inherits at a suite version, read from the suite's history.
    private static IReadOnlyDictionary<string, byte[]>? ReadAt(RepositoryAdapter adapter, string suiteRoot, string version, out string? reason)
    {
        var point = SuiteHistory.FindVersion(adapter, suiteRoot, version, out var never, out reason);
        if (point is null)
        {
            reason ??= never ? $"suite version {version} isn't in the suite's recorded history." : null;
            return null;
        }

        var read = SuiteHistory.ReadInherited(adapter, suiteRoot, point);
        reason = read.Done ? null : SuiteHistory.Why(read);
        return read.Done ? read.Value : null;
    }

    // A standalone app's suite, from its stamp's source: a folder on this machine until M4-09.
    private static string? SourceOf(string appRoot, List<SuiteProblem> problems)
    {
        var stampFile = Path.Combine(appRoot, AppContract.InheritedFolder, AppContract.StampName);
        var stamp = File.Exists(stampFile) ? InheritedStamp.Read(File.ReadAllBytes(stampFile), problems) : null;
        if (stamp?.Source is null)
        {
            problems.Add(new("no-source", $"{AppContract.InheritedFolder}/{AppContract.StampName}", "The app's inherited copy doesn't say where its suite is, so a newer suite version can't be fetched."));
            return null;
        }

        var suite = Path.GetFullPath(stamp.Source, appRoot);
        if (!File.Exists(Path.Combine(suite, SuiteContract.FileName)))
        {
            problems.Add(new("suite-unreachable", $"{AppContract.InheritedFolder}/{AppContract.StampName}", $"The app's suite isn't at {stamp.Source}, so a newer suite version can't be fetched. The app still works as it is."));
            return null;
        }

        return suite;
    }

    // The id of a Change in the app that offers this version and is still proposed or approved but not applied.
    private static string? OpenOffer(ChangeControl control, string title)
    {
        foreach (var (kind, path) in control.Records())
        {
            if (kind != GovernanceContract.Change)
            {
                continue;
            }

            var record = Records.ReadChange(File.ReadAllText(Path.Combine(control.Root, path)), path, []);
            if (record is not null && record.Title == title && record.Status is "proposed" or "approved")
            {
                return record.Id;
            }
        }

        return null;
    }

    // Writes or removes each file, by its path under the root.
    private static void Put(string root, IReadOnlyDictionary<string, byte[]?> files)
    {
        foreach (var (path, bytes) in files)
        {
            var full = Path.Combine(root, path);
            if (bytes is null)
            {
                if (File.Exists(full))
                {
                    File.Delete(full);
                }
            }
            else
            {
                SuiteHistory.Write(new Dictionary<string, byte[]> { [path] = bytes }, root);
            }
        }
    }

    [GeneratedRegex(@"^Take suite version (?<version>\S+) of (?<suite>[a-z0-9-]+)$", RegexOptions.CultureInvariant)]
    private static partial Regex OfferTitle();
}

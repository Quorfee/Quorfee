// SPDX-FileCopyrightText: 2026 David Billingham (Quorfee)
//
// SPDX-License-Identifier: MPL-2.0

using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Quorfee.Core.Governance;
using Quorfee.Core.Repositories;
using Quorfee.Core.Suites;

namespace Quorfee.Core.Apps;

/// <summary>What proposing or applying a purge came to.</summary>
/// <param name="Outcome">What happened.</param>
/// <param name="Change">The purge's Change.</param>
/// <param name="Places">Where it was found, or purged: paths after the purge, from the suite's root, and the standalone apps it reached.</param>
/// <param name="Problems">Why it was refused or failed.</param>
/// <param name="Notices">What whoever took the step should know.</param>
/// <param name="Informers">
/// What a purge couldn't reach, and what can be done about it. Applying a purge always raises some, since no purge
/// reaches copies already taken or people who have read it, so a purge is never reported as a plain success.
/// </param>
public sealed record PurgeReport(SuiteOutcome Outcome, ChangeRecord? Change, IReadOnlyList<string> Places, IReadOnlyList<SuiteProblem> Problems, IReadOnlyList<string> Notices, IReadOnlyList<SuiteInformer> Informers)
{
    internal static PurgeReport Refused(ChangeRecord? change, params SuiteProblem[] problems) => new(SuiteOutcome.Refused, change, [], problems, [], []);
}

/// <summary>
/// Purges information revealed by accident from everything the suite holds, history included (M2-09.R1 to R3, ADR
/// 0013): the suite repository, the apps inside it, and each standalone app repository listed in <c>suite.md</c>, with
/// its inherited copy and memory. A purge is a Change: proposed with what to purge, approved through the suite's gate,
/// then applied by whoever has what to purge, given again, since Quorfee never keeps it. Its record never holds it.
/// </summary>
public static partial class Purges
{
    /// <summary>The responsibility whose holder decides a purge until M3-10: the suite's own gate (change contract, purge rule 2).</summary>
    public const string Gate = "approve-suite-change";

    /// <summary>The responsibility whose holder decides an app's own record of a suite's purge.</summary>
    public const string AppGate = "approve-app-change";

    /// <summary>The title of every purge's Change: as plain as its body, never naming what was purged.</summary>
    public const string Title = "Purge information revealed by accident";

    /// <summary>What takes a purged text's place in content and reasons (repository capability, purge rule 1).</summary>
    public const string Placeholder = "[purged]";

    /// <summary>What takes a purged text's place in a path.</summary>
    public const string PathPlaceholder = "purged";

    private const int Run = 3;

    /// <summary>
    /// Proposes purging <paramref name="text"/> from everything the suite at <paramref name="suiteRoot"/> holds: finds
    /// where it is, now and in history, and proposes the purge's Change, through <see cref="Gate"/>, naming the places
    /// but never the text. Refused when it is nowhere, or is in a decision log, which is never purged.
    /// </summary>
    public static PurgeReport Propose(string suiteRoot, string text, string kind, string described, string? why, RepositoryActor by, IReadOnlyList<InstalledAdapter> installed, Func<DateTimeOffset>? clock = null)
    {
        var problems = new List<SuiteProblem>();
        var matcher = Matcher(text, problems);
        if (!GovernanceContract.PurgeKinds.Contains(kind))
        {
            problems.Add(new("purge-not-valid", null, $"The kind of information must be one of {string.Join(", ", GovernanceContract.PurgeKinds)}, which \"{kind}\" isn't."));
        }

        why ??= "Information was written by accident that must be removed from everything the suite holds.";
        if (matcher is not null)
        {
            Holds(matcher, text, ("what it was", described), ("why", why), problems);
        }

        if (problems.Count > 0)
        {
            return new(SuiteOutcome.Refused, null, [], problems, [], []);
        }

        var suite = Suite(suiteRoot, installed, problems);
        if (suite is null)
        {
            return new(SuiteOutcome.Refused, null, [], problems, [], []);
        }

        var reaches = Reaches(suite, installed, out var unreachable);
        var found = reaches.Select(r => (Reach: r, Found: Find(r, matcher!))).ToList();
        if (found.FirstOrDefault(f => f.Found.InLog.Count > 0) is { Reach: not null } logged)
        {
            return PurgeReport.Refused(null, InLog(logged.Reach, logged.Found.InLog[0], matcher!));
        }

        if (found.All(f => !f.Found.Any))
        {
            var unread = found.SelectMany(f => f.Found.Unread).ToList();
            var also = unread.Count == 0 ? "" : $" It couldn't read {string.Join(" or ", unread)}.";
            return PurgeReport.Refused(null, new SuiteProblem("purge-not-found", null, $"What you asked to purge isn't in anything Quorfee can read: the suite's files, its accepted history and its proposals, and those of each standalone app it lists.{also} A repository can keep more than Quorfee reads, such as a version control system's other branches and tags, and their names: if it is only there, remove it with that system's own tools, as its own guide says. Otherwise check it was given exactly as written, on standard input."));
        }

        if (found.Select(f => Taken(f.Reach, f.Found, matcher!)).FirstOrDefault(t => t is not null) is { } taken)
        {
            return PurgeReport.Refused(null, taken);
        }

        var control = StepRecorders.Control(suite.Root, installed, out var refusal, clock);
        if (control is null)
        {
            return PurgeReport.Refused(null, refusal!);
        }

        var main = found[0].Found;
        var affects = main.Places.Select(Renamed(matcher!)).Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal).ToList();
        var apps = found.Skip(1).Where(f => f.Found.Any).Select(f => f.Reach.Label).ToList();
        if (affects.Count == 0)
        {
            affects.Add(SuiteContract.FileName);
        }

        var body = Body(kind, described, affects, main.Places.Count == 0, apps, main.Proposals);
        var request = new ChangeRequest(Title, why, affects, Gate, by.Name, null, [], body, kind, described);
        Holds(matcher!, text, ("the Change's places", string.Join("\n", affects)), ("the Change's body", body), problems);
        if (problems.Count > 0)
        {
            return new(SuiteOutcome.Refused, null, [], problems, [], []);
        }

        var step = control.Propose(request);
        if (step.Outcome != SuiteOutcome.Done)
        {
            return new(step.Outcome, step.Change, [], step.Problems, step.Notices, []);
        }

        var id = step.Change!.Id;
        return new(SuiteOutcome.Done, step.Change, [.. affects, .. apps], [], [
            .. step.Notices,
            $"Once whoever holds {Gate} approves Change {id} with quorfee change --approve {id}, apply it with quorfee purge --apply {id}, giving what to purge again on standard input. Quorfee hasn't kept it.",
        ], [.. unreachable]);
    }

    /// <summary>
    /// Applies the approved purge Change <paramref name="id"/>: replaces <paramref name="text"/> in every file it is in,
    /// in the suite and each standalone app, logs a <c>purged</c> step for every record that held it, records the
    /// result as one change, and asks each repository adapter to purge its history. Raises an informer for every place
    /// left: a purge that left a copy is never reported as a success (M2-09.R3).
    /// </summary>
    public static PurgeReport Apply(string suiteRoot, string id, string text, RepositoryActor by, IReadOnlyList<InstalledAdapter> installed, Func<DateTimeOffset>? clock = null)
    {
        var problems = new List<SuiteProblem>();
        var matcher = Matcher(text, problems);
        var suite = matcher is null ? null : Suite(suiteRoot, installed, problems);
        if (suite is null)
        {
            return new(SuiteOutcome.Refused, null, [], problems, [], []);
        }

        var control = StepRecorders.Control(suite.Root, installed, out var refusal, clock);
        if (control is null)
        {
            return PurgeReport.Refused(null, refusal!);
        }

        var change = control.Find(id, problems);
        if (change is null)
        {
            return new(SuiteOutcome.Refused, null, [], problems, [], []);
        }

        if (change.Purge is null)
        {
            return PurgeReport.Refused(change, new SuiteProblem("not-a-purge", change.Path, $"Change {id} isn't a purge."));
        }

        if (change.Status != "approved")
        {
            return PurgeReport.Refused(change, new SuiteProblem("not-approved", change.Path, $"Change {id} is {change.Status}. A purge is applied only once whoever holds {change.Gate} has approved it, and nothing has been changed."));
        }

        if (ChangeControl.Applied(control.Verify(), id))
        {
            return PurgeReport.Refused(change, new SuiteProblem("already-applied", change.Path, $"Change {id} has been applied already. Anything it missed is a new purge."));
        }

        Holds(matcher!, text, ("the purge's Change", File.ReadAllText(DecisionLog.Full(suite.Root, change.Path)!)), ("", ""), problems);
        if (problems.Count > 0)
        {
            return new(SuiteOutcome.Refused, change, [], problems, [], []);
        }

        var reaches = Reaches(suite, installed, out var informers);
        var found = reaches.Select(r => (Reach: r, Found: Find(r, matcher!))).ToList();
        if (found.FirstOrDefault(f => f.Found.InLog.Count > 0) is { Reach: not null } logged)
        {
            return PurgeReport.Refused(change, InLog(logged.Reach, logged.Found.InLog[0], matcher!));
        }

        if (found.Select(f => Taken(f.Reach, f.Found, matcher!)).FirstOrDefault(t => t is not null) is { } taken)
        {
            return PurgeReport.Refused(change, taken);
        }

        var notices = new List<string>();
        var places = new List<string>();
        var main = found[0];
        var suiteId = SuiteDescription.Read(File.ReadAllText(Path.Combine(suite.Root, SuiteContract.FileName)), []) is { } description ? description.Id : "the suite";
        var applied = ApplyIn(main.Reach, main.Found, control, change, suiteId, by, matcher!, installed, clock);
        if (applied.Outcome != SuiteOutcome.Done)
        {
            return new(applied.Outcome, change, [], applied.Problems, [], []);
        }

        places.AddRange(applied.Places);
        notices.AddRange(applied.Notices);
        informers.AddRange(applied.Informers);

        foreach (var (reach, inApp) in found.Skip(1).Where(f => f.Found.Any))
        {
            var app = AppPurge(reach, inApp, change, suiteId, by, matcher!, installed, clock);
            places.Add(reach.Label);
            notices.AddRange(app.Notices);
            informers.AddRange(app.Informers);
            if (app.Outcome != SuiteOutcome.Done)
            {
                informers.Add(new($"The standalone app {reach.Label} couldn't be purged: {string.Join(" ", app.Problems.Select(p => p.Message))}", null, [
                    new("Put right what stopped it, then purge the app with a purge of its own", "the app keeps what was purged until then"),
                    new("Remove the app's repository", "everything in it goes, not only what was purged"),
                ], "Put right what stopped it, then purge the app with a purge of its own"));
            }
        }

        informers.AddRange(Beyond(change.Purge, found.Sum(f => f.Found.Unsalted)));
        return new(SuiteOutcome.Done, change, places, [], notices, informers);
    }

    // A repository a purge reaches: the suite's, or a standalone app's.
    private sealed record Reach(string Root, RepositoryAdapter? Adapter, string? Bound, IReadOnlyCollection<string> Own, string Label, bool Standalone);

    // What a purge found in one repository.
    private sealed class Found
    {
        // Each exact form the text was written in, as found.
        public HashSet<string> Forms { get; } = new(StringComparer.Ordinal);

        // Files as they are now that hold it, in content or in their path.
        public SortedSet<string> Current { get; } = new(StringComparer.Ordinal);

        // Every path, now or at any earlier point, that held it, in content or name.
        public SortedSet<string> Places { get; } = new(StringComparer.Ordinal);

        // What Quorfee derived from earlier versions that held it, to purge with it: their salts and hashes.
        public HashSet<string> Derived { get; } = new(StringComparer.Ordinal);

        // Change and decision records whose current or earlier versions held it.
        public SortedSet<string> Records { get; } = new(StringComparer.Ordinal);

        // Decision logs that hold it.
        public List<string> InLog { get; } = [];

        // Earlier versions of records that held it with no salt, whose log hashes can still be tested.
        public int Unsalted { get; set; }

        // Whether the history could be read.
        public bool HistoryRead { get; set; }

        // Proposals, open or closed, that hold it.
        public int Proposals { get; set; }

        // What the repository keeps that couldn't be read: its history, or its proposals.
        public List<string> Unread { get; } = [];

        public bool Any => Forms.Count > 0 || Places.Count > 0 || Proposals > 0;
    }

    private sealed record Step(SuiteOutcome Outcome, IReadOnlyList<string> Places, IReadOnlyList<SuiteProblem> Problems, IReadOnlyList<string> Notices, IReadOnlyList<SuiteInformer> Informers);

    // The suite at a folder, or null with a problem.
    private static SuiteRepository? Suite(string root, IReadOnlyList<InstalledAdapter> installed, List<SuiteProblem> problems)
    {
        root = Path.TrimEndingDirectorySeparator(Path.GetFullPath(root));
        if (!File.Exists(Path.Combine(root, SuiteContract.FileName)))
        {
            problems.Add(new("not-a-suite", null, $"There is no {SuiteContract.FileName} in {root}. A purge is taken in the suite repository, and reaches the apps inside it and each standalone app it lists."));
            return null;
        }

        return new SuiteRepository(root, installed);
    }

    // The suite repository and each standalone app it lists, with an informer for each app that can't be reached.
    private static List<Reach> Reaches(SuiteRepository suite, IReadOnlyList<InstalledAdapter> installed, out List<SuiteInformer> informers)
    {
        informers = [];
        var reaches = new List<Reach> { Open(suite.Root, suite.BoundAdapter(), installed, "the suite", false) };
        var listed = SuiteDescription.ReadApps(File.ReadAllText(Path.Combine(suite.Root, SuiteContract.FileName)), []) ?? [];
        foreach (var app in listed)
        {
            var root = suite.LocationOf(app.Location);
            if (!File.Exists(Path.Combine(root, AppContract.FileName)))
            {
                informers.Add(new($"The standalone app {app.Id} isn't at {app.Location}, so the purge can't reach it or its inherited copy.", null, [
                    new($"Purge it where it is, with a purge of its own", "it keeps what was purged until then"),
                    new("Treat its copy as beyond reach", "whoever can read it can still read what was purged"),
                ], "Purge it where it is, with a purge of its own"));
                continue;
            }

            reaches.Add(Open(root, RepositoryCheck.AppBinding(root), installed, app.Id, true));
        }

        return reaches;
    }

    private static Reach Open(string root, string? bound, IReadOnlyList<InstalledAdapter> installed, string label, bool standalone)
    {
        var adapter = bound is null ? null : installed.FirstOrDefault(a => a.Package.Id == bound);
        return new Reach(root, adapter?.Open(), bound, adapter?.Declaration.OwnFolders ?? [], label, standalone);
    }

    // Finds the text in a repository: in its files now, and, through its adapter, in every earlier version.
    private static Found Find(Reach reach, Pattern matcher)
    {
        var found = new Found();
        foreach (var path in Files(reach))
        {
            var bytes = File.ReadAllBytes(Path.Combine(reach.Root, path));
            var inContent = Look(matcher, bytes, found);
            var inPath = LookPath(matcher, path, found);
            if (IsLog(path))
            {
                if (inContent || inPath)
                {
                    found.InLog.Add(path);
                }

                continue;
            }

            if (inContent || inPath)
            {
                found.Current.Add(path);
                found.Places.Add(path);
                if (IsRecord(path))
                {
                    found.Records.Add(path);
                }
            }
        }

        if (reach.Adapter is null)
        {
            return found;
        }

        InProposals(reach, matcher, found);
        var history = reach.Adapter.History(reach.Root);
        if (!history.Done)
        {
            found.Unread.Add($"{reach.Label}'s history");
            return found;
        }

        found.HistoryRead = true;
        var hashes = new HashSet<string>(StringComparer.Ordinal);
        var stamps = new List<byte[]>();
        foreach (var change in history.Value!)
        {
            Look(matcher, change.Why, found);
            var paths = change.Paths.Where(p => !reach.Own.Contains(p.Split('/')[0])).ToList();
            if (paths.Count == 0)
            {
                continue;
            }

            var read = reach.Adapter.Read(reach.Root, paths, change.Point);
            foreach (var path in paths)
            {
                var inPath = LookPath(matcher, path, found);
                var bytes = read.Done && read.Value!.TryGetValue(path, out var b) ? b : null;
                var inContent = bytes is not null && Look(matcher, bytes, found);
                if (bytes is not null && path.EndsWith($"{AppContract.InheritedFolder}/{AppContract.StampName}", StringComparison.Ordinal))
                {
                    stamps.Add(bytes);
                }

                if (!(inPath || inContent))
                {
                    continue;
                }

                if (IsLog(path))
                {
                    found.InLog.Add(path);
                    continue;
                }

                found.Places.Add(path);
                if (bytes is null)
                {
                    continue;
                }

                hashes.Add(Convert.ToHexStringLower(SHA256.HashData(bytes)));
                if (IsRecord(path))
                {
                    found.Records.Add(path);
                    var salt = SaltLine().Match(Encoding.UTF8.GetString(bytes));
                    if (salt.Success)
                    {
                        found.Derived.Add(salt.Groups[1].Value);
                    }
                    else
                    {
                        found.Unsalted++;
                    }
                }
            }
        }

        // A file's hash in an inherited copy's stamp, and the stamp's own integrity hash over it, both let a guess be
        // tested, so they are purged with the text (change contract, purge rule 4).
        foreach (var stamp in stamps)
        {
            var json = Encoding.UTF8.GetString(stamp);
            var held = hashes.Where(h => json.Contains(h, StringComparison.Ordinal)).ToList();
            if (held.Count == 0)
            {
                continue;
            }

            found.Derived.UnionWith(held);
            if (IntegrityLine().Match(json) is { Success: true } integrity)
            {
                found.Derived.Add(integrity.Groups[1].Value);
            }
        }

        found.Records.RemoveWhere(r => !File.Exists(Path.Combine(reach.Root, r)));
        return found;
    }

    // Finds the text in the proposals a repository keeps, open or closed: in their whys, and in the files they write.
    private static void InProposals(Reach reach, Pattern matcher, Found found)
    {
        var proposals = reach.Adapter!.Proposals(reach.Root);
        if (!proposals.Done)
        {
            found.Unread.Add($"{reach.Label}'s proposals");
            return;
        }

        foreach (var proposal in proposals.Value!)
        {
            var held = Look(matcher, proposal.Why, found) | (proposal.WithdrawnWhy is { } why && Look(matcher, why, found));
            foreach (var (path, bytes) in proposal.Files)
            {
                held |= LookPath(matcher, path, found) | Look(matcher, bytes, found);
            }

            found.Proposals += held ? 1 : 0;
        }
    }

    // Purges one repository: rewrites its files, logs the purge, records it, and asks its adapter to purge history.
    private static Step ApplyIn(Reach reach, Found found, ChangeControl control, ChangeRecord change, string suiteId, RepositoryActor by, Pattern matcher, IReadOnlyList<InstalledAdapter> installed, Func<DateTimeOffset>? clock)
    {
        var id = change.Id;
        var forms = found.Forms.OrderByDescending(f => f.Length).ThenBy(f => f, StringComparer.Ordinal).ToList();
        var originals = new List<(string File, byte[]? Bytes)>();
        var records = new List<PurgedRecord>();
        var files = new List<string>();
        var rename = Renamed(matcher);
        try
        {
            foreach (var path in found.Current)
            {
                var file = Path.Combine(reach.Root, path);
                var bytes = File.ReadAllBytes(file);
                var text = Replace(Encoding.UTF8.GetString(bytes), forms);
                var target = rename(path);
                if (IsRecord(path))
                {
                    var (kind, recordId) = RecordOf(path);
                    records.Add(new PurgedRecord(kind, recordId, path, target, text));
                    continue;
                }

                originals.Add((file, bytes));
                var newFile = Path.Combine(reach.Root, target);
                if (target != path)
                {
                    originals.Add((newFile, null));
                    File.Delete(file);
                    files.Add(path);
                }

                Directory.CreateDirectory(Path.GetDirectoryName(newFile)!);
                File.WriteAllBytes(newFile, IsText(bytes) ? Encoding.UTF8.GetBytes(text) : ReplaceBytes(bytes, forms));
                files.Add(target);
            }

            foreach (var path in found.Records.Where(r => !found.Current.Contains(r)))
            {
                var (kind, recordId) = RecordOf(path);
                records.Add(new PurgedRecord(kind, recordId, path, path, File.ReadAllText(Path.Combine(reach.Root, path))));
            }
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            Restore(originals);
            return new(SuiteOutcome.Failed, [], [new("purge-failed", null, $"The files couldn't be rewritten, so they were put back: {e.Message}")], [], []);
        }

        // A record belongs to the log beside it: the repository's own, or, for an app inside the suite, the app's.
        var owners = records.GroupBy(r => OwnerOf(r.Path)).ToDictionary(g => g.Key, g => g.ToList(), StringComparer.Ordinal);
        var step = control.ApplyPurge(id, owners.GetValueOrDefault("") ?? [], files, by.Name);
        if (step.Outcome != SuiteOutcome.Done)
        {
            Restore(originals);
            return new(step.Outcome, [], step.Problems, [], []);
        }

        var informers = new List<SuiteInformer>();
        var notices = step.Notices.ToList();
        foreach (var (owner, owned) in owners.Where(o => o.Key.Length > 0))
        {
            var appRoot = Path.Combine(reach.Root, owner.TrimEnd('/'));
            var label = Path.GetFileName(owner.TrimEnd('/'));
            var appControl = StepRecorders.Control(appRoot, installed, out var refusal, clock);
            var relative = owned.Select(r => r with { Path = r.Path[owner.Length..], NewPath = r.NewPath[owner.Length..] }).ToList();
            var own = appControl is null ? null : OwnRecord(appControl, change, suiteId, [.. relative.Select(r => r.NewPath)], false, by);
            var appStep = own is null || own.Outcome != SuiteOutcome.Done ? null : appControl!.ApplyPurge(own.Change!.Id, relative, [], by.Name);
            if (appStep is { Outcome: SuiteOutcome.Done })
            {
                notices.Add($"The app {label} recorded the purge of its records as its own Change {own!.Change!.Id}, approved by the suite's approval.");
                continue;
            }

            var why = refusal?.Message ?? string.Join(" ", (appStep?.Problems ?? own?.Problems ?? []).Select(p => p.Message));
            informers.Add(new($"The app {label}'s Change and decision records that held it couldn't be logged as purged: {why} Their files are purged.", null, [
                new("Put right what stopped it, then check the app's decision log with quorfee log", "until then the app's log doesn't verify against its records"),
            ], "Put right what stopped it, then check the app's decision log with quorfee log"));
        }
        var texts = forms.Concat(found.Derived).Distinct(StringComparer.Ordinal).ToList();
        if (reach.Adapter is null)
        {
            informers.Add(new($"No repository adapter keeps {reach.Label}'s history, so Quorfee couldn't purge it from earlier versions. Its current files are purged.", null, [
                new("Purge every earlier copy of the repository you keep yourself, such as a version control system's history, as its own guide says", "it can be followed only by whoever keeps those copies"),
                new("Treat the earlier versions as beyond reach", "whoever can read them can still read what was purged"),
            ], "Purge every earlier copy of the repository you keep yourself, such as a version control system's history, as its own guide says"));
        }
        else if (!reach.Adapter.Purges)
        {
            informers.Add(new($"The repository adapter {reach.Adapter.Id} can't rewrite its history, so what was purged is still in {reach.Label}'s earlier versions. Its current files are purged.", null, [
                new("Move to a repository adapter that offers purge, then purge again there", "a suite-level Change; the history moves with the suite, so purge it after the move"),
                new("Remove the repository's earlier versions by hand, outside Quorfee", "the decision log still verifies, but the repository's own history is no longer whole"),
                new("Treat the earlier versions as beyond reach", "whoever can read them can still read what was purged"),
            ], "Move to a repository adapter that offers purge, then purge again there"));
        }
        else if (texts.Count > 0)
        {
            var purged = reach.Adapter.Purge(reach.Root, texts, by, Gate, id);
            if (purged.Done)
            {
                notices.Add($"The repository adapter {reach.Adapter.Id} purged {reach.Label}'s history: {purged.Value!.Changes} earlier changes, {purged.Value.Proposals} proposals and {purged.Value.Paths} paths held it.");
                informers.AddRange(purged.Value.Unreached.Select(u => new SuiteInformer($"{u.Place.TrimEnd('.')} may still hold what was purged from {reach.Label}.", null, [.. u.Options.Select(o => new InformerOption(o, "as the repository adapter describes"))], u.Options[0])));
            }
            else
            {
                informers.Add(new($"The repository adapter {reach.Adapter.Id} didn't purge {reach.Label}'s history: {SuiteHistory.Why(purged)} Its current files are purged.", null, [
                    new("Put right what the adapter reports, then apply a new purge", "the history keeps what was purged until then"),
                    new("Treat the earlier versions as beyond reach", "whoever can read them can still read what was purged"),
                ], "Put right what the adapter reports, then apply a new purge"));
            }

            informers.AddRange(purged.Informers.Select(i => new SuiteInformer(i.Summary, null, [.. i.Options.Select(o => new InformerOption(o.Choice, o.Consequence))], i.Recommended ?? i.Options.FirstOrDefault().Choice ?? "")));
        }

        var places = found.Current.Select(rename).Concat(found.Records.Select(rename)).Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal);
        return new(SuiteOutcome.Done, [.. places], [], notices, informers);
    }

    // A standalone app's own record of the suite's purge: proposed, approved by the same approval, and applied with it.
    private static Step AppPurge(Reach reach, Found found, ChangeRecord suiteChange, string suiteId, RepositoryActor by, Pattern matcher, IReadOnlyList<InstalledAdapter> installed, Func<DateTimeOffset>? clock)
    {
        var control = StepRecorders.Control(reach.Root, installed, out var refusal, clock);
        if (control is null)
        {
            return new(SuiteOutcome.Refused, [], [refusal!], [], []);
        }

        var affects = found.Places.Select(Renamed(matcher)).Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal).ToList();
        var own = OwnRecord(control, suiteChange, suiteId, affects, found.Current.Count == 0, by);
        if (own.Outcome != SuiteOutcome.Done)
        {
            return new(own.Outcome, [], own.Problems, [], []);
        }

        var applied = ApplyIn(reach, Find(reach, matcher), control, own.Change!, suiteId, by, matcher, installed, clock);
        return applied with { Notices = [$"The standalone app {reach.Label} recorded the purge as its own Change {own.Change!.Id}, approved by the suite's approval.", .. applied.Notices] };
    }

    // An app's own purge Change for the suite's: proposed, and approved by the same approval (change contract, purge rule 5).
    private static ChangeResult OwnRecord(ChangeControl control, ChangeRecord suiteChange, string suiteId, List<string> affects, bool historyOnly, RepositoryActor by)
    {
        if (affects.Count == 0)
        {
            affects.Add(AppContract.FileName);
        }

        var body = Body(suiteChange.Purge!, suiteChange.PurgeDescribed!, affects, historyOnly, []);
        var proposed = control.Propose(new ChangeRequest(Title, suiteChange.Why, affects, AppGate, suiteChange.RequestedBy, null, [$"Change {suiteChange.Id} of {suiteId}"], body, suiteChange.Purge, suiteChange.PurgeDescribed));
        return proposed.Outcome != SuiteOutcome.Done ? proposed : control.Decide(proposed.Change!.Id, "approved", suiteChange.DecidedBy ?? by.Name);
    }

    // Why a decision log holding the text means it can't be purged, as the log shows it: a name of who took a step, or
    // a record's path, which a log begun before decision-log/2 keeps (decision contract, rule 11).
    private static SuiteProblem InLog(Reach reach, string log, Pattern matcher)
    {
        var file = Path.Combine(reach.Root, log);
        var fields = new SortedSet<string>(StringComparer.Ordinal);
        if (File.Exists(file))
        {
            foreach (var line in File.ReadLines(file))
            {
                try
                {
                    if (JsonNode.Parse(line) is JsonObject entry)
                    {
                        fields.UnionWith(entry.Where(e => e.Value is JsonValue v && v.TryGetValue<string>(out var x) && (matcher.Content.IsMatch(x) || (e.Key == "path" && matcher.Path.IsMatch(x)))).Select(e => e.Key));
                    }
                }
                catch (JsonException)
                {
                    // A line that isn't JSON is the log check's to report.
                }
            }
        }

        var start = $"What you asked to purge is in the decision log {log}";
        return new("purge-in-log", log, fields.Contains("by")
            ? $"{start}, as the name of who took a step. A decision log keeps who took each step and is never rewritten, so a purge can't remove a name it holds, and nothing has been changed. If it is someone's name, purge what was written about them instead, giving it without the name."
            : fields.Contains("path")
                ? $"{start}, in a record's path, which a log begun before decision-log/2 keeps and which can hold the record's title. A decision log is never rewritten, so nothing has been changed. Ask the owner whether to leave those words in the log, or to start a new suite repository, with a new log, from the current files."
                : $"{start}, which is never rewritten, so it can't be purged, and nothing has been changed. Ask the owner what to do.");
    }

    // A rename a purge would make onto a file that is already there, or two files it would rename to one name: refused,
    // since one file would replace the other. The message names only the path that is there, which doesn't hold it.
    private static SuiteProblem? Taken(Reach reach, Found found, Pattern matcher)
    {
        var rename = Renamed(matcher);
        var targets = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var path in found.Current)
        {
            var target = rename(path);
            if (target == path)
            {
                continue;
            }

            if (!targets.Add(target) || File.Exists(Path.Combine(reach.Root, target)) || Directory.Exists(Path.Combine(reach.Root, target)))
            {
                return new("purge-path-taken", target, $"The purge would rename a file that holds it to {target}{(reach.Standalone ? $" in {reach.Label}" : "")}, which is taken, so nothing has been changed. Rename or move {target} first, then purge again.");
            }
        }

        return null;
    }

    // Where a record's log is: "" for the repository's own, or "apps/<id>/" for an app inside the suite.
    private static string OwnerOf(string path)
    {
        var m = RecordPath().Match(path);
        return path[..(m.Groups[1].Index)];
    }

    // What no adapter can reach, told for every purge (M2-09.R3).
    private static IEnumerable<SuiteInformer> Beyond(string kind, int unsalted)
    {
        if (kind == "credential")
        {
            yield return new("A credential was purged, and it must be replaced: purging it doesn't make it safe again, so assume someone has already copied it.", null, [
                new("Revoke or replace it now, and check where it was used", "whatever used it needs the new one"),
                new("Keep using it", "anyone who copied it can still use it"),
            ], "Revoke or replace it now, and check where it was used");
        }

        yield return new("Copies taken before the purge may still hold what was purged: copies of the repository on other machines, forks, exports, downloads, and a hosting service's caches.", null, [
            new("Ask everyone who took a copy to delete it and take a fresh one, and ask any hosting service to remove its caches", "it depends on each of them doing so"),
            new("Treat what was purged as known to whoever held a copy", "nothing more is done about the copies"),
        ], "Ask everyone who took a copy to delete it and take a fresh one, and ask any hosting service to remove its caches");
        yield return new("An AI provider's conversation history may still hold what was purged, where an AI role read or wrote it.", null, [
            new("Delete those conversations where the provider allows, and check what it keeps under its terms", "only the provider can remove what it keeps"),
            new("Treat it as known to the provider", "nothing more is done"),
        ], "Delete those conversations where the provider allows, and check what it keeps under its terms");
        yield return new("People who read it before the purge still know it.", null, [
            new("Tell whoever needs to know before they hear it another way; for someone's personal details, consider whether they or a regulator must be told", "it can't be unread"),
            new("Do nothing more", "whoever read it may pass it on"),
        ], "Tell whoever needs to know before they hear it another way; for someone's personal details, consider whether they or a regulator must be told");
        if (unsalted > 0)
        {
            yield return new($"{unsalted} earlier versions of Change or decision records that held it were logged before records had a salt, so the decision log's hashes of them can still be tested against a guess at what was purged. The log is never rewritten.", null, [
                new("Accept it", "someone who has the purged record could test guesses against those hashes"),
                new("Start a new suite repository from the current files, with a new decision log", "the old log's tamper evidence is lost to the new suite"),
            ], "Accept it");
        }
    }

    // What a purge looks for: the text in content, and the text in a path.
    private sealed record Pattern(Regex Content, Regex Path, IReadOnlyList<string> Words);

    // The text as a pattern: its words in order, with any run of white space between them, so that a sentence wrapped
    // across lines is found too, and each character also as a record or other structured file escapes it: a quote as
    // \", a backslash doubled, a slash as \/, a character beyond ASCII as \u and its code, and a line break between
    // words as \n. Each match is purged as the exact form it was written in, so a record still verifies, on any adapter.
    private static Pattern? Matcher(string text, List<SuiteProblem> problems)
    {
        var words = text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        if (words.Length == 0)
        {
            problems.Add(new("purge-not-valid", null, "Nothing to purge was given. Give it on standard input, exactly as it was written."));
            return null;
        }

        var content = new Regex(string.Join(@"(?:\s|\\[nrt])+", words.Select(Escaped)), RegexOptions.CultureInvariant, TimeSpan.FromSeconds(5));
        var plain = Words(text);
        var path = plain.Count == 0 ? content : new Regex($"(?<![a-z0-9]){string.Join("[^a-z0-9]+", plain.Select(Regex.Escape))}(?![a-z0-9])", RegexOptions.CultureInvariant | RegexOptions.IgnoreCase, TimeSpan.FromSeconds(5));
        return new Pattern(content, path, plain);
    }

    private static string Escaped(string word)
    {
        var pattern = new StringBuilder();
        foreach (var rune in word.EnumerateRunes())
        {
            var c = rune.ToString();
            pattern.Append(c switch
            {
                "\"" => "\\\\?\"",
                "\\" => "\\\\{1,2}",
                "/" => "\\\\?/",
                "'" => "'{1,2}",
                _ when rune.Value < 0x80 => Regex.Escape(c),
                _ => $"(?:{Regex.Escape(c)}|{string.Concat(c.Select(u => $"\\\\u(?i:{(int)u:x4})"))})",
            });
        }

        return pattern.ToString();
    }

    // Purge rule 1 of the change contract: a record holds none of what it purges, nor any run of three of its words.
    private static void Holds(Pattern matcher, string text, (string What, string Value) first, (string What, string Value) second, List<SuiteProblem> problems)
    {
        var words = Words(text);
        foreach (var (what, value) in new[] { first, second }.Where(x => x.Value.Length > 0))
        {
            var held = Words(value);
            var joined = $" {string.Join(' ', held)} ";
            var run = Math.Min(Run, words.Count);
            var holds = matcher.Content.IsMatch(value) || Enumerable.Range(0, words.Count - run + 1).Any(i => joined.Contains($" {string.Join(' ', words.Skip(i).Take(run))} ", StringComparison.Ordinal));
            if (holds)
            {
                problems.Add(new("purge-record-holds-it", null, $"{char.ToUpperInvariant(what[0])}{what[1..]} would hold some of what is purged. Say what kind of information it was, without repeating any of it."));
            }
        }
    }

    private static List<string> Words(string text) => [.. NotWord().Split(text.ToLowerInvariant()).Where(w => w.Length > 0)];

    private static bool Look(Pattern matcher, byte[] bytes, Found found) => IsText(bytes) ? Look(matcher, Encoding.UTF8.GetString(bytes), found) : Look(matcher, Encoding.Latin1.GetString(bytes), found);

    private static bool Look(Pattern matcher, string text, Found found) => Look(matcher.Content, text, found);

    // A path holds the text in any of its forms, or as a title is written in a record's file name: its words in order,
    // in any case, with anything that isn't a letter or digit between them.
    private static bool LookPath(Pattern matcher, string path, Found found)
    {
        var any = Look(matcher.Content, path, found) | Look(matcher.Path, path, found);
        if (Cut(matcher, path) is { } cut)
        {
            found.Forms.Add(cut);
            any = true;
        }

        return any;
    }

    // A record's file name holds its title cut to whole words within 60 characters, so a title that ends with the text
    // can end in only its first words. At least three of them (purge rule 1 of the change contract allows fewer),
    // ending the name, where the next word wouldn't have fitted.
    private static string? Cut(Pattern matcher, string path)
    {
        var m = RecordPath().Match(path);
        if (!m.Success)
        {
            return null;
        }

        var name = Path.GetFileNameWithoutExtension(path);
        var slug = name[(m.Groups[2].Value.Length + 1)..];
        for (var k = matcher.Words.Count - 1; k >= Run; k--)
        {
            var prefix = string.Join('-', matcher.Words.Take(k));
            if ((slug == prefix || slug.EndsWith("-" + prefix, StringComparison.Ordinal)) && slug.Length + 1 + matcher.Words[k].Length > 60)
            {
                return prefix;
            }
        }

        return null;
    }

    private static bool Look(Regex matcher, string text, Found found)
    {
        var any = false;
        foreach (Match m in matcher.Matches(text))
        {
            found.Forms.Add(m.Value);
            any = true;
        }

        return any;
    }

    private static bool IsText(byte[] bytes)
    {
        try
        {
            _ = new UTF8Encoding(false, true).GetString(bytes);
            return true;
        }
        catch (DecoderFallbackException)
        {
            return false;
        }
    }

    private static string Replace(string text, IReadOnlyList<string> forms) =>
        forms.Aggregate(text, (t, f) => t.Replace(f, Placeholder, StringComparison.Ordinal));

    private static byte[] ReplaceBytes(byte[] bytes, IReadOnlyList<string> forms) =>
        Encoding.Latin1.GetBytes(forms.Aggregate(Encoding.Latin1.GetString(bytes), (t, f) => t.Replace(Encoding.Latin1.GetString(Encoding.UTF8.GetBytes(f)), Placeholder, StringComparison.Ordinal)));

    // A path with every part of it that holds the text replaced by the path placeholder.
    private static Func<string, string> Renamed(Pattern matcher) => path =>
    {
        var cut = Cut(matcher, path);
        var renamed = string.Join('/', path.Split('/').Select(segment => matcher.Path.Replace(matcher.Content.Replace(segment, PathPlaceholder), PathPlaceholder)));
        return cut is null ? renamed : renamed[..^($"{cut}.md".Length)] + $"{PathPlaceholder}.md";
    };

    private static void Restore(List<(string File, byte[]? Bytes)> originals)
    {
        foreach (var (file, bytes) in Enumerable.Reverse(originals))
        {
            try
            {
                if (bytes is null)
                {
                    File.Delete(file);
                }
                else
                {
                    Directory.CreateDirectory(Path.GetDirectoryName(file)!);
                    File.WriteAllBytes(file, bytes);
                }
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            {
                // Best effort: the failure itself is already being reported.
            }
        }
    }

    // Every file in a repository, from its root, but the adapter's own folders, or, with no adapter, folders whose names start with a dot.
    private static IEnumerable<string> Files(Reach reach) =>
        Directory.EnumerateFiles(reach.Root, "*", SearchOption.AllDirectories)
            .Select(f => Path.GetRelativePath(reach.Root, f).Replace('\\', '/'))
            .Where(p =>
            {
                var top = p.Split('/')[0];
                return reach.Adapter is null ? !(top.StartsWith('.') && top != ".quorfee" && p.Contains('/')) : !reach.Own.Contains(top);
            })
            .Order(StringComparer.Ordinal);

    private static bool IsLog(string path) => path == GovernanceContract.LogPath || path.EndsWith("/" + GovernanceContract.LogPath, StringComparison.Ordinal);

    private static bool IsRecord(string path) => RecordPath().IsMatch(path);

    private static (string Kind, string Id) RecordOf(string path)
    {
        var m = RecordPath().Match(path);
        return (m.Groups[1].Value == GovernanceContract.ChangesFolder ? GovernanceContract.Change : GovernanceContract.Decision, m.Groups[2].Value);
    }

    private static string Body(string kind, string described, IReadOnlyList<string> affects, bool historyOnly, IReadOnlyList<string> apps, int proposals = 0)
    {
        var body = new StringBuilder();
        body.Append("## What is purged\n\n")
            .Append($"Information written by accident ({kind}): {described}.\n\n")
            .Append("## Where it is\n\n");
        if (historyOnly && proposals > 0)
        {
            body.Append($"It is in no file or earlier version the repository has accepted, only in {proposals} of its proposals, open or closed, which the purge rewrites.\n");
        }
        else
        {
            body.Append(historyOnly ? "It is no longer in the current files, only in earlier versions of these, as they are named after the purge:\n\n" : "In these files, or in earlier versions of them, as they are named after the purge:\n\n")
                .Append(string.Concat(affects.Select(a => $"- `{a}`\n")));
            if (proposals > 0)
            {
                body.Append($"\nIt is also in {proposals} of the repository's proposals, open or closed, which the purge rewrites.\n");
            }
        }

        if (apps.Count > 0)
        {
            body.Append($"\nIt is also in the standalone apps {string.Join(", ", apps)}, which each record the purge as a Change of their own when it is applied.\n");
        }

        body.Append("\n## What happens next\n\n")
            .Append("Once it is approved, it is applied by whoever has what is to be purged, who gives it again, since Quorfee never keeps it. Applying it replaces it with `[purged]` in the files, and asks each repository adapter to purge its history. Anything no purge can reach is told, never hidden.\n");
        return body.ToString();
    }

    [GeneratedRegex("^salt: \"([0-9a-f]{32})\"$", RegexOptions.Multiline | RegexOptions.CultureInvariant)]
    private static partial Regex SaltLine();

    [GeneratedRegex("\"integrity\"\\s*:\\s*\\{\\s*\"sha256\"\\s*:\\s*\"([0-9a-f]{64})\"", RegexOptions.CultureInvariant)]
    private static partial Regex IntegrityLine();

    [GeneratedRegex("^(?:.*/)?(changes|decisions)/([0-9]{4,})-[^/]*\\.md$", RegexOptions.CultureInvariant)]
    private static partial Regex RecordPath();

    [GeneratedRegex("[^a-z0-9]+", RegexOptions.CultureInvariant)]
    private static partial Regex NotWord();
}

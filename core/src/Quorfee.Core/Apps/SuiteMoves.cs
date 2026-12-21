// SPDX-FileCopyrightText: 2026 David Billingham (Quorfee)
//
// SPDX-License-Identifier: MPL-2.0

using System.Text;
using System.Text.RegularExpressions;
using Quorfee.Core.Governance;
using Quorfee.Core.Repositories;
using Quorfee.Core.Suites;

namespace Quorfee.Core.Apps;

/// <summary>What moving a suite to another repository adapter came to.</summary>
/// <param name="Outcome">What happened.</param>
/// <param name="Change">The Change proposed, from <see cref="SuiteMoves.Propose"/>.</param>
/// <param name="Location">The new suite repository's folder, from <see cref="SuiteMoves.Apply"/>.</param>
public sealed record SuiteMove(SuiteOutcome Outcome, ChangeRecord? Change, string? Location, IReadOnlyList<SuiteProblem> Problems, IReadOnlyList<string> Notices)
{
    public static SuiteMove Refused(params SuiteProblem[] problems) => new(SuiteOutcome.Refused, null, null, problems, []);
}

/// <summary>
/// Moves a suite to another repository adapter, with its whole history, as a suite-level Change (M2-07.R2): the
/// owner proposes it, the suite's gate approves it, and applying it exports the history from the bound adapter,
/// imports it with the chosen one in a new folder, and changes only the profile's <c>repository</c> binding there.
/// The old repository is left as it was: nothing recorded is rewritten.
/// </summary>
public static partial class SuiteMoves
{
    /// <summary>The responsibility whose holder decides a move: a suite-level Change.</summary>
    public const string Gate = "approve-suite-change";

    /// <summary>The title of a Change that moves the suite to the repository adapter <paramref name="adapter"/>.</summary>
    public static string Title(string adapter) => $"Move the suite to the repository adapter {adapter}";

    /// <summary>
    /// Proposes moving the suite to the installed repository adapter <paramref name="adapter"/>, through
    /// <see cref="Gate"/>, recorded through the bound adapter. Refused when the suite binds no adapter, or the chosen
    /// one isn't installed or is the one bound already.
    /// </summary>
    public static SuiteMove Propose(SuiteRepository suite, string adapter, RepositoryActor by)
    {
        var problems = new List<SuiteProblem>();
        var (current, chosen) = Adapters(suite, adapter, problems);
        if (problems.Count > 0)
        {
            return new(SuiteOutcome.Refused, null, null, problems, []);
        }

        var control = StepRecorders.Control(suite.Root, suite.Installed, out var refusal);
        if (control is null)
        {
            return SuiteMove.Refused(refusal!);
        }

        var said = chosen!.FreeAndLocal ? "free, and keeps the history on the owner's own machine" : "hosted or paid: check its licence and terms before approving";
        var body = $"# {Title(adapter)}\n\nThe suite's history is kept through {current!.Package.Name} ({current.Package.Id}). This Change moves the whole of it to {chosen.Package.Name} ({adapter}), which is {said}.\n\nOnce it is approved, `quorfee move-suite --apply <this Change's id> --to <folder>` exports the history, imports it with {adapter} in that new folder, and changes only the profile's `repository` binding there. The repository it leaves is kept as it was, so nothing recorded is rewritten.\n";
        var step = control.Propose(new ChangeRequest(Title(adapter), $"The owner chose to keep the suite's history through {adapter}.", ["profile.md"], Gate, by.Name, null, [], body));
        return new(step.Outcome, step.Change, null, step.Problems, step.Outcome == SuiteOutcome.Done
            ? [.. step.Notices, $"Once Change {step.Change!.Id} is approved, move the suite with quorfee move-suite --apply {step.Change.Id} --to <a new folder>."]
            : step.Notices);
    }

    /// <summary>
    /// Applies the approved Change <paramref name="changeId"/>: builds the suite's repository at <paramref name="to"/>,
    /// a new or empty folder outside the suite, from its whole history, through the chosen adapter, and records the
    /// profile's new binding there. Refused, changing nothing, when the Change isn't such a move or isn't approved,
    /// or the suite's files aren't as last recorded. If a step fails, the new folder is removed again.
    /// </summary>
    public static SuiteMove Apply(SuiteRepository suite, string changeId, string to, RepositoryActor by)
    {
        to = Path.TrimEndingDirectorySeparator(Path.GetFullPath(to));
        var problems = new List<SuiteProblem>();
        var control = new ChangeControl(suite.Root);
        var change = control.Find(changeId, problems);
        if (change is null)
        {
            return new(SuiteOutcome.Refused, null, null, problems, []);
        }

        var match = MoveTitle().Match(change.Title);
        if (!match.Success)
        {
            return SuiteMove.Refused(new SuiteProblem("not-a-move", change.Path, $"Change {changeId} doesn't move the suite: its title isn't \"{Title("<adapter>")}\"."));
        }

        if (change.Status != "approved")
        {
            return SuiteMove.Refused(new SuiteProblem("not-approved", change.Path, $"Change {changeId} is {change.Status}. A suite moves to another repository adapter only once the suite's gate approves it: quorfee change --approve {changeId}."));
        }

        var adapter = match.Groups["adapter"].Value;
        var (current, chosen) = Adapters(suite, adapter, problems);
        CheckTarget(suite, to, problems);
        if (problems.Count > 0)
        {
            return new(SuiteOutcome.Refused, null, null, problems, []);
        }

        var from = current!.Open();
        var own = current.Declaration.OwnFolders;
        var top = Directory.EnumerateFileSystemEntries(suite.Root).Select(Path.GetFileName).Where(n => !own.Contains(n!)).Select(n => n!).Order(StringComparer.Ordinal).ToList();
        var recorded = from.Read(suite.Root, top);
        var onDisk = AppRepositories.FilesUnder(suite.Root, own, "").ToDictionary(f => f.Path, f => f.Content!, StringComparer.Ordinal);
        if (!recorded.Done || !AppRepositories.Same(recorded.Value!, onDisk))
        {
            return SuiteMove.Refused(new SuiteProblem("suite-not-recorded", null, recorded.Done
                ? "The suite's files aren't as last recorded. Record or undo those changes first, so that nothing is left behind when the history moves."
                : $"The repository adapter {current.Package.Id} couldn't read the suite's recorded files: {SuiteHistory.Why(recorded)}"));
        }

        var existed = Directory.Exists(to);
        var export = SuiteHistory.Scratch();
        try
        {
            var exported = from.Export(suite.Root, Path.Combine(export, "history"));
            if (!exported.Done)
            {
                return new(SuiteOutcome.Failed, null, null, [new("repository-failed", null, $"The repository adapter {current.Package.Id} couldn't export the suite's history: {SuiteHistory.Why(exported)}")], []);
            }

            Directory.CreateDirectory(to);
            var into = chosen!.Open();
            var imported = into.Import(to, Path.Combine(export, "history"));
            if (!imported.Done)
            {
                AppRepositories.Clear(to, existed);
                return new(SuiteOutcome.Failed, null, null, [new("repository-failed", null, $"The repository adapter {adapter} couldn't build the suite's repository from its history, so it was removed again: {SuiteHistory.Why(imported)}")], []);
            }

            // The file name is fixed, and the folder is the new repository this step just made, so this isn't traversal.
            var profile = Path.Combine(to, "profile.md");
            var text = File.Exists(profile) ? File.ReadAllText(profile) : ""; // nosemgrep
            var bound = Encoding.UTF8.GetBytes(ProfileBindings.WithBinding(text, ProfileBindings.Repository, adapter));
            File.WriteAllBytes(profile, bound); // nosemgrep
            var rebound = into.Record(to, by, $"Move the suite to the repository adapter {adapter}, as Change {changeId} approved.", [new RepositoryFileChange("profile.md", bound)]);
            if (!rebound.Done)
            {
                AppRepositories.Clear(to, existed);
                return new(SuiteOutcome.Failed, null, null, [new("repository-failed", null, $"The repository adapter {adapter} couldn't record the profile's new binding, so the new repository was removed again: {SuiteHistory.Why(rebound)}")], []);
            }

            var notices = new List<string>
            {
                $"Moved {imported.Value.Changes} recorded changes and {imported.Value.Proposals} proposals to {to}, kept through {adapter}. Work in that folder from now on.",
                $"The repository at {suite.Root} is left as it was, still kept through {current.Package.Id}: nothing recorded is rewritten. Remove it once you no longer need it.",
            };
            notices.AddRange(StandaloneNotices(suite, to));
            notices.AddRange(rebound.Informers.Select(i => i.ToString()));
            return new(SuiteOutcome.Done, change, to, [], notices);
        }
        finally
        {
            SuiteHistory.Remove(export);
        }
    }

    // The adapter the suite binds and the one chosen, both installed, and different.
    private static (InstalledAdapter? Current, InstalledAdapter? Chosen) Adapters(SuiteRepository suite, string adapter, List<SuiteProblem> problems)
    {
        if (!File.Exists(Path.Combine(suite.Root, SuiteContract.FileName)))
        {
            problems.Add(new("not-a-suite", SuiteContract.FileName, $"There is no {SuiteContract.FileName} here, so this folder isn't a suite repository."));
            return (null, null);
        }

        var current = AppRepositories.AdapterFor(suite, required: true, problems);
        var chosen = suite.Installed.FirstOrDefault(a => a.Package.Id == adapter);
        if (chosen is null)
        {
            problems.Add(new("adapter-not-installed", null, $"The repository adapter {adapter} isn't installed here. Install it beside quorfee, or name its folder with --adapters."));
        }
        else if (current is not null && current.Package.Id == adapter)
        {
            problems.Add(new("same-adapter", "profile.md", $"The suite is kept through {adapter} already."));
        }

        return (current, chosen);
    }

    // The new repository's folder is new or empty, and outside the suite's.
    private static void CheckTarget(SuiteRepository suite, string folder, List<SuiteProblem> problems)
    {
        var root = suite.Root + Path.DirectorySeparatorChar;
        if (folder == suite.Root || folder.StartsWith(root, StringComparison.Ordinal) || root.StartsWith(folder + Path.DirectorySeparatorChar, StringComparison.Ordinal))
        {
            problems.Add(new("inside-the-suite", folder, $"{folder} is inside the suite's folder, or holds it. The moved suite's repository is a folder of its own."));
        }
        else if (File.Exists(folder) || (Directory.Exists(folder) && Directory.EnumerateFileSystemEntries(folder).Any()))
        {
            problems.Add(new("not-empty", folder, $"{folder} isn't an empty folder. The moved suite's repository starts in a new or empty one."));
        }
    }

    // Standalone apps find their suite by folder until M4-09: say which no longer would from the new one.
    private static IEnumerable<string> StandaloneNotices(SuiteRepository suite, string to)
    {
        var file = Path.Combine(to, SuiteContract.FileName);
        var apps = File.Exists(file) ? SuiteDescription.ReadApps(File.ReadAllText(file), []) : null;
        foreach (var app in apps ?? [])
        {
            if (!Directory.Exists(Path.GetFullPath(app.Location, to)))
            {
                yield return $"The standalone app {app.Id} is at {app.Location} from the old suite's folder, which doesn't lead to it from the new one. List its new location in suite.md through a Change.";
            }

            yield return $"The standalone app {app.Id} names its suite's folder in its inherited copy's stamp, so it still fetches suite versions from {suite.Root}, which no longer receives them. Changing where a standalone app fetches from comes with sharing repositories across machines.";
        }
    }

    [GeneratedRegex(@"^Move the suite to the repository adapter (?<adapter>\S+)$", RegexOptions.CultureInvariant)]
    private static partial Regex MoveTitle();
}

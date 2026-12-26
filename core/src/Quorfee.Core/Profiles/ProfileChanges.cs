// SPDX-FileCopyrightText: 2026 David Billingham (Quorfee)
//
// SPDX-License-Identifier: MPL-2.0

using System.Security.Cryptography;
using System.Text;
using Quorfee.Core.Apps;
using Quorfee.Core.Governance;
using Quorfee.Core.Repositories;
using Quorfee.Core.Suites;

namespace Quorfee.Core.Profiles;

/// <summary>What a step on a change to the profile came to.</summary>
/// <param name="Outcome">What happened.</param>
/// <param name="Change">The Change proposed or applied.</param>
/// <param name="Changes">What the change does to the profile, in plain English (M2-02.R1).</param>
/// <param name="Marked">The apps inside the suite marked for regeneration, by id (M2-02.R2).</param>
/// <param name="Applied">Whether the new profile was written: applied now, or approved and applied as it was proposed.</param>
public sealed record ProfileStep(SuiteOutcome Outcome, ChangeRecord? Change, IReadOnlyList<string> Changes, IReadOnlyList<string> Marked, bool Applied, IReadOnlyList<SuiteProblem> Problems, IReadOnlyList<string> Notices)
{
    public static ProfileStep Refused(params SuiteProblem[] problems) => new(SuiteOutcome.Refused, null, [], [], false, problems, []);
}

/// <summary>
/// Changes a suite's profile, once it is set up, only through a Change (contracts/profile, rules 3 and 9; M2-02.R2):
/// <see cref="Propose"/> records the new profile in a Change, through the gate the profile names, with what it changes
/// in plain English; once it is approved, <see cref="Apply"/> writes it, and marks every app inside the suite for
/// regeneration when the adapters change. No app's requirements are touched. When the profile says a change to it
/// doesn't need approval, a gate holder's proposal is approved and applied at once, still as a recorded Change.
/// </summary>
public static class ProfileChanges
{
    /// <summary>The title of every Change to the profile.</summary>
    public const string Title = "Change the suite's profile";

    private const string Against = "Proposed against the profile with SHA-256 ";
    private const string Heading = "## The proposed profile";

    /// <summary>
    /// Proposes changing the suite's profile to <paramref name="document"/>, or, with <paramref name="migrate"/>, to the
    /// profile migrated to the latest version, with <paramref name="supplied"/> giving what the migration asks for.
    /// </summary>
    public static ProfileStep Propose(SuiteRepository suite, string? document, bool migrate, IReadOnlyDictionary<string, string> supplied, string? why, RepositoryActor by, Func<DateTimeOffset>? clock = null, bool approveAtOnce = true)
    {
        var (currentText, current, refusal) = Current(suite);
        if (current is null)
        {
            return ProfileStep.Refused(refusal!);
        }

        var proposedText = migrate ? Migrated(suite, currentText!, current, supplied, out refusal) : Given(document!, currentText!, out refusal);
        if (proposedText is null)
        {
            return refusal is null
                ? new(SuiteOutcome.Unchanged, null, [], [], false, [], [$"The profile is {Profile.Format2} already, so there is nothing to migrate."])
                : ProfileStep.Refused(refusal);
        }

        var proposed = ProfileText.Read(proposedText, [])!;
        var problems = ProfileRules.Check(proposed, suite.Root);
        if (problems.Count > 0)
        {
            return new(SuiteOutcome.Refused, null, [], [], false, problems, []);
        }

        current.Adapters.TryGetValue(ProfileBindings.Repository, out var repositoryNow);
        proposed.Adapters.TryGetValue(ProfileBindings.Repository, out var repositoryThen);
        if (repositoryNow != repositoryThen)
        {
            return ProfileStep.Refused(new SuiteProblem("repository-is-a-move", PlaceholderProfileInterview.FileName, "The proposed profile binds another repository adapter. Changing it moves the suite's whole history, so it is a move: quorfee move-suite --propose --repository-adapter <id>."));
        }

        var changes = ProfileDiff.Describe(current, proposed);
        if (changes is [ProfileDiff.Nothing])
        {
            return new(SuiteOutcome.Unchanged, null, changes, [], false, [], [ProfileDiff.Nothing]);
        }

        var control = StepRecorders.Control(suite.Root, suite.Installed, out var notRecorded, clock);
        if (control is null)
        {
            return ProfileStep.Refused(notRecorded!);
        }

        if (Open(control, currentText!) is { } open)
        {
            return ProfileStep.Refused(new SuiteProblem("profile-change-open", open.Path, $"Change {open.Id} already proposes changing the profile, and is {open.Status}. Decide it, apply it, or withdraw it before proposing another."));
        }

        var marked = AdaptersChange(current, proposed) ? AppsInside(suite) : [];
        var gate = current.Approval.EffectiveGate;
        var body = Body(changes, marked, Hash(currentText!), proposedText);
        var affects = new List<string> { PlaceholderProfileInterview.FileName };
        affects.AddRange(marked.Select(id => $"{AppContract.AppsFolder}/{id}/{AppContract.FileName}"));
        var step = control.Propose(new ChangeRequest(Title, why ?? "The owner chose to change the suite's profile.", affects, gate, by.Name, null, [], body));
        if (step.Outcome != SuiteOutcome.Done)
        {
            return new(step.Outcome, step.Change, changes, [], false, step.Problems, step.Notices);
        }

        var id = step.Change!.Id;
        var notices = new List<string>(step.Notices);
        if (current.Approval.NeedsApproval || current.Owner is null || !approveAtOnce)
        {
            notices.Add($"Whoever holds {gate} decides Change {id} with quorfee change --approve {id} or --reject {id}; once it is approved, quorfee profile --apply {id} writes the new profile.");
            return new(SuiteOutcome.Done, step.Change, changes, marked, false, [], notices);
        }

        // The profile says a change to it doesn't wait at its gate: whoever holds the gate approves it as they propose it.
        var approved = control.Decide(id, "approved", by.Name);
        if (approved.Outcome != SuiteOutcome.Done)
        {
            notices.AddRange(approved.Problems.Select(p => p.Message));
            notices.Add($"The profile doesn't make a change to it wait for approval, but only whoever holds {gate} approves it as they propose it. Change {id} waits for them: quorfee change --approve {id}, then quorfee profile --apply {id}.");
            return new(SuiteOutcome.Done, step.Change, changes, marked, false, [], notices);
        }

        var applied = Apply(suite, id, by, clock);
        return applied with { Notices = [.. notices, .. approved.Notices, $"The profile doesn't make a change to it wait for approval, so {by.Name}, who holds {gate}, approved Change {id} as they proposed it.", .. applied.Notices] };
    }

    /// <summary>
    /// Applies the approved Change <paramref name="changeId"/>: writes the profile it proposed, marks each app inside
    /// the suite for regeneration when the adapters change, and records them as one change through the suite's
    /// repository adapter. Refused, changing nothing, when the Change isn't a change to the profile or isn't approved,
    /// or the profile has changed since it was proposed.
    /// </summary>
    public static ProfileStep Apply(SuiteRepository suite, string changeId, RepositoryActor by, Func<DateTimeOffset>? clock = null)
    {
        var (currentText, current, refusal) = Current(suite);
        if (current is null)
        {
            return ProfileStep.Refused(refusal!);
        }

        var control = StepRecorders.Control(suite.Root, suite.Installed, out var notRecorded, clock);
        if (control is null)
        {
            return ProfileStep.Refused(notRecorded!);
        }

        var problems = new List<SuiteProblem>();
        var change = control.Find(changeId, problems);
        if (change is null)
        {
            return new(SuiteOutcome.Refused, null, [], [], false, problems, []);
        }

        var (against, proposedText) = change.Title == Title ? Proposal(control, change) : (null, null);
        if (against is null || proposedText is null)
        {
            return ProfileStep.Refused(new SuiteProblem("not-a-profile-change", change.Path, $"Change {changeId} doesn't propose a new profile: its title isn't \"{Title}\", or its body doesn't hold the profile it proposes."));
        }

        if (change.Status != "approved")
        {
            return ProfileStep.Refused(new SuiteProblem("not-approved", change.Path, $"Change {changeId} is {change.Status}. The profile changes only once whoever holds {change.Gate} approves it: quorfee change --approve {changeId}."));
        }

        if (Same(currentText!, proposedText))
        {
            return ProfileStep.Refused(new SuiteProblem("already-applied", PlaceholderProfileInterview.FileName, $"The profile is already as Change {changeId} proposed it."));
        }

        if (Hash(currentText!) != against)
        {
            return ProfileStep.Refused(new SuiteProblem("profile-changed-since", PlaceholderProfileInterview.FileName, $"The profile has changed since Change {changeId} was proposed, so the Change no longer says what applying it would change. Propose the new profile again."));
        }

        var proposed = ProfileText.Read(proposedText, []);
        var found = proposed is null ? [new SuiteProblem("profile-not-valid", change.Path, $"The profile Change {changeId} proposes can't be read.")] : ProfileRules.Check(proposed, suite.Root);
        if (found.Count > 0)
        {
            return new(SuiteOutcome.Refused, change, [], [], false, found, [$"The profile Change {changeId} proposes no longer meets its contract here. Propose a corrected profile."]);
        }

        var marked = AdaptersChange(current, proposed!) ? AppsInside(suite) : [];
        var writes = new Dictionary<string, byte[]>(StringComparer.Ordinal) { [PlaceholderProfileInterview.FileName] = Encoding.UTF8.GetBytes(proposedText) };
        foreach (var id in marked)
        {
            var path = $"{AppContract.AppsFolder}/{id}/{AppContract.FileName}";

            // The path is made from the app ids the suite's status read from its own folders, so this isn't traversal.
            writes[path] = Encoding.UTF8.GetBytes(AppDescription.WithRegenerate(File.ReadAllText(Path.Combine(suite.Root, path)), changeId)); // nosemgrep
        }

        // Every path is made here from fixed names and the suite's own app folders, so this isn't traversal.
        var before = writes.Keys.ToDictionary(p => p, p => File.ReadAllBytes(Path.Combine(suite.Root, p)), StringComparer.Ordinal); // nosemgrep
        Put(suite.Root, writes);
        var notices = new List<string>();
        if (control.Recorder is { } recorder)
        {
            var recorded = recorder.Record([.. writes.OrderBy(w => w.Key, StringComparer.Ordinal).Select(w => new RecordedFile(w.Key, w.Value))], by.Name, $"Change the suite's profile, as Change {changeId} approved.");
            if (!recorded.Done)
            {
                Put(suite.Root, before);
                return new(SuiteOutcome.Failed, change, [], [], false, [new("repository-failed", null, $"The repository adapter {recorder.Name} couldn't record the new profile, so it was put back: {recorded.Reason}")], []);
            }

            notices.AddRange(recorded.Informers);
        }
        else
        {
            notices.Add(AppRepositories.NoHistoryNotice);
        }

        var changes = ProfileDiff.Describe(current, proposed!);
        if (marked.Count > 0)
        {
            notices.Add($"The adapters changed, so {Join(marked)} {(marked.Count == 1 ? "is" : "are")} marked for regeneration, with regenerate: \"{changeId}\" in app.md. No app's requirements were changed.");
        }

        var standalone = AdaptersChange(current, proposed!) ? suite.Status().Apps.Where(a => a.Standalone).Select(a => a.Id).ToList() : [];
        if (standalone.Count > 0)
        {
            notices.Add($"The standalone apps {Join(standalone)} are marked for regeneration when they take a suite version with this profile (quorfee update).");
        }

        return new(SuiteOutcome.Done, change, changes, marked, true, [], notices);
    }

    /// <summary>Whether two profiles bind different adapters, the repository's aside (a move, not a profile change).</summary>
    public static bool AdaptersChange(Profile before, Profile after) =>
        !before.Adapters.Where(a => a.Key != ProfileBindings.Repository).OrderBy(a => a.Key, StringComparer.Ordinal)
            .SequenceEqual(after.Adapters.Where(a => a.Key != ProfileBindings.Repository).OrderBy(a => a.Key, StringComparer.Ordinal));

    // The suite's profile as it is, which must be set up.
    private static (string? Text, Profile? Profile, SuiteProblem? Refusal) Current(SuiteRepository suite)
    {
        if (!File.Exists(Path.Combine(suite.Root, SuiteContract.FileName)))
        {
            return (null, null, new("not-a-suite", SuiteContract.FileName, $"There is no {SuiteContract.FileName} here, so this folder isn't a suite repository. The profile is the suite's."));
        }

        var file = Path.Combine(suite.Root, PlaceholderProfileInterview.FileName);

        // The file name is fixed, inside the repository the person chose, so this isn't traversal.
        var text = File.Exists(file) ? File.ReadAllText(file) : null; // nosemgrep
        var problems = new List<string>();
        var profile = text is null ? null : ProfileText.Read(text, problems);
        if (profile is null)
        {
            return (null, null, new("profile-not-valid", PlaceholderProfileInterview.FileName, text is null
                ? "There is no profile.md, so there is no profile to change. Run quorfee interview to set it up."
                : $"profile.md can't be read, so it can't be changed: {string.Join(" ", problems)}"));
        }

        if (!profile.IsSetUp)
        {
            return (null, null, new("profile-not-set-up", PlaceholderProfileInterview.FileName, "The profile isn't set up yet, so there is nothing to change: run quorfee interview to set it up."));
        }

        return (text, profile, null);
    }

    // The profile migrated to the latest version; null with no refusal when it is there already.
    private static string? Migrated(SuiteRepository suite, string text, Profile current, IReadOnlyDictionary<string, string> supplied, out SuiteProblem? refusal)
    {
        refusal = null;
        if (current.Format == Profile.Format2)
        {
            return null;
        }

        var found = new List<string>();
        var migrations = ProfileMigrations.Installed(suite.Root, found);
        var missing = ProfileMigrations.Needs(text, migrations).Where(s => !supplied.ContainsKey(s.Field)).ToList();
        if (missing.Count > 0)
        {
            refusal = new("supply-needed", PlaceholderProfileInterview.FileName, $"Moving the profile to {Profile.Format2} needs what it doesn't hold yet: {string.Join(" ", missing.Select(s => $"{s.Ask} (--{s.Field})"))}");
            return null;
        }

        var migrated = ProfileMigrations.Migrate(text, migrations, supplied, found);
        if (migrated is null)
        {
            refusal = new("profile-not-valid", PlaceholderProfileInterview.FileName, $"The profile can't be moved to {Profile.Format2}: {string.Join(" ", found)}");
        }

        return migrated;
    }

    // A profile given in full: the latest version, set up, in the canonical form, keeping its body or the current one.
    private static string? Given(string document, string currentText, out SuiteProblem? refusal)
    {
        refusal = null;
        var problems = new List<string>();
        var profile = ProfileText.Read(document, problems);
        if (profile is null)
        {
            refusal = new("profile-not-valid", null, $"The proposed profile can't be read: {string.Join(" ", problems)}");
            return null;
        }

        if (profile.Format != Profile.Format2)
        {
            refusal = new("profile-not-latest", null, $"The proposed profile is {profile.Format}. A profile is changed to the latest version, {Profile.Format2}: move it there first with quorfee profile --propose --migrate.");
            return null;
        }

        if (!profile.IsSetUp)
        {
            refusal = new("profile-not-valid", null, "The proposed profile isn't set up: it has no `interview`. A profile that is set up stays set up.");
            return null;
        }

        return ProfileText.Render(profile, ProfileText.BodyOf(document) ?? ProfileText.BodyOf(currentText));
    }

    // A Change to the profile still open: proposed, or approved and not yet applied to this profile.
    private static ChangeRecord? Open(ChangeControl control, string currentText)
    {
        foreach (var (kind, path) in control.Records())
        {
            if (kind != GovernanceContract.Change)
            {
                continue;
            }

            var record = Records.ReadChange(File.ReadAllText(Path.Combine(control.Root, path)), path, []);
            if (record is null || record.Title != Title)
            {
                continue;
            }

            if (record.Status == "proposed" || (record.Status == "approved" && Proposal(control, record) is ({ } against, { } proposed) && against == Hash(currentText) && !Same(currentText, proposed)))
            {
                return record;
            }
        }

        return null;
    }

    // What a Change to the profile was proposed against, and the profile it proposes, from its body.
    private static (string? Against, string? Proposed) Proposal(ChangeControl control, ChangeRecord change)
    {
        // The record's path is one the verified log names, so this isn't traversal.
        var body = ProfileText.BodyOf(File.ReadAllText(Path.Combine(control.Root, change.Path))) ?? ""; // nosemgrep
        var lines = body.Split('\n');
        var against = lines.FirstOrDefault(l => l.StartsWith(Against, StringComparison.Ordinal))?[Against.Length..].Trim('`', '.', ' ');
        var heading = Array.IndexOf(lines, Heading);
        if (heading < 0 || heading + 2 >= lines.Length)
        {
            return (against, null);
        }

        var fence = lines[(heading + 1)..].FirstOrDefault(l => l.Length > 0);
        if (fence is null || !fence.StartsWith("```", StringComparison.Ordinal))
        {
            return (against, null);
        }

        var start = Array.IndexOf(lines, fence, heading + 1) + 1;
        var marker = new string('`', fence.TakeWhile(c => c == '`').Count());
        var end = Array.IndexOf(lines, marker, start);
        return end < 0 ? (against, null) : (against, string.Join('\n', lines[start..end]) + "\n");
    }

    // The Change's body: what changes, which apps are marked, what it was proposed against, and the profile itself.
    private static string Body(IReadOnlyList<string> changes, IReadOnlyList<string> marked, string against, string proposed)
    {
        var fence = new string('`', Math.Max(3, LongestRun(proposed) + 1));
        var text = new StringBuilder($"# {Title}\n\n## What changes\n\n");
        foreach (var change in changes)
        {
            text.Append("- ").Append(change).Append('\n');
        }

        text.Append('\n').Append(marked.Count > 0
            ? $"The adapters change, so applying this Change marks {Join(marked)} for regeneration. No app's requirements change.\n\n"
            : "No adapter changes, so no app is marked for regeneration.\n\n");
        text.Append("Once it is approved, `quorfee profile --apply <this Change's id>` writes the profile below as `profile.md`, in one recorded change.\n\n");
        text.Append(Against).Append('`').Append(against).Append("`.\n\n");
        text.Append(Heading).Append("\n\n").Append(fence).Append("markdown\n").Append(proposed.EndsWith('\n') ? proposed : proposed + "\n").Append(fence).Append('\n');
        return text.ToString();
    }

    private static int LongestRun(string text)
    {
        int longest = 0, run = 0;
        foreach (var c in text)
        {
            run = c == '`' ? run + 1 : 0;
            longest = Math.Max(longest, run);
        }

        return longest;
    }

    // The apps inside the suite, by id.
    private static List<string> AppsInside(SuiteRepository suite) =>
        [.. suite.Status().Apps.Where(a => !a.Standalone).Select(a => a.Id).Order(StringComparer.Ordinal)];

    private static string Hash(string text) =>
        Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(text.Replace("\r\n", "\n", StringComparison.Ordinal))));

    private static bool Same(string a, string b) =>
        string.Equals(a.Replace("\r\n", "\n", StringComparison.Ordinal), b.Replace("\r\n", "\n", StringComparison.Ordinal), StringComparison.Ordinal);

    private static string Join(IReadOnlyList<string> items) => items.Count switch
    {
        1 => items[0],
        2 => $"{items[0]} and {items[1]}",
        _ => $"{string.Join(", ", items.Take(items.Count - 1))} and {items[^1]}",
    };

    private static void Put(string root, IReadOnlyDictionary<string, byte[]> files)
    {
        foreach (var (path, bytes) in files)
        {
            // Each path is made by the caller from fixed names and the suite's own app folders.
            File.WriteAllBytes(Path.Combine(root, path), bytes); // nosemgrep
        }
    }
}

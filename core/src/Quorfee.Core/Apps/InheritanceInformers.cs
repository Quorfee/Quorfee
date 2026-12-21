// SPDX-FileCopyrightText: 2026 David Billingham (Quorfee)
//
// SPDX-License-Identifier: MPL-2.0

using Quorfee.Core.Suites;

namespace Quorfee.Core.Apps;

/// <summary>
/// The informers a check raises when an app contradicts what it inherits (M2-07.R3; the app contract's rules 2, 3 and
/// 5): inheritance is one way, so the app can't keep both, and someone must choose. Each problem still fails the check.
/// </summary>
public static class InheritanceInformers
{
    private const string NewId = "Give the app's file an id of its own";
    private const string DropBinding = "Drop the app's binding";
    private const string PutBack = "Put the copy back as last recorded";

    /// <summary>The informers for the problems a check found: one for each override, and one for each app's copy that doesn't match its stamp.</summary>
    public static IReadOnlyList<SuiteInformer> For(IReadOnlyList<SuiteProblem> problems)
    {
        var informers = new List<SuiteInformer>();
        foreach (var problem in problems.Where(p => p.Code == "overrides-inherited"))
        {
            informers.Add(new(
                $"{problem.Path} has the id of a file the app inherits from its suite. Inheritance is one way: an app adds to what it inherits and never replaces it, so the app can't keep both.",
                problem.Path,
                [
                    new("Drop the app's file", "The app follows the suite's file. No cost and no new risk; whatever the app's file said differently is lost, unless the suite takes it up later."),
                    new(NewId, "The app keeps what its file says, alongside the suite's, under a new id. Little effort, no cost; both apply in the app, so they must not disagree."),
                    new("Propose it to the suite as a suite-level Change", "Every app of the suite gets it, once the suite's gate approves it and each app takes the new version. Takes longest, and needs the suite's approval; nothing is locked to this app."),
                ],
                NewId));
        }

        foreach (var problem in problems.Where(p => p.Code == "overrides-binding"))
        {
            informers.Add(new(
                $"The app binds a capability it already inherits bound from its suite ({problem.Path}). An inherited binding is never changed in the app, so the app can't use a different adapter for it.",
                problem.Path,
                [
                    new(DropBinding, "The app uses the adapter the suite binds. No cost; anything the app's adapter did differently is lost."),
                    new("Propose the binding to the suite as a suite-level Change", "Every app moves to the adapter, once the suite's gate approves it. More effort, and the adapter's cost and terms apply suite-wide."),
                    new("Move the app to a suite of its own", "The app can bind what it likes, but stops inheriting the suite's rules and roles. Most effort, and the app's owner keeps it in step by hand."),
                ],
                DropBinding));
        }

        var copyCodes = new HashSet<string>(StringComparer.Ordinal) { "copy-changed", "copy-unlisted", "copy-missing", "stamp-tampered" };
        foreach (var group in problems.Where(p => copyCodes.Contains(p.Code) && p.Path is not null && p.Path.Contains(AppContract.InheritedFolder, StringComparison.Ordinal)).GroupBy(p => p.Path![..(p.Path!.IndexOf(AppContract.InheritedFolder, StringComparison.Ordinal) + AppContract.InheritedFolder.Length)], StringComparer.Ordinal))
        {
            informers.Add(new(
                $"The inherited copy in {group.Key}/ doesn't match its stamp: {string.Join(", ", group.Select(p => p.Path))}. The copy is never edited by hand, so the app can't be trusted to follow its suite until it matches.",
                group.Key,
                [
                    new(PutBack, "The copy matches its stamp again, from the app's own recorded history. No cost; any edit made to it is lost."),
                    new("Propose the edits to the suite as a suite-level Change", "If the suite approves them, the app takes the new version, copy and stamp together. Takes longest, and needs the suite's approval."),
                    new("Move the edits into the app's own folders under new ids", "The app keeps them as its own, and puts the copy back. Little effort; the app's owner looks after them from then on."),
                ],
                PutBack));
        }

        return informers;
    }
}

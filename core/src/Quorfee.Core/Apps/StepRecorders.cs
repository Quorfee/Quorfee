// SPDX-FileCopyrightText: 2026 David Billingham (Quorfee)
//
// SPDX-License-Identifier: MPL-2.0

using Quorfee.Core.Governance;
using Quorfee.Core.Repositories;
using Quorfee.Core.Suites;

namespace Quorfee.Core.Apps;

/// <summary>Records a Change or decision step through a repository adapter, in the repository at a folder.</summary>
/// <param name="adapter">The repository adapter.</param>
/// <param name="repository">The repository's folder, where the adapter runs.</param>
/// <param name="prefix">Where the step's root is inside that repository, such as <c>apps/first-app/</c>, or empty.</param>
public sealed class AdapterStepRecorder(RepositoryAdapter adapter, string repository, string prefix) : IStepRecorder
{
    /// <inheritdoc/>
    public string Name => adapter.Id;

    /// <inheritdoc/>
    public StepRecorded Record(IReadOnlyList<RecordedFile> files, string by, string why)
    {
        var recorded = adapter.Record(repository, RepositoryActor.Person(by), why, [.. files.Select(f => new RepositoryFileChange(prefix + f.Path, f.Content))]);
        return new(recorded.Done, recorded.Done ? null : SuiteHistory.Why(recorded), [.. recorded.Informers.Select(i => i.ToString())]);
    }
}

/// <summary>
/// The Change control for a suite or app repository, recording each step through the repository adapter the suite
/// binds (M2-07.T5): in the suite repository for the suite and the apps inside it, and in its own repository for a
/// standalone app.
/// </summary>
public static class StepRecorders
{
    /// <summary>
    /// Makes the <see cref="ChangeControl"/> for the repository at <paramref name="root"/>, with the catalogue it
    /// inherits and a recorder when the suite binds a repository adapter. Null, with <paramref name="refusal"/>, when the
    /// bound adapter isn't installed: a step then isn't taken, since its history couldn't be kept.
    /// </summary>
    public static ChangeControl? Control(string root, IReadOnlyList<InstalledAdapter> installed, out SuiteProblem? refusal, Func<DateTimeOffset>? clock = null)
    {
        root = Path.TrimEndingDirectorySeparator(Path.GetFullPath(root));
        refusal = null;
        var (bound, repository, prefix) = Binding(root);
        IStepRecorder? recorder = null;
        if (bound is not null)
        {
            var adapter = installed.FirstOrDefault(a => a.Package.Id == bound);
            if (adapter is null)
            {
                refusal = new("adapter-not-installed", null, $"The suite binds the repository adapter {bound}, which isn't installed here, so the step's history couldn't be kept. Install it beside quorfee, or name its folder with --adapters.");
                return null;
            }

            recorder = new AdapterStepRecorder(adapter.Open(), repository, prefix);
        }

        return new ChangeControl(root, clock) { CatalogueRoot = SuiteUpdates.CatalogueRootFor(root), Recorder = recorder };
    }

    // The adapter a repository's steps are recorded through, the repository's folder, and where the root is inside it.
    private static (string? Bound, string Repository, string Prefix) Binding(string root)
    {
        if (File.Exists(Path.Combine(root, SuiteContract.FileName)))
        {
            return (new SuiteRepository(root).BoundAdapter(), root, "");
        }

        if (!File.Exists(Path.Combine(root, AppContract.FileName)))
        {
            return (null, root, "");
        }

        return SuiteUpdates.InsideSuite(root) is { } suite
            ? (new SuiteRepository(suite).BoundAdapter(), suite, $"{AppContract.AppsFolder}/{Path.GetFileName(root.TrimEnd(Path.DirectorySeparatorChar))}/")
            : (RepositoryCheck.AppBinding(root), root, "");
    }
}

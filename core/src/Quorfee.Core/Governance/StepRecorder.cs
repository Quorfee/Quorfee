// SPDX-FileCopyrightText: 2026 David Billingham (Quorfee)
//
// SPDX-License-Identifier: MPL-2.0

namespace Quorfee.Core.Governance;

/// <summary>One file a step records: its path from the repository's root, and its content, or null when it is gone.</summary>
public sealed record RecordedFile(string Path, byte[]? Content);

/// <summary>What recording a step came to.</summary>
/// <param name="Done">Whether it was recorded.</param>
/// <param name="Reason">Why not, when it wasn't.</param>
/// <param name="Informers">What the recorder asks whoever took the step to know.</param>
public sealed record StepRecorded(bool Done, string? Reason, IReadOnlyList<string> Informers);

/// <summary>
/// Records a Change or decision step's files as one change in the repository's history: in Quorfee, through the
/// repository adapter the suite binds (M2-07.T5). Governance knows nothing of adapters; whoever makes the
/// <see cref="ChangeControl"/> gives it one.
/// </summary>
public interface IStepRecorder
{
    /// <summary>What records the step, as notices name it, such as a repository adapter's id.</summary>
    string Name { get; }

    /// <summary>Records <paramref name="files"/>, as they now are, as one change by <paramref name="by"/>.</summary>
    StepRecorded Record(IReadOnlyList<RecordedFile> files, string by, string why);
}

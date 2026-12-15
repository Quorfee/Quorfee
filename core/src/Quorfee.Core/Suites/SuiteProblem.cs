// SPDX-FileCopyrightText: 2026 David Billingham (Quorfee)
//
// SPDX-License-Identifier: MPL-2.0

using Quorfee.Core.Bundles;

namespace Quorfee.Core.Suites;

/// <summary>Something wrong with a suite repository or a step on it, in Quorfee's own terms (ADR 0001, rule 4).</summary>
/// <param name="Code">A stable, machine-readable code, such as <c>suite-missing</c>.</param>
/// <param name="Path">The file it concerns, relative to the repository, when there is one.</param>
/// <param name="Message">What is wrong, in plain words.</param>
public sealed record SuiteProblem(string Code, string? Path, string Message)
{
    /// <summary>A bundle problem, with its path made relative to the repository rather than to the bundle.</summary>
    public static SuiteProblem From(BundleProblem problem) =>
        new(problem.Code, problem.Path is null ? null : $"{BundleContract.InstallFolder}/{problem.Path}", problem.Message);

    public override string ToString() => Path is null ? $"{Code}: {Message}" : $"{Code}: {Path}: {Message}";
}

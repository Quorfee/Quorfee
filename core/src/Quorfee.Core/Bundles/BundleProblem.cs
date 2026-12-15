// SPDX-FileCopyrightText: 2026 David Billingham (Quorfee)
//
// SPDX-License-Identifier: MPL-2.0

namespace Quorfee.Core.Bundles;

/// <summary>
/// Something wrong with a bundle or an installation, in Quorfee's own terms (ADR 0001, rule 4).
/// </summary>
/// <param name="Code">A stable, machine-readable code, such as <c>file-changed</c>.</param>
/// <param name="Path">The file it concerns, relative to the bundle's root, when there is one.</param>
/// <param name="Message">What is wrong, in plain words.</param>
public sealed record BundleProblem(string Code, string? Path, string Message)
{
    public override string ToString() => Path is null ? $"{Code}: {Message}" : $"{Code}: {Path}: {Message}";
}

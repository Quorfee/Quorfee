// SPDX-FileCopyrightText: 2026 David Billingham (Quorfee)
//
// SPDX-License-Identifier: MPL-2.0

namespace Quorfee.Core.Requirements;

/// <summary>Something wrong with an app's requirements, in Quorfee's own terms (ADR 0001, rule 4).</summary>
/// <param name="Code">A stable, machine-readable code, such as <c>unknown-rule</c>.</param>
/// <param name="Path">The document it concerns, when there is one.</param>
/// <param name="Line">The line of that document, counted from 1, when there is one.</param>
/// <param name="Message">What is wrong, in plain words.</param>
public sealed record RequirementsProblem(string Code, string? Path, int? Line, string Message)
{
    internal static RequirementsProblem At(string code, RequirementsPlace? place, string message) =>
        new(code, place?.Path, place?.Line, message);

    public override string ToString() => (Path, Line) switch
    {
        (null, _) => $"{Code}: {Message}",
        (_, null) => $"{Code}: {Path}: {Message}",
        _ => $"{Code}: {Path}:{Line}: {Message}",
    };
}

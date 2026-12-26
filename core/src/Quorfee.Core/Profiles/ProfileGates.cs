// SPDX-FileCopyrightText: 2026 David Billingham (Quorfee)
//
// SPDX-License-Identifier: MPL-2.0

using Quorfee.Core.Suites;

namespace Quorfee.Core.Profiles;

/// <summary>
/// Whether someone holds a gate's responsibility, as the profile says (contracts/profile, rule 8): those the profile's
/// <c>gates</c> lists for it, or else the owner. A profile that isn't set up, or names no owner, can't say.
/// </summary>
public static class ProfileGates
{
    /// <summary>The profile in force where a gate's catalogue is read from, or null when there is none to read.</summary>
    public static Profile? InForce(string catalogueRoot)
    {
        var path = Path.Combine(catalogueRoot, PlaceholderProfileInterview.FileName);

        // The path is fixed, inside the repository the person running Quorfee chose, so this isn't traversal.
        return File.Exists(path) ? ProfileText.Read(File.ReadAllText(path), []) : null; // nosemgrep
    }

    /// <summary>
    /// Checks that <paramref name="by"/> holds <paramref name="gate"/>. Returns a refusal when the profile says they
    /// don't; null otherwise, with a notice when the profile can't say.
    /// </summary>
    public static SuiteProblem? Check(string catalogueRoot, string by, string gate, string what, out string? notice)
    {
        notice = null;
        var profile = InForce(catalogueRoot);
        if (profile is not { IsSetUp: true, Owner: not null })
        {
            notice = profile is { IsSetUp: true }
                ? $"Quorfee can't check that {by} holds {gate}: the profile is {profile.Format}, which doesn't name its owner. Moving it to {Profile.Format2} lets it."
                : $"Quorfee can't check that {by} holds {gate}: the profile isn't set up yet, so it doesn't say who holds each responsibility.";
            return null;
        }

        if (profile.Holds(by, gate))
        {
            return null;
        }

        var holders = profile.HoldersOf(gate);
        var who = holders.Count == 0 ? "nobody" : string.Join(" or ", holders.Select(h => h.ToString()));
        return new("not-gate-holder", PlaceholderProfileInterview.FileName, $"{by} doesn't hold {gate}, so they can't {what}: the profile gives it to {who}. Ask them, or change who holds it through a Change to the profile.");
    }
}

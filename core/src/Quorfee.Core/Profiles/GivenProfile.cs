// SPDX-FileCopyrightText: 2026 David Billingham (Quorfee)
//
// SPDX-License-Identifier: MPL-2.0

using Quorfee.Core.Suites;

namespace Quorfee.Core.Profiles;

/// <summary>
/// The setup interview answered elsewhere, such as in a chat with an AI tool that asked the flow's questions, and given
/// as a whole profile through <c>profile.set</c> (interview contract, decision 10). It writes the profile, in the
/// canonical form, when the profile isn't set up yet, the profile is valid and set up, and it keeps every binding
/// already there (profile contract, rule 5). Otherwise it writes nothing, and its notices say why.
/// </summary>
/// <param name="document">The whole profile, as profile.md would hold it.</param>
public sealed class GivenProfile(string document) : IProfileInterview
{
    /// <inheritdoc/>
    public ProfileInterviewResult Start(string repositoryRoot)
    {
        var file = Path.Combine(repositoryRoot, ProfileText.FileName);

        // The file name is fixed, inside the repository the tool server works on, so this isn't traversal.
        var currentText = File.Exists(file) ? File.ReadAllText(file) : null; // nosemgrep
        var state = PlaceholderProfileInterview.StateOf(repositoryRoot);
        if (state == ProfileState.SetUp)
        {
            return new(state, ["The profile is set up already, so it changes only through a Change."]);
        }

        var problems = new List<string>();
        var profile = ProfileText.Read(document, problems);
        if (profile is null)
        {
            return new(state, [$"The profile given can't be read: {string.Join(" ", problems)}"]);
        }

        if (profile.Format != Profile.Format2 || !profile.IsSetUp)
        {
            return new(state, [$"The profile given must be {Profile.Format2}, and set up, with `interview`, to set up the suite's profile."]);
        }

        var bound = currentText is null ? new Dictionary<string, string>() : ProfileBindings.Read(currentText);
        var dropped = bound.Where(b => !profile.Adapters.TryGetValue(b.Key, out var id) || id != b.Value).Select(b => $"{b.Key} ({b.Value})").ToList();
        if (dropped.Count > 0)
        {
            return new(state, [$"The profile given doesn't keep the bindings the suite already has: {string.Join(", ", dropped)}. Keep them as they are: choosing another adapter for a bound capability is a Change."]);
        }

        var found = ProfileRules.Check(profile, repositoryRoot);
        if (found.Count > 0)
        {
            return new(state, [.. found.Select(p => p.Message)]);
        }

        // As above, the file name is fixed, so this isn't traversal.
        File.WriteAllText(file, ProfileText.Render(profile, ProfileText.BodyOf(document))); // nosemgrep
        return new(ProfileState.SetUp, []);
    }
}

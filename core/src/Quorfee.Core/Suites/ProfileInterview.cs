// SPDX-FileCopyrightText: 2026 David Billingham (Quorfee)
//
// SPDX-License-Identifier: MPL-2.0

namespace Quorfee.Core.Suites;

/// <summary>Whether a suite's profile is set up.</summary>
public enum ProfileState
{
    /// <summary>There is no <c>profile.md</c>.</summary>
    Missing,

    /// <summary>There is a <c>profile.md</c>, but it is the placeholder: it has no front matter.</summary>
    NotSetUp,

    /// <summary>There is a <c>profile.md</c> with front matter.</summary>
    SetUp,
}

/// <summary>
/// The profile interview, which <c>quorfee init</c> starts once the suite repository is made (M1-02.R1). The setup
/// interview engine (M2-01) implements it. Until then, <see cref="PlaceholderProfileInterview"/> does.
/// </summary>
public interface IProfileInterview
{
    /// <summary>Starts the interview in a suite repository, and says what state the profile is left in.</summary>
    ProfileState Start(string repositoryRoot);
}

/// <summary>Writes a placeholder <c>profile.md</c> that says the profile isn't set up yet, unless one is there.</summary>
public sealed class PlaceholderProfileInterview : IProfileInterview
{
    /// <summary>The profile's file name, at the root of a suite repository (ADR 0009).</summary>
    public const string FileName = "profile.md";

    // No front matter, so nothing reads the placeholder as a profile.
    internal const string Placeholder =
        "# Profile\n\n" +
        "Not set up yet. Quorfee's setup interview will write the owner's profile here: how the suite is governed, " +
        "who fills each role, who holds each gate's responsibility, and which technology adapters the suite uses.\n";

    public ProfileState Start(string repositoryRoot)
    {
        var path = Path.Combine(repositoryRoot, FileName);
        if (!File.Exists(path))
        {
            using var file = new FileStream(path, FileMode.CreateNew, FileAccess.Write);
            file.Write(System.Text.Encoding.UTF8.GetBytes(Placeholder));
        }

        return StateOf(repositoryRoot);
    }

    /// <summary>The state of the profile in a suite repository.</summary>
    public static ProfileState StateOf(string repositoryRoot)
    {
        var path = Path.Combine(repositoryRoot, FileName);
        if (!File.Exists(path))
        {
            return ProfileState.Missing;
        }

        // The folder is the suite repository the person running Quorfee chose, and the file name is fixed, so
        // this isn't traversal.
        return FrontMatter.StartsWithFence(File.ReadAllText(path)) ? ProfileState.SetUp : ProfileState.NotSetUp; // nosemgrep
    }
}

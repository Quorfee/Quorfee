// SPDX-FileCopyrightText: 2026 David Billingham (Quorfee)
//
// SPDX-License-Identifier: MPL-2.0

namespace Quorfee.Core.Suites;

/// <summary>Whether a suite's profile is set up.</summary>
public enum ProfileState
{
    /// <summary>There is no <c>profile.md</c>.</summary>
    Missing,

    /// <summary>
    /// There is a <c>profile.md</c>, but the setup interview hasn't written it: it is the placeholder, or holds only
    /// the bindings <c>quorfee init</c> provisioned with.
    /// </summary>
    NotSetUp,

    /// <summary>There is a <c>profile.md</c> the setup interview wrote: its front matter has an <c>interview</c> field.</summary>
    SetUp,
}

/// <summary>What starting the profile interview left: the profile's state, and anything the owner should know.</summary>
public sealed record ProfileInterviewResult(ProfileState State, IReadOnlyList<string> Notices);

/// <summary>
/// The profile interview, which <c>quorfee init</c> starts once the suite repository is made (M1-02.R1). The setup
/// interview (<see cref="Quorfee.Core.Interview.SetupInterview"/>, M2-01) implements it when there is someone to ask.
/// When there isn't, <see cref="PlaceholderProfileInterview"/> does.
/// </summary>
public interface IProfileInterview
{
    /// <summary>Starts the interview in a suite repository, and says what state the profile is left in.</summary>
    ProfileInterviewResult Start(string repositoryRoot);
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

    public ProfileInterviewResult Start(string repositoryRoot)
    {
        WritePlaceholder(repositoryRoot);
        return new(StateOf(repositoryRoot), []);
    }

    /// <summary>Writes the placeholder, unless there is a <c>profile.md</c> already.</summary>
    public static void WritePlaceholder(string repositoryRoot)
    {
        var path = Path.Combine(repositoryRoot, FileName);
        if (!File.Exists(path))
        {
            using var file = new FileStream(path, FileMode.CreateNew, FileAccess.Write);
            file.Write(System.Text.Encoding.UTF8.GetBytes(Placeholder));
        }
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
        return ProfileBindings.IsSetUp(File.ReadAllText(path)) ? ProfileState.SetUp : ProfileState.NotSetUp; // nosemgrep
    }
}

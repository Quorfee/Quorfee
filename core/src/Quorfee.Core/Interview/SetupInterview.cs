// SPDX-FileCopyrightText: 2026 David Billingham (Quorfee)
//
// SPDX-License-Identifier: MPL-2.0

using Quorfee.Core.Suites;

namespace Quorfee.Core.Interview;

/// <summary>
/// The setup interview (M2-01): reads the flow from the suite's installed bundle, puts its questions to the owner,
/// and writes the answers as <c>profile.md</c>. A profile that is already set up is left as it is: changing one is
/// a Change. If the flow can't be read, or the owner stops part-way, nothing is written but the placeholder, and the
/// owner is told why.
/// </summary>
/// <param name="asker">Whoever puts the questions to the owner.</param>
/// <param name="adapters">The adapters installed, which the interview offers.</param>
/// <param name="workflows">The workflow patterns installed, which the interview offers.</param>
/// <param name="owner">Who answers, as the profile will name them: the owner, who holds every gate until the profile says otherwise.</param>
public sealed class SetupInterview(IInterviewAsker asker, IAdapterCatalogue adapters, IWorkflowCatalogue workflows, string owner) : IProfileInterview
{
    /// <summary>The notice when the profile is already set up.</summary>
    public const string AlreadySetUp = "The profile is already set up, so the setup interview didn't run. Changing the profile is a Change.";

    /// <summary>The notice when there is a <c>profile.md</c> that the interview didn't write, which it never overwrites.</summary>
    public const string NotOurs = "There is a profile.md that isn't Quorfee's placeholder, so the setup interview didn't run, to keep from overwriting it. Move it aside and run quorfee interview to answer the setup interview.";

    /// <summary>Whether there is a <c>profile.md</c> that is neither set up nor Quorfee's placeholder.</summary>
    public static bool HoldsSomethingElse(string repositoryRoot)
    {
        var profile = Path.Combine(repositoryRoot, PlaceholderProfileInterview.FileName);

        // The folder is the suite repository the person running Quorfee chose, and the file name is fixed, so this
        // isn't traversal.
        if (!File.Exists(profile))
        {
            return false;
        }

        // As above.
        var text = File.ReadAllText(profile); // nosemgrep
        return text != PlaceholderProfileInterview.Placeholder && !ProfileBindings.IsBindingsOnly(text);
    }

    public ProfileInterviewResult Start(string repositoryRoot)
    {
        if (PlaceholderProfileInterview.StateOf(repositoryRoot) == ProfileState.SetUp)
        {
            return new(ProfileState.SetUp, [AlreadySetUp]);
        }

        var profile = Path.Combine(repositoryRoot, PlaceholderProfileInterview.FileName);
        if (HoldsSomethingElse(repositoryRoot))
        {
            return new(PlaceholderProfileInterview.StateOf(repositoryRoot), [NotOurs]);
        }

        var path = Path.Combine(repositoryRoot, InterviewFlow.SetupPath);
        var problems = new List<string>();

        // The path is fixed, inside the suite repository the person running Quorfee chose, so this isn't traversal.
        var flow = File.Exists(path) ? InterviewFlow.Read(File.ReadAllText(path), problems) : null; // nosemgrep
        if (flow is null)
        {
            PlaceholderProfileInterview.WritePlaceholder(repositoryRoot);
            var why = problems.Count == 0
                ? $"The installed bundle has no setup interview ({InterviewFlow.SetupPath}), so the interview didn't run."
                : $"The installed bundle's setup interview ({InterviewFlow.SetupPath}) can't be read, so the interview didn't run: {string.Join(" ", problems)}";
            return new(PlaceholderProfileInterview.StateOf(repositoryRoot), [why]);
        }

        // The bindings quorfee init provisioned with are kept (the profile contract's rule 5): their questions aren't
        // asked, since choosing another adapter for one of them is a Change.
        // As above: a fixed file name in the chosen suite repository.
        var kept = File.Exists(profile) ? ProfileBindings.Read(File.ReadAllText(profile)) : new Dictionary<string, string>(); // nosemgrep
        InterviewRecord record;
        try
        {
            record = new InterviewEngine(adapters, workflows).Run(flow, asker, kept);
        }
        catch (InterviewStoppedException e)
        {
            PlaceholderProfileInterview.WritePlaceholder(repositoryRoot);
            return new(PlaceholderProfileInterview.StateOf(repositoryRoot), [$"{e.Message} Nothing was saved."]);
        }

        var notices = flow.Questions
            .Where(q => q.Answer.Kind == AnswerKind.Adapter && q.Answer.Capability is { } c && kept.ContainsKey(c))
            .Select(q => $"The suite repository was made with {kept[q.Answer.Capability!]}, so it stays the profile's {q.Answer.Capability} adapter, and I didn't ask \"{q.Ask}\". Choosing another is a Change that moves the whole history.")
            .ToList();
        var capabilities = flow.Questions.Where(q => q.Answer.Capability is not null).ToDictionary(q => q.Id, q => q.Answer.Capability!, StringComparer.Ordinal);

        // As above: a fixed file name in the chosen suite repository.
        File.WriteAllText(profile, ProfileDocument.Render(record, owner, kept, capabilities), new System.Text.UTF8Encoding(false)); // nosemgrep
        return new(ProfileState.SetUp, [.. record.Notices, .. notices]);
    }
}

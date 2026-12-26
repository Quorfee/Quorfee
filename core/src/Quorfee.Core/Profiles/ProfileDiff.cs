// SPDX-FileCopyrightText: 2026 David Billingham (Quorfee)
//
// SPDX-License-Identifier: MPL-2.0

namespace Quorfee.Core.Profiles;

/// <summary>
/// What differs between two profiles, in plain English, one sentence for each thing that changes (M2-02.R1). The
/// sentences follow the profile's own order: who it is for, the technology profile, the other answers, the plans,
/// the questions left to ask later, the gates, and how the profile itself is changed.
/// </summary>
public static class ProfileDiff
{
    /// <summary>The sentence when nothing differs.</summary>
    public const string Nothing = "Nothing in the profile changes.";

    /// <summary>The differences, in plain English. One sentence, <see cref="Nothing"/>, when there are none.</summary>
    public static IReadOnlyList<string> Describe(Profile before, Profile after)
    {
        var lines = new List<string>();
        if (before.Format != after.Format)
        {
            lines.Add($"The profile moves from format {before.Format} to {after.Format}.");
        }

        if (before.Interview != after.Interview)
        {
            lines.Add(after.Interview is null ? "The profile is no longer set up by an interview." : before.Interview is null ? $"The setup interview ({after.Interview}) sets the profile up." : $"The profile is now from the interview {after.Interview}, not {before.Interview}.");
        }

        Changed(lines, "The owner type", before.OwnerType, after.OwnerType);
        Changed(lines, "The owner", before.Owner, after.Owner);

        foreach (var capability in before.Adapters.Keys.Union(after.Adapters.Keys).Order(StringComparer.Ordinal))
        {
            var had = before.Adapters.TryGetValue(capability, out var a) ? a : null;
            var has = after.Adapters.TryGetValue(capability, out var b) ? b : null;
            if (had == has)
            {
                continue;
            }

            lines.Add(had is null ? $"The {capability} adapter is now {has}." : has is null ? $"No adapter is chosen for {capability} any more (it was {had})." : $"The {capability} adapter changes from {had} to {has}.");
        }

        var questions = before.Answers.Select(x => x.Key).Union(after.Answers.Select(x => x.Key)).ToList();
        foreach (var question in questions)
        {
            var had = before.Answers.FirstOrDefault(x => x.Key == question).Value;
            var has = after.Answers.FirstOrDefault(x => x.Key == question).Value;
            if (Equals(had, has))
            {
                continue;
            }

            lines.Add(had is null ? $"The answer to {question} is now {Say(has!)}." : has is null ? $"The answer to {question} is taken away (it was {Say(had)})." : $"The answer to {question} changes from {Say(had)} to {Say(has)}.");
        }

        foreach (var p in before.Planned.Where(p => !after.Planned.Any(q => q.Question == p.Question && q.Option == p.Option)))
        {
            lines.Add($"{p.Option} is no longer planned for {p.Question}.");
        }

        foreach (var p in after.Planned)
        {
            var was = before.Planned.FirstOrDefault(q => q.Question == p.Question && q.Option == p.Option);
            if (was is null)
            {
                lines.Add($"{p.Option} is planned for {p.Question}, {When(p.ProposeAt)}.");
            }
            else if (was.ProposeAt != p.ProposeAt)
            {
                lines.Add($"{p.Option}, planned for {p.Question}, is now proposed {(p.ProposeAt is null ? "when asked later" : $"\"{p.ProposeAt}\"")} rather than {(was.ProposeAt is null ? "when asked later" : $"\"{was.ProposeAt}\"")}.");
            }
        }

        foreach (var q in after.AskLater.Except(before.AskLater))
        {
            lines.Add($"{q} is left to ask later.");
        }

        foreach (var q in before.AskLater.Except(after.AskLater))
        {
            lines.Add($"{q} is no longer left to ask later.");
        }

        foreach (var gate in before.Gates.Select(g => g.Key).Union(after.Gates.Select(g => g.Key)))
        {
            var had = before.Gates.FirstOrDefault(g => g.Key == gate).Value;
            var has = after.Gates.FirstOrDefault(g => g.Key == gate).Value;
            if (had is not null && has is not null && had.SequenceEqual(has))
            {
                continue;
            }

            lines.Add(had is null ? $"{gate} is now held by {Join(has!)}, rather than the owner." : has is null ? $"{gate} is held by the owner again, rather than {Join(had)}." : $"{gate} is now held by {Join(has)}, rather than {Join(had)}.");
        }

        var approvalBefore = before.Approval;
        var approvalAfter = after.Approval;
        if (approvalBefore.NeedsApproval != approvalAfter.NeedsApproval)
        {
            lines.Add(approvalAfter.NeedsApproval
                ? $"A change to the profile now waits for approval by whoever holds {approvalAfter.EffectiveGate}."
                : $"A change to the profile no longer waits for approval: it is recorded and approved as it is proposed, by whoever holds {approvalAfter.EffectiveGate}.");
        }
        else if (approvalBefore.EffectiveGate != approvalAfter.EffectiveGate)
        {
            lines.Add($"A change to the profile is now approved through {approvalAfter.EffectiveGate}, not {approvalBefore.EffectiveGate}.");
        }

        return lines.Count == 0 ? [Nothing] : lines;
    }

    private static void Changed(List<string> lines, string what, string? had, string? has)
    {
        if (had != has)
        {
            lines.Add(had is null ? $"{what} is now {has}." : has is null ? $"{what} is taken away (it was {had})." : $"{what} changes from {had} to {has}.");
        }
    }

    private static string Say(ProfileAnswer answer) => answer.Ids is { } ids ? Join(ids) : $"\"{answer.Text}\"";

    private static string When(string? proposeAt) => proposeAt is null ? "with when to propose it left to ask later" : $"to propose \"{proposeAt}\"";

    private static string Join(IReadOnlyList<GateHolder> holders) => Join(holders.Select(h => h.ToString()).ToList());

    private static string Join(IReadOnlyList<string> items) => items.Count switch
    {
        0 => "nothing",
        1 => items[0],
        _ => string.Join(", ", items.Take(items.Count - 1)) + " and " + items[^1],
    };
}

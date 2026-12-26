// SPDX-FileCopyrightText: 2026 David Billingham (Quorfee)
//
// SPDX-License-Identifier: MPL-2.0

using Quorfee.Core.Profiles;

namespace Quorfee.Core.Interview;

/// <summary>
/// Writes an interview's record as <c>profile.md</c> (contracts/profile, format profile/2): the owner type, the owner,
/// the adapter chosen for each capability, the other answers, the options planned for later, and the questions left
/// to ask later. Technology answers are recorded here as adapters, and nowhere else (M2-01.R3).
/// </summary>
public static class ProfileDocument
{
    /// <summary>The profile's format.</summary>
    public const string Format = Profile.Format2;

    /// <summary>The body under the front matter, for people.</summary>
    public const string Body = ProfileText.Body;

    /// <summary>
    /// Renders the record as a profile document, owned by <paramref name="owner"/>. <paramref name="kept"/> are bindings
    /// already in the profile, which <c>quorfee init</c> provisioned with: they are kept, and a question for one of their
    /// capabilities, whose id <paramref name="capabilities"/> maps to it, is neither answered again nor left to ask later.
    /// </summary>
    public static string Render(InterviewRecord record, string owner, IReadOnlyDictionary<string, string>? kept = null, IReadOnlyDictionary<string, string>? capabilities = null) =>
        ProfileText.Render(From(record, owner, kept, capabilities));

    /// <summary>The profile an interview's record makes, as <see cref="Render"/> writes it.</summary>
    public static Profile From(InterviewRecord record, string owner, IReadOnlyDictionary<string, string>? kept = null, IReadOnlyDictionary<string, string>? capabilities = null)
    {
        kept ??= new Dictionary<string, string>();
        bool Bound(string questionId) => capabilities is not null && capabilities.TryGetValue(questionId, out var c) && kept.ContainsKey(c);
        var adapters = new SortedDictionary<string, string>(kept.ToDictionary(), StringComparer.Ordinal);
        foreach (var a in record.Answers.Where(a => a.Kind == AnswerKind.Adapter && !kept.ContainsKey(a.Capability!)))
        {
            adapters[a.Capability!] = a.Values[0];
        }

        return new Profile
        {
            Format = Format,
            Interview = record.FlowId,
            OwnerType = record.OwnerType,
            Owner = owner,
            Adapters = adapters,
            Answers = [.. record.Answers
                .Where(a => a.Kind != AnswerKind.Adapter && a.QuestionId != record.Answers[0].QuestionId)
                .Select(a => new KeyValuePair<string, ProfileAnswer>(a.QuestionId, a.Kind == AnswerKind.Text ? ProfileAnswer.Words(a.Values[0]) : new ProfileAnswer(a.Values, null)))],
            Planned = [.. record.Planned.Select(p => new ProfilePlanned(p.QuestionId, p.Option, p.ProposeAt))],
            AskLater = [.. record.AskLater.Where(q => !Bound(q))],
        };
    }
}

// SPDX-FileCopyrightText: 2026 David Billingham (Quorfee)
//
// SPDX-License-Identifier: MPL-2.0

using System.Text;
using Quorfee.Core.Suites;

namespace Quorfee.Core.Interview;

/// <summary>
/// Writes an interview's record as <c>profile.md</c> (contracts/profile, format profile/1, provisional until M2-02):
/// the owner type, the adapter chosen for each capability, the other answers, the options planned for later, and the
/// questions left to ask later. Technology answers are recorded here as adapters, and nowhere else (M2-01.R3).
/// </summary>
public static class ProfileDocument
{
    /// <summary>The profile's format.</summary>
    public const string Format = "profile/1";

    /// <summary>The body under the front matter, for people.</summary>
    public const string Body =
        "# Profile\n\n" +
        "The owner's answers to Quorfee's setup interview: who the suite is for, the adapter chosen for each capability, " +
        "and the other suite-level choices. Change it only through a Change.\n";

    /// <summary>
    /// Renders the record as a profile document. <paramref name="kept"/> are bindings already in the profile, which
    /// <c>quorfee init</c> provisioned with: they are kept, and a question for one of their capabilities, whose id
    /// <paramref name="capabilities"/> maps to it, is neither answered again nor left to ask later.
    /// </summary>
    public static string Render(InterviewRecord record, IReadOnlyDictionary<string, string>? kept = null, IReadOnlyDictionary<string, string>? capabilities = null)
    {
        kept ??= new Dictionary<string, string>();
        bool Bound(string questionId) => capabilities is not null && capabilities.TryGetValue(questionId, out var c) && kept.ContainsKey(c);
        var text = new StringBuilder("---\n");
        text.Append("format: ").Append(Format).Append('\n');
        text.Append("interview: ").Append(FrontMatter.Quote(record.FlowId)).Append('\n');
        text.Append("owner-type: ").Append(FrontMatter.Quote(record.OwnerType)).Append('\n');

        var adapters = new SortedDictionary<string, string>(kept.ToDictionary(), StringComparer.Ordinal);
        foreach (var a in record.Answers.Where(a => a.Kind == AnswerKind.Adapter && !kept.ContainsKey(a.Capability!)))
        {
            adapters[a.Capability!] = a.Values[0];
        }

        if (adapters.Count > 0)
        {
            text.Append("adapters:\n");
            foreach (var (capability, adapter) in adapters)
            {
                text.Append("  ").Append(capability).Append(": ").Append(FrontMatter.Quote(adapter)).Append('\n');
            }
        }

        var answers = record.Answers.Where(a => a.Kind != AnswerKind.Adapter && a.QuestionId != record.Answers[0].QuestionId).ToList();
        if (answers.Count > 0)
        {
            text.Append("answers:\n");
            foreach (var a in answers)
            {
                text.Append("  ").Append(a.QuestionId).Append(": ");
                text.Append(a.Kind == AnswerKind.Text ? FrontMatter.Quote(a.Values[0]) : List(a.Values)).Append('\n');
            }
        }

        if (record.Planned.Count > 0)
        {
            text.Append("planned:\n");
            foreach (var p in record.Planned)
            {
                text.Append("  - question: ").Append(FrontMatter.Quote(p.QuestionId)).Append('\n');
                text.Append("    option: ").Append(FrontMatter.Quote(p.Option)).Append('\n');
                if (p.ProposeAt is not null)
                {
                    text.Append("    propose-at: ").Append(FrontMatter.Quote(p.ProposeAt)).Append('\n');
                }
            }
        }

        var askLater = record.AskLater.Where(q => !Bound(q)).ToList();
        if (askLater.Count > 0)
        {
            text.Append("ask-later: ").Append(List(askLater)).Append('\n');
        }

        return text.Append("---\n").Append(Body).ToString();
    }

    private static string List(IEnumerable<string> values) => "[" + string.Join(", ", values.Select(FrontMatter.Quote)) + "]";
}

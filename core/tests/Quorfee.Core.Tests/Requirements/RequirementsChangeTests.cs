// SPDX-FileCopyrightText: 2026 David Billingham (Quorfee)
//
// SPDX-License-Identifier: MPL-2.0

using Quorfee.Core.Requirements;
using static Quorfee.Core.Tests.Requirements.RequirementsReaderTests;

namespace Quorfee.Core.Tests.Requirements;

/// <summary>
/// M4-01.R5: a tightened rule with no clause for existing data is refused, with an informer listing the three options
/// (the shape of M4-01.V4, which whoever holds `verify-app`, not the builder, runs on both sample sets once M4-07 writes them).
/// </summary>
public sealed class RequirementsChangeTests
{
    private const string Clause = " Existing data it refuses is kept, and must be fixed when it is next changed.";

    private static RequirementsComparison Compare(string beforeRows, string afterRows, string beforeMore = "", string afterMore = "") =>
        RequirementsChange.Compare(Model(Document(beforeRows, beforeMore)), Model(Document(afterRows, afterMore)));

    [Fact]
    public void Finds_nothing_when_nothing_changed()
    {
        var example = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Contract", "requirements", "requirements.md"));

        var comparison = RequirementsChange.Compare(Model(example), Model(example));

        Assert.True(comparison.Accepted);
        Assert.Empty(comparison.Tightenings);
        Assert.Empty(comparison.ToJudge);
    }

    [Fact]
    public void Refuses_a_lowered_limit_with_no_clause_and_raises_an_informer_with_the_three_options()
    {
        var comparison = Compare(NameRow, "| item.name | Name | Text | Required. One line. At most 40 characters. |");

        Assert.False(comparison.Accepted);
        var problem = Assert.Single(comparison.Problems);
        Assert.Equal("tightened-without-clause", problem.Code);
        Assert.Equal(("doc1.md", 14), (problem.Path, problem.Line));
        var informer = Assert.Single(comparison.Informers);
        Assert.Equal("item.name/at-most-characters", informer.About);
        Assert.Contains("at most 40 characters, where it had 60", informer.Limit, StringComparison.Ordinal);
        Assert.Equal(["keep", "fix-at-next-change", "fix-on-upgrade"], informer.Options.Select(o => o.Choice));
        Assert.All(informer.Options, o => Assert.StartsWith("Existing data it refuses is ", o.Sentence, StringComparison.Ordinal));
    }

    [Theory]
    [InlineData(" Existing data it refuses is kept as it is.", "keep")]
    [InlineData(Clause, "fix-at-next-change")]
    [InlineData(" Existing data it refuses is fixed during the upgrade: each name is cut to 40 characters.", "fix-on-upgrade")]
    public void Accepts_a_lowered_limit_that_says_what_happens_to_existing_data(string clause, string then)
    {
        var comparison = Compare(NameRow, $"| item.name | Name | Text | Required. One line. At most 40 characters.{clause} |");

        Assert.True(comparison.Accepted);
        Assert.Empty(comparison.Informers);
        Assert.Equal(then, Assert.Single(comparison.Tightenings).ExistingData!.Then);
    }

    [Theory]
    [InlineData("| item.note | Note | Text | Optional. Can run over several lines. |", "| item.note | Note | Text | Can run over several lines. Required. |", "item.note/required")]
    [InlineData("| item.note | Note | Text | Optional. Can run over several lines. |", "| item.note | Note | Text | Optional. One line. |", "item.note/lines")]
    [InlineData("| item.note | Note | Text | Optional. Can run over several lines. |", "| item.note | Note | Text | Optional. Can run over several lines. At most 9 characters. |", "item.note/at-most-characters")]
    [InlineData("| item.count | Count | Whole number | Optional. |", "| item.count | Count | Whole number | Optional. Between 1 and 117. |", "item.count/between")]
    [InlineData("| item.count | Count | Whole number | Optional. Between 1 and 117. |", "| item.count | Count | Whole number | Optional. Between 2 and 117. |", "item.count/between")]
    [InlineData("| item.count | Count | Whole number | Optional. Between 1 and 117. |", "| item.count | Count | Whole number | Optional. Between 1 and 100. |", "item.count/between")]
    [InlineData("| item.weight | Weight | Number | Optional. Up to 2 decimal places. |", "| item.weight | Weight | Number | Optional. Up to 1 decimal place. |", "item.weight/decimal-places")]
    [InlineData("| item.code | Code | Text | Optional. One line. |", "| item.code | Code | Text | Optional. One line. No two the same. |", "item.code/no-two-the-same")]
    [InlineData("| item.code | Code | Text | Optional. One line. No two the same. |", "| item.code | Code | Text | Optional. One line. No two the same, ignoring upper and lower case. |", "item.code/no-two-the-same")]
    [InlineData("", "| item.code | Code | Text | One line. Required. |", "item.code/required")]
    public void Finds_each_tightening_the_core_finds_by_itself(string before, string after, string rule)
    {
        var comparison = Compare(Join(NameRow, before), Join(NameRow, after));

        Assert.Equal(rule, Assert.Single(comparison.Tightenings).Rule);
        Assert.Equal(rule, Assert.Single(comparison.Informers).About);

        var withClause = Compare(Join(NameRow, before), Join(NameRow, after[..^2] + Clause + " |"));
        Assert.True(withClause.Accepted, string.Join("\n", withClause.Problems));
    }

    [Theory]
    [InlineData("| item.count | Count | Whole number | Optional. Between 1 and 117. |", "| item.count | Count | Whole number | Optional. Between 0 and 200. |")]
    [InlineData("| item.count | Count | Whole number | Required. Between 1 and 117. |", "| item.count | Count | Whole number | Optional. |")]
    [InlineData("| item.note | Note | Text | Optional. One line. At most 9 characters. |", "| item.note | Note | Text | Optional. Can run over several lines. At most 90 characters. |")]
    [InlineData("| item.size | Size | One of: Small, Large | Required. |", "| item.size | Size | One of: Small, Medium, Large | Required. |")]
    [InlineData("", "| item.code | Code | Text | Optional. One line. No two the same. |")]
    public void Finds_nothing_tightened_when_a_rule_is_loosened_or_an_optional_detail_added(string before, string after) =>
        Assert.Empty(Compare(Join(NameRow, before), Join(NameRow, after)).Tightenings);

    [Fact]
    public void Finds_nothing_tightened_in_a_new_thing()
    {
        var comparison = Compare(NameRow, NameRow, afterMore: "\n### THING-box: Box\n\n| Id | Detail | Kind | Rules |\n|---|---|---|---|\n| box.name | Name | Text | Required. One line. At most 5 characters. |\n");

        Assert.Empty(comparison.Tightenings);
    }

    private const string Sizes = "| item.size | Size | One of: Small, Large, Huge | Required. |";

    private static string Size(string rest) => $"| item.size | Size | One of: Small, Large | Required.{rest} |";

    private const string Deactivated = " Huge is no longer offered, and ones that have it keep it.";
    private const string Archived = " Huge is archived, and ones that have it must be changed soon.";
    private const string Deleted = " Huge is deleted: during the upgrade, ones that have it become Large.";

    [Fact]
    public void Refuses_a_removed_choice_with_no_stage_and_raises_an_informer_with_the_three_stages()
    {
        var comparison = Compare(Join(NameRow, Sizes), Join(NameRow, Size("")));

        var problem = Assert.Single(comparison.Problems);
        Assert.Equal("tightened-without-clause", problem.Code);
        Assert.Contains("no longer offers Huge", problem.Message, StringComparison.Ordinal);
        var informer = Assert.Single(comparison.Informers);
        Assert.Equal(["deactivated", "archived", "deleted"], informer.Options.Select(o => o.Choice));
        Assert.Equal("deactivated", informer.Recommendation);
        Assert.StartsWith("Huge is no longer offered", informer.Options[0].Sentence, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(Deactivated, "deactivated")]
    [InlineData(Archived, "archived")]
    [InlineData(Deleted, "deleted")]
    public void Accepts_a_removed_choice_at_any_stage(string sentence, string stage)
    {
        var comparison = Compare(Join(NameRow, Sizes), Join(NameRow, Size(sentence)));

        Assert.True(comparison.Accepted, string.Join("\n", comparison.Problems));
        Assert.Equal(stage, Assert.Single(comparison.Tightenings).Stage);
    }

    [Theory]
    [InlineData(Deactivated, Archived, true)]
    [InlineData(Archived, Deleted, true)]
    [InlineData(Deactivated, Deleted, true)]
    [InlineData(Archived, Deactivated, false)]
    [InlineData(Deleted, Archived, false)]
    [InlineData(Deleted, "", true)]
    [InlineData(Archived, "", false)]
    [InlineData(Deactivated, "", false)]
    public void Moves_a_removed_choice_forward_only_and_keeps_its_sentence_until_it_is_deleted(string before, string after, bool accepted)
    {
        var comparison = Compare(Join(NameRow, Size(before)), Join(NameRow, Size(after)));

        Assert.Equal(accepted, comparison.Accepted);
        if (!accepted)
        {
            Assert.Contains(Assert.Single(comparison.Problems).Code, new[] { "stage-backwards", "removed-choice-dropped" });
        }
    }

    [Theory]
    [InlineData(Deactivated)]
    [InlineData(Archived)]
    [InlineData(Deleted)]
    public void Accepts_a_removed_choice_offered_again(string before) =>
        Assert.True(Compare(Join(NameRow, Size(before)), Join(NameRow, Sizes)).Accepted);

    [Theory]
    [InlineData("| item.size | Size | Text | Required. One line. |", "| item.size | Size | Whole number | Required. |", "changed its kind")]
    [InlineData("| item.box | Box | Links to Item | Optional. Removing a linked Item removes the link. |", "| item.box | Box | Link to Item | Optional. Removing a linked Item removes the link. |", "links to one Item where it linked to many")]
    public void Refuses_a_change_of_kind_with_no_clause_and_accepts_one_that_opens_the_rules(string before, string after, string what)
    {
        var comparison = Compare(Join(NameRow, before), Join(NameRow, after));

        var problem = Assert.Single(comparison.Problems);
        Assert.Equal("tightened-without-clause", problem.Code);
        Assert.Contains(what, problem.Message, StringComparison.Ordinal);
        Assert.Contains("first sentence of its Rules cell", Assert.Single(comparison.Informers).Limit, StringComparison.Ordinal);

        var cells = after.Split(" | ");
        cells[3] = "Existing data it refuses is kept as it is. " + cells[3];
        var withClause = Compare(Join(NameRow, before), Join(NameRow, string.Join(" | ", cells)));
        Assert.True(withClause.Accepted, string.Join("\n", withClause.Problems));
    }

    [Fact]
    public void Finds_nothing_tightened_when_a_whole_number_becomes_a_number() =>
        Assert.Empty(Compare(Join(NameRow, "| item.count | Count | Whole number | Optional. |"), Join(NameRow, "| item.count | Count | Number | Optional. Up to 1 decimal place. |")).Tightenings);

    [Fact]
    public void Asks_whoever_changed_a_rule_of_its_own_to_judge_it()
    {
        var comparison = Compare(
            NameRow,
            NameRow,
            "\n- **RULE-same:** Unchanged.\n- **RULE-changed:** Before.\n",
            "\n- **RULE-same:** Unchanged.\n- **RULE-changed:** After.\n- **RULE-new:** New.\n- **RULE-said:** New. Existing data it refuses is kept as it is.\n");

        Assert.True(comparison.Accepted);
        Assert.Equal(["RULE-changed", "RULE-new"], comparison.ToJudge);
    }

    private static string Join(string first, string second) => second.Length == 0 ? first : first + "\n" + second;
}

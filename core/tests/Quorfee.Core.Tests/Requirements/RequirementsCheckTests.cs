// SPDX-FileCopyrightText: 2026 David Billingham (Quorfee)
//
// SPDX-License-Identifier: MPL-2.0

using static Quorfee.Core.Tests.Requirements.RequirementsReaderTests;

namespace Quorfee.Core.Tests.Requirements;

/// <summary>
/// The rules the schema can't express (contracts/requirements/README.md), and M4-01.R3: rules are defined once, and
/// definitions say what, not how (the shape of M4-01.V3, which whoever holds `verify-app`, not the builder, runs on both sample sets once M4-07
/// writes them).
/// </summary>
public sealed class RequirementsCheckTests
{
    private const string Box = "\n### THING-box: Box\n\n| Id | Detail | Kind | Rules |\n|---|---|---|---|\n";

    [Theory]
    [InlineData("| item.name | Name | Text | Required. |", "lines-missing")]
    [InlineData("| item.weight | Weight | Number | Optional. |", "decimal-places-missing")]
    [InlineData("| item.name | Name | Text | Required. One line. No two the same. No two the same. |", "rule-twice")]
    [InlineData("| item.when | When | Date | Required. At most 3 characters. |", "rule-for-kind")]
    [InlineData("| item.code | Code | Text | Given by the app: who added it. Required. |", "given-by-app")]
    [InlineData("| item.by | By | Date | Given by the app: who added it. |", "given-by-app")]
    [InlineData("| item.at | At | Text | Given by the app: when it was added. |", "given-by-app")]
    [InlineData("| item.ref | Ref | Text | Given by the app, as RULE-missing says. |", "unknown-rule-id")]
    [InlineData("| item.count | Count | Whole number | Required. No two the same, ignoring upper and lower case. |", "ignoring-case")]
    [InlineData("| item.size | Size | One of: Small, Large | Required. Starts as Huge. People can choose otherwise. |", "starts-as")]
    [InlineData("| box.name | Name | Text | Required. One line. |", "detail-id")]
    [InlineData("| item.size | Size | One of: Small, Large | Required. Large is no longer offered, and ones that have it keep it. |", "removed-choice-offered")]
    [InlineData("| item.size | Size | One of: Small, Large | Required. Huge is no longer offered, and ones that have it keep it. Huge is archived, and ones that have it must be changed soon. |", "rule-twice")]
    public void Refuses_a_detail_that_breaks_a_rule_the_schema_cant_express(string row, string code)
    {
        var result = Read(Document(NameRow + "\n" + row));

        Assert.False(result.Accepted);
        Assert.Contains(result.Problems, p => p.Code == code);
    }

    [Fact]
    public void Refuses_two_things_with_one_name_and_an_id_used_twice()
    {
        var result = Read(Document(NameRow, "\n### THING-other: Item\n\n| Id | Detail | Kind | Rules |\n|---|---|---|---|\n| other.name | Name | Text | Optional. One line. |\n\n- **NEED-x:** One.\n- **NEED-x:** Two.\n"));

        Assert.Contains(result.Problems, p => p.Code == "name-twice");
        Assert.Contains(result.Problems, p => p.Code == "id-twice" && p.Message.StartsWith("NEED-x", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData("| box.item | Item | Link to Item | Required. |", "when-linked-removed-missing")]
    [InlineData("| box.item | Item | Link to Item | Required. Removing a linked Item removes the link. |", "required-link-unlinked")]
    public void Refuses_a_link_that_doesnt_say_what_removal_does(string row, string code)
    {
        var result = Read(Document(NameRow, Box + row + "\n"));

        Assert.Contains(result.Problems, p => p.Code == code);
    }

    [Theory]
    [InlineData("| box.item | Item | Links to Item | Required. Removing a linked Item removes the link. |")]
    [InlineData("| box.item | Item | Link to Item | Required. Removing a linked Item removes this too. |")]
    [InlineData("| box.item | Item | Link to Item | Optional. Removing a linked Item removes the link. |")]
    public void Accepts_a_link_that_says_what_removal_does(string row) =>
        Model(Document(NameRow, Box + row + "\n"));

    [Theory]
    [InlineData("### SCREEN-items: Items\n\n- Shows each item's name, which is at most 60 characters.\n", "rule-on-screen")]
    [InlineData("### SCREEN-items: Items\n\n- The name is required on this screen.\n", "rule-on-screen")]
    [InlineData("### SCREEN-items: Items\n\n- No two items on this screen have the same name.\n", "rule-on-screen")]
    [InlineData("### PERSON-keeper: Keeper\n\n- Can enter a count between 1 and 9.\n", "rule-on-person")]
    [InlineData("- **RULE-name-length:** An item's name is at most 60 characters.\n", "rule-repeated")]
    [InlineData("- **RULE-name-given:** Every item's name is required.\n", "rule-repeated")]
    public void Refuses_a_rule_defined_anywhere_but_once_in_the_definitions(string more, string code)
    {
        var result = Read(Document(NameRow, "\n" + more));

        Assert.False(result.Accepted);
        Assert.Contains(result.Problems, p => p.Code == code);
    }

    [Theory]
    [InlineData("- **RULE-unique:** Names are unique, enforced by the database.\n")]
    [InlineData("- **RULE-checked:** A name is checked on the server before it is saved.\n")]
    [InlineData("- **RULE-later:** Totals are worked out asynchronously.\n")]
    [InlineData("- **NEED-fast:** Lists are read from the cache.\n")]
    [InlineData("### SCREEN-items: Items\n\n- Checks the name with a regular expression.\n")]
    public void Refuses_requirements_that_say_how_a_rule_is_done(string more)
    {
        var result = Read(Document(NameRow, "\n" + more));

        Assert.Contains(result.Problems, p => p.Code == "says-how");
    }

    [Theory]
    [InlineData("- **RULE-box-size:** A box holds at most 12 items, and is weighed between 1 and 3 times a year.\n")]
    [InlineData("### SCREEN-items: Items\n\n- Shows every item's name, and lets a keeper search for text in it, ignoring upper and lower case.\n")]
    [InlineData("- **NEED-sign-in:** Signing in is OAuth 2.0 compliant.\n")]
    public void Accepts_statements_that_say_what_without_repeating_a_rule(string more) =>
        Model(Document(NameRow, "\n" + more));
}

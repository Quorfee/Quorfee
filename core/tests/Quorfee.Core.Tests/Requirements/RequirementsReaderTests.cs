// SPDX-FileCopyrightText: 2026 David Billingham (Quorfee)
//
// SPDX-License-Identifier: MPL-2.0

using System.Text.Json.Nodes;
using Quorfee.Core.Requirements;

namespace Quorfee.Core.Tests.Requirements;

public sealed class RequirementsReaderTests
{
    private static readonly string Examples = Path.Combine(AppContext.BaseDirectory, "Contract", "requirements");

    internal const string Front = "---\nformat: requirements/1\n---\n";

    internal static string Document(string rows, string more = "") =>
        $"{Front}# Example app\n\nAn app for tests.\n\n### THING-item: Item\n\nSomething kept.\n\n| Id | Detail | Kind | Rules |\n|---|---|---|---|\n{rows}\n{more}";

    internal const string NameRow = "| item.name | Name | Text | Required. One line. At most 60 characters. |";

    internal static RequirementsResult Read(params string[] texts) =>
        RequirementsReader.Read(texts.Select((text, n) => new RequirementsDocument($"doc{n + 1}.md", text)));

    internal static RequirementsModel Model(string text)
    {
        var result = Read(text);
        Assert.Empty(result.Problems);
        return result.Model!;
    }

    [Fact]
    public void Reads_the_worked_example_into_the_contracts_model()
    {
        var result = RequirementsReader.Read([new RequirementsDocument("requirements.md", File.ReadAllText(Path.Combine(Examples, "requirements.md")))]);

        Assert.Empty(result.Problems);
        var expected = JsonNode.Parse(File.ReadAllText(Path.Combine(Examples, "model.json")));
        var actual = JsonNode.Parse(result.Model!.ToJson());
        Assert.True(JsonNode.DeepEquals(expected, actual), result.Model.ToJson());
    }

    [Fact]
    public void Reports_problems_rather_than_failing_whichever_line_of_the_example_is_missing()
    {
        var lines = File.ReadAllText(Path.Combine(Examples, "requirements.md")).Split('\n');
        for (var n = 0; n < lines.Length; n++)
        {
            var text = string.Join('\n', lines.Where((_, i) => i != n));

            var result = RequirementsReader.Read([new RequirementsDocument("requirements.md", text)]);

            Assert.True(result.Accepted || result.Problems.Count > 0);
        }
    }

    [Fact]
    public void Reads_a_folder_of_documents_into_one_model_leaving_out_its_readme()
    {
        var folder = Directory.CreateTempSubdirectory("quorfee-requirements-").FullName;
        try
        {
            File.WriteAllText(Path.Combine(folder, "README.md"), "Not requirements.");
            File.WriteAllText(Path.Combine(folder, "app.md"), Document(NameRow));
            File.WriteAllText(Path.Combine(folder, "more.md"), $"{Front}## More\n\n### THING-box: Box\n\n| Id | Detail | Kind | Rules |\n|---|---|---|---|\n| box.items | Items | Links to Item | Optional. Removing a linked Item removes the link. |\n\n- **RULE-full:** A box holds at most ten items.\n");

            var result = RequirementsReader.ReadFolder(folder);

            Assert.Empty(result.Problems);
            Assert.Equal(["THING-item", "THING-box"], result.Model!.Things.Select(t => t.Id));
            Assert.Equal("THING-item", result.Model.Things[1].Details[0].To);
            Assert.Equal("THING-box", result.Model.Rules.Single().On);
            Assert.Equal(new RequirementsPlace("more.md", 10), result.Model.PlaceOf("box.items"));
        }
        finally
        {
            Directory.Delete(folder, true);
        }
    }

    [Fact]
    public void Reads_every_part_the_contract_names_and_nothing_else()
    {
        var text = Document(
            NameRow + "\n| item.size | Size | One of: Small, Large | Required. Starts as Small. People can't choose otherwise. |",
            "- **Can be:** added, changed\n- **Change history:** kept\n- A note for people.\n\n```\n### THING-ignored: Ignored\n```\n\n## Who\n\n### PERSON-keeper: Keeper\n\n- Can add items.\n  - And change them.\n\n### SCREEN-items: Items\n\nThe list.\n\n- Shows every item.\n\n- **NEED-together** (two people at once): Two keepers can work at once. The same thing is one detail of a Item.\n");

        var model = Model(text);

        var item = Assert.Single(model.Things);
        Assert.Equal(["added", "changed"], item.CanBe);
        Assert.True(item.History);
        Assert.Equal("Something kept.\n\nA note for people.", item.Description);
        Assert.Equal(new StartingValue("Small", null), item.Details[1].Rules[1].Value);
        Assert.False(item.Details[1].Rules[1].PeopleCanChoose);
        Assert.Equal(["Can add items.", "And change them."], model.People.Single().Can);
        Assert.Equal("The list.", model.Screens.Single().Description);
        Assert.Equal([new SameThing("THING-item", "one-detail")], model.Needs.Single().SameThing);
        Assert.Equal("An app for tests.", model.App.Description);
    }

    [Theory]
    [InlineData("# No front matter\n", "front-matter")]
    [InlineData("---\ntitle: x\n---\n# App\n", "format-missing")]
    [InlineData("---\nformat: requirements/2\n---\n# App\n", "format-unknown")]
    public void Refuses_a_document_that_isnt_requirements_1(string text, string code)
    {
        var result = Read(text);

        Assert.False(result.Accepted);
        Assert.Contains(result.Problems, p => p.Code == code && p.Path == "doc1.md");
    }

    [Theory]
    [InlineData("| item.name | Name | Text | Required. One line. Short. |", "unknown-rule")]
    [InlineData("| item.name | Name | Text | One line. |", "required-or-optional")]
    [InlineData("| item.name | Name | Text | Required. Optional. One line. |", "required-or-optional")]
    [InlineData("| item.name | Name | Words | Required. |", "unknown-kind")]
    [InlineData("| item.name | Name | Link to Nothing | Required. |", "unknown-thing")]
    [InlineData("| item.size | Size | One of: Small | Required. |", "kind")]
    [InlineData("| item.count | Count | Whole number | Required. Starts as 3. |", "starts-as")]
    [InlineData("| item.count | Count | Whole number | Required. Starts as three. People can choose otherwise. |", "starts-as")]
    [InlineData("| item.name | Name | Text | Required. Small is no longer offered, and ones that have it keep it. One line. |", "removed-choice")]
    [InlineData("| item.size | Size | One of: Small, Large | Required. 9 is archived, and ones that have it must be changed soon. |", "removed-choice")]
    [InlineData("| item.name | Name | Text | Optional. Existing data it refuses is kept as it is. One line. |", "existing-data")]
    [InlineData("| item.name | Name | Text | Required. One line. Existing data it refuses is kept as it is. Existing data it refuses is kept as it is. |", "existing-data")]
    [InlineData("| Item.Name | Name | Text | Required. One line. |", "id")]
    [InlineData("| item.name | Name | Text |", "details-row")]
    [InlineData("| item.name | Name | Text | Required. One line. A linked Item can't be removed. |", "linked-thing")]
    public void Refuses_a_detail_the_language_cant_say(string row, string code)
    {
        var result = Read(Document(row));

        Assert.False(result.Accepted);
        var problem = Assert.Single(result.Problems, p => p.Code == code);
        Assert.Equal("doc1.md", problem.Path);
        Assert.Equal(14, problem.Line);
    }

    [Theory]
    [InlineData("## THING-box: Box\n", "construct-heading")]
    [InlineData("### THING-box Box\n", "construct-heading")]
    [InlineData("- **RULE-Bad:** A rule.\n", "construct-bullet")]
    [InlineData("- **NEED-x** (several at once): A need.\n", "construct-bullet")]
    [InlineData("### SCREEN-s: S\n\n- **Can be:** added\n", "field-outside-thing")]
    [InlineData("- **NEED-x** (two people at once): Two can work at once.\n", "same-thing-missing")]
    [InlineData("- **NEED-x** (two people at once): The same thing is a whole Box.\n", "unknown-thing")]
    [InlineData("- **NEED-x** (two people at once): The same thing is a whole Item. The same thing is half an Item.\n", "same-thing")]
    [InlineData("- **RULE-x:** Existing data it refuses is kept as it is. Then more.\n", "existing-data")]
    [InlineData("### THING-box: Box\n\nNo details.\n", "details-missing")]
    [InlineData("### SCREEN-s: S\n\nNothing shown.\n", "screen-empty")]
    public void Refuses_a_part_the_language_cant_read(string more, string code)
    {
        var result = Read(Document(NameRow, "\n" + more));

        Assert.False(result.Accepted);
        Assert.Contains(result.Problems, p => p.Code == code);
    }

    [Fact]
    public void Refuses_the_apps_heading_in_two_documents_and_reports_problems_in_each()
    {
        var result = Read(Document(NameRow), $"{Front}# Example app again\n\n### THING-box: Box\n\n| Id | Detail | Kind | Rules |\n|---|---|---|---|\n| box.name | Name | Text | Required. |\n");

        Assert.False(result.Accepted);
        Assert.Contains(result.Problems, p => p.Code == "app-heading-twice" && p.Path == "doc2.md" && p.Line == 4);
        Assert.Contains(result.Problems, p => p.Code == "lines-missing" && p.Path == "doc2.md" && p.Line == 10);
    }

    [Fact]
    public void Refuses_requirements_with_no_app_or_no_thing()
    {
        var result = Read($"{Front}## Notes\n");

        Assert.Contains(result.Problems, p => p.Code == "app-missing");
        Assert.Contains(result.Problems, p => p.Code == "things-missing");
    }

    [Fact]
    public void Reads_a_rule_of_its_owns_existing_data_clause_from_its_last_sentence()
    {
        var model = Model(Document(NameRow, "\n- **RULE-short:** Names are short. Existing data it refuses is fixed during the upgrade: each name is cut to fit.\n"));

        Assert.Equal(new ExistingData("fix-on-upgrade", "each name is cut to fit"), model.Rules.Single().ExistingData);
        Assert.Equal("THING-item", model.Rules.Single().On);
    }

    [Fact]
    public void Reads_removed_choices_and_a_kinds_existing_data_clause()
    {
        var model = Model(Document(NameRow + "\n| item.size | Size | One of: Small, Large | Existing data it refuses is kept as it is. Required. Extra large is archived, and ones that have it must be changed soon. Tiny is deleted: during the upgrade, ones that have it become Small. |"));

        var size = model.Things.Single().Details[1];
        Assert.Equal(new ExistingData("keep", null), size.ExistingData);
        Assert.Null(size.Rules[0].ExistingData);
        Assert.Equal(["item.size/required", "item.size/removed-choice-extra-large", "item.size/removed-choice-tiny"], size.Rules.Select(r => r.Id));
        Assert.Equal(("Extra large", "archived", (string?)null), (size.Rules[1].Choice, size.Rules[1].Stage, size.Rules[1].How));
        Assert.Equal(("Tiny", "deleted", "ones that have it become Small"), (size.Rules[2].Choice, size.Rules[2].Stage, size.Rules[2].How));
    }

    [Fact]
    public void Reads_crlf_line_endings_as_lf()
    {
        var model = Model(Document(NameRow).Replace("\n", "\r\n", StringComparison.Ordinal));

        Assert.Equal("Item", model.Things.Single().Name);
    }
}

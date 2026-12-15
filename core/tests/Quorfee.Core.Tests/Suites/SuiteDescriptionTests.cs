// SPDX-FileCopyrightText: 2026 David Billingham (Quorfee)
//
// SPDX-License-Identifier: MPL-2.0

using Quorfee.Core.Suites;

namespace Quorfee.Core.Tests.Suites;

public sealed class SuiteDescriptionTests
{
    private static readonly string Example = Path.Combine(AppContext.BaseDirectory, "Contract", "suite.example.md");

    [Fact]
    public void Reads_the_contracts_worked_example()
    {
        var problems = new List<SuiteProblem>();
        var suite = SuiteDescription.Read(File.ReadAllText(Example), problems);

        Assert.Empty(problems);
        Assert.Equal(new SuiteDescription("example-suite", "Example Suite", "0.1.0"), suite);
    }

    [Theory]
    [InlineData("Example Suite")]
    [InlineData("Équipe \"Nord\" \\ Süd, 北")]
    [InlineData("null")]
    [InlineData("no")]
    [InlineData("1.5")]
    public void Reads_back_what_it_writes(string name)
    {
        var written = new SuiteDescription("example-suite", name, "0.1.0");
        var problems = new List<SuiteProblem>();

        Assert.Equal(written, SuiteDescription.Read(written.Render(), problems));
        Assert.Empty(problems);
    }

    [Fact]
    public void Writes_the_format_first_and_quotes_every_other_value()
    {
        var text = new SuiteDescription("example-suite", "Example Suite", "0.1.0").Render();

        Assert.StartsWith("---\nformat: suite/1\nid: \"example-suite\"\nname: \"Example Suite\"\nversion: \"0.1.0\"\n---\n# Example Suite\n", text, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("# No front matter\n", "suite-unreadable")]
    [InlineData("---\nformat: suite/1\nid: \"a\"\n", "suite-unreadable")]
    [InlineData("---\nid: \"a\"\nname: \"A\"\nversion: \"0.1.0\"\n---\n", "format-missing")]
    [InlineData("---\nformat: suite/2\nid: \"a\"\nname: \"A\"\nversion: \"0.1.0\"\n---\n", "format-unknown")]
    [InlineData("---\nformat: suite/1\nname: \"A\"\nversion: \"0.1.0\"\n---\n", "id-missing")]
    [InlineData("---\nformat: suite/1\nid: \"Not An Id\"\nname: \"A\"\nversion: \"0.1.0\"\n---\n", "id-invalid")]
    [InlineData("---\nformat: suite/1\nid: \"a\"\nname: \"   \"\nversion: \"0.1.0\"\n---\n", "name-invalid")]
    [InlineData("---\nformat: suite/1\nid: \"a\"\nname: \"A\"\nversion: \"1.0\"\n---\n", "version-invalid")]
    [InlineData("---\nformat: suite/1\nid: null\nname: \"A\"\nversion: \"0.1.0\"\n---\n", "suite-unreadable")]
    [InlineData("---\nformat: suite/1\nid: \"a\"\nid: \"b\"\nname: \"A\"\nversion: \"0.1.0\"\n---\n", "suite-unreadable")]
    [InlineData("---\nformat: suite/1\nid:\n  - \"a\"\nname: \"A\"\nversion: \"0.1.0\"\n---\n", "suite-unreadable")]
    public void Refuses_what_the_contract_doesnt_allow(string document, string code)
    {
        var problems = new List<SuiteProblem>();

        Assert.Null(SuiteDescription.Read(document, problems));
        Assert.Contains(problems, p => p.Code == code && p.Path == "suite.md");
    }

    [Fact]
    public void Reads_plain_and_quoted_values_with_comments_and_ignores_unknown_fields()
    {
        var problems = new List<SuiteProblem>();
        var suite = SuiteDescription.Read("---\r\n# a comment\r\nformat: suite/1 # the contract\r\nid: \"example-suite\" # never changes\r\nname: 'It''s ours' # trailing\r\nversion: 0.1.0 # a comment\r\nlater: \"a field a later minor version adds\"\r\n---\r\n", problems);

        Assert.Empty(problems);
        Assert.Equal(new SuiteDescription("example-suite", "It's ours", "0.1.0"), suite);
    }

    [Theory]
    [InlineData("id: \"a\" trailing")]
    [InlineData("id: 'a' trailing")]
    [InlineData("id: \"a")]
    [InlineData("id: 'a")]
    public void Refuses_text_after_a_quoted_value_that_isnt_a_comment(string line)
    {
        var problems = new List<SuiteProblem>();

        Assert.Null(SuiteDescription.Read($"---\nformat: suite/1\n{line}\nname: \"A\"\nversion: \"0.1.0\"\n---\n", problems));
        Assert.Contains(problems, p => p.Code == "suite-unreadable");
    }

    [Theory]
    [InlineData("My Suite", "my-suite")]
    [InlineData("  Red & Blue -- Team  ", "red-blue-team")]
    [InlineData("2026 Plans", "plans")]
    [InlineData("Équipe", "quipe")]
    [InlineData("北", null)]
    [InlineData("123", null)]
    public void Makes_an_id_from_a_name(string name, string? id)
    {
        Assert.Equal(id, SuiteDescription.IdFrom(name));
    }

    [Fact]
    public void An_id_made_from_a_long_name_is_cut_to_the_contracts_limit()
    {
        var id = SuiteDescription.IdFrom(string.Join(' ', Enumerable.Repeat("word", 40)));

        Assert.NotNull(id);
        Assert.True(id!.Length <= SuiteContract.IdMaxLength);
        Assert.True(SuiteContract.IsId(id));
    }
}

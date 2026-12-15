// SPDX-FileCopyrightText: 2026 David Billingham (Quorfee)
//
// SPDX-License-Identifier: MPL-2.0

using Quorfee.Core.Suites;

namespace Quorfee.Core.Tests.Suites;

public sealed class FrontMatterTests
{
    [Theory]
    [InlineData("items: [a, \"b\", 'c']", new[] { "a", "b", "c" })]
    [InlineData("items: []", new string[0])]
    [InlineData("items: [ \"a, b\" , c ]  # a comment", new[] { "a, b", "c" })]
    [InlineData("items:\n  - a\n\n  - \"b\"\n  # a comment\n  - 'c'", new[] { "a", "b", "c" })]
    public void Reads_a_list_of_strings_in_either_form(string field, string[] expected)
    {
        var fields = FrontMatter.ReadFields($"---\n{field}\nafter: x\n---\n", out var error);

        Assert.Null(error);
        Assert.Equal(expected, fields!["items"].Items);
        Assert.Null(fields["items"].Text);
        Assert.Equal("x", fields["after"].Text);
    }

    [Theory]
    [InlineData("items: [a, [b]]")]
    [InlineData("items: [a, {b: c}]")]
    [InlineData("items: [a, b")]
    [InlineData("items: [a] trailing")]
    [InlineData("items:")]
    [InlineData("items:\n  - [a]")]
    public void Refuses_a_list_that_isnt_a_flat_list_of_strings(string field)
    {
        Assert.Null(FrontMatter.ReadFields($"---\n{field}\n---\n", out var error));
        Assert.Contains("isn't a string, a list of strings or true or false", error, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("flag: true", true)]
    [InlineData("flag: FALSE  # a comment", false)]
    public void Reads_a_boolean(string field, bool expected)
    {
        var fields = FrontMatter.ReadFields($"---\n{field}\n---\n", out var error);

        Assert.Null(error);
        Assert.Equal(expected, fields!["flag"].Flag);
        Assert.Null(fields["flag"].Text);
    }

    [Fact]
    public void A_quoted_boolean_is_a_string()
    {
        var fields = FrontMatter.ReadFields("---\nflag: \"true\"\n---\n", out _);

        Assert.Equal("true", fields!["flag"].Text);
        Assert.Null(fields["flag"].Flag);
    }

    [Fact]
    public void Gives_the_line_each_field_starts_on()
    {
        var fields = FrontMatter.ReadFields("---\nitems:\n  - a\nname: x\n---\n", out _);

        Assert.Equal(2, fields!["items"].Line);
        Assert.Equal(4, fields["name"].Line);
    }

    [Fact]
    public void Reading_strings_only_still_reads_commas_as_part_of_a_string()
    {
        var fields = FrontMatter.Read("---\nname: Acme, Ltd\n---\n", out var error);

        Assert.Null(error);
        Assert.Equal("Acme, Ltd", fields!["name"]);
    }

    [Theory]
    [InlineData("name: [a, b]")]
    [InlineData("name:\n  - a")]
    [InlineData("name: true")]
    public void Reading_strings_only_still_refuses_a_list_as_before(string field)
    {
        Assert.Null(FrontMatter.Read($"---\n{field}\n---\n", out var error));
        Assert.Equal("line 2 of its front matter: the value of `name` isn't a string", error);
    }
}

// SPDX-FileCopyrightText: 2026 David Billingham (Quorfee)
//
// SPDX-License-Identifier: MPL-2.0

using Quorfee.Core.Roles;
using Quorfee.Core.Suites;

namespace Quorfee.Core.Tests.Roles;

public sealed class RoleRegistryTests : IDisposable
{
    private static readonly string Examples = Path.Combine(AppContext.BaseDirectory, "Contract");
    private readonly string repository = Path.Combine(Path.GetTempPath(), "quorfee-roles-" + Guid.NewGuid().ToString("N"));

    public RoleRegistryTests()
    {
        // A suite repository whose installed bundle holds the contracts' worked examples as its defaults.
        Copy(Path.Combine(Examples, "responsibilities"), RoleRegistry.DefaultResponsibilities);
        Copy(Path.Combine(Examples, "roles"), RoleRegistry.DefaultRoles);
    }

    public void Dispose() => Directory.Delete(repository, recursive: true);

    [Fact]
    public void Reads_the_contracts_worked_examples_with_no_problem()
    {
        var problems = new List<SuiteProblem>();
        var registry = RoleRegistry.Load(repository, problems);

        Assert.Empty(problems);
        Assert.Equal(["draft-example-document", "publish-example-document", "review-example-document"], registry.Responsibilities.Keys.Order(StringComparer.Ordinal));
        Assert.Equal(["example-reviewer", "example-writer"], registry.Roles.Keys.Order(StringComparer.Ordinal));
        var writer = registry.Roles["example-writer"];
        Assert.Equal("operational", writer.Group);
        Assert.Equal(["draft-example-document", "publish-example-document"], writer.Responsibilities);
        Assert.Equal(["example-writing"], writer.Skills);
        Assert.Equal([], registry.Roles["example-reviewer"].Skills);
        Assert.Equal(["review-example-document"], registry.Responsibilities["draft-example-document"].IncompatibleWith);
    }

    [Fact]
    public void Merging_an_incompatible_pair_into_one_role_is_refused()
    {
        Write(RoleRegistry.SuiteRoles, "example-writer.md", Role("example-writer", "draft-example-document", "publish-example-document", "review-example-document"));
        Write(RoleRegistry.SuiteRoles, "example-reviewer.md", Role("example-reviewer", "publish-example-document"));

        var problems = Load();

        var problem = Assert.Single(problems);
        Assert.Equal("pair-held", problem.Code);
        Assert.Equal($"{RoleRegistry.SuiteRoles}/example-writer.md", problem.Path);
        Assert.Contains("`draft-example-document` and `review-example-document`", problem.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void The_same_merge_recorded_as_an_informed_choice_is_accepted()
    {
        Write(RoleRegistry.SuiteRoles, "example-writer.md", Role("example-writer", "draft-example-document", "publish-example-document", "review-example-document"));
        Write(RoleRegistry.SuiteRoles, "example-reviewer.md", Role("example-reviewer", "publish-example-document"));

        Assert.Empty(Load([("review-example-document", "draft-example-document")]));
    }

    [Fact]
    public void Removing_the_only_role_holding_a_responsibility_is_refused()
    {
        Write(RoleRegistry.SuiteRoles, "example-reviewer.md", Role("example-reviewer", "publish-example-document"));

        var problem = Assert.Single(Load());

        Assert.Equal("responsibility-unheld", problem.Code);
        Assert.Contains("`review-example-document`", problem.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void A_pair_listed_on_one_side_only_is_refused()
    {
        Write(RoleRegistry.SuiteResponsibilities, "review-example-document.md", Responsibility("review-example-document"));

        var problem = Assert.Single(Load());

        Assert.Equal("pair-one-sided", problem.Code);
        Assert.Equal($"{RoleRegistry.DefaultResponsibilities}/draft-example-document.md", problem.Path);
    }

    [Fact]
    public void A_pair_naming_an_unknown_responsibility_or_itself_is_refused()
    {
        Write(RoleRegistry.SuiteResponsibilities, "publish-example-document.md", Responsibility("publish-example-document", "publish-example-document", "retire-example-document"));

        Assert.Equal(["pair-unknown", "pair-with-itself"], Load().Select(p => p.Code).Order(StringComparer.Ordinal));
    }

    [Fact]
    public void A_role_holding_an_unknown_responsibility_is_refused()
    {
        Write(RoleRegistry.SuiteRoles, "example-auditor.md", Role("example-auditor", "audit-example-document"));

        var problem = Assert.Single(Load());

        Assert.Equal("responsibility-unknown", problem.Code);
        Assert.Equal($"{RoleRegistry.SuiteRoles}/example-auditor.md", problem.Path);
    }

    [Fact]
    public void A_suite_file_replaces_the_default_with_the_same_id_and_is_reported()
    {
        Write(RoleRegistry.SuiteRoles, "example-reviewer.md", Role("example-reviewer", "review-example-document").Replace("Example Reviewer", "Example Checker", StringComparison.Ordinal));

        var problems = new List<SuiteProblem>();
        var registry = RoleRegistry.Load(repository, problems);

        Assert.Empty(problems);
        Assert.Equal("Example Checker", registry.Roles["example-reviewer"].Name);
        Assert.Equal([$"{RoleRegistry.SuiteRoles}/example-reviewer.md"], registry.Replaced);
    }

    [Fact]
    public void Adding_and_splitting_roles_needs_only_manifests()
    {
        // Split publishing off the writer into a role of its own, and add another role of the suite's own.
        Write(RoleRegistry.SuiteRoles, "example-writer.md", Role("example-writer", "draft-example-document"));
        Write(RoleRegistry.SuiteRoles, "example-publisher.md", Role("example-publisher", "publish-example-document"));
        Write(RoleRegistry.SuiteRoles, "example-editor.md", Role("example-editor", "publish-example-document"));

        var problems = new List<SuiteProblem>();
        var registry = RoleRegistry.Load(repository, problems);

        Assert.Empty(problems);
        Assert.Equal(4, registry.Roles.Count);
    }

    [Fact]
    public void A_suite_retires_a_default_role_to_split_it()
    {
        Write(RoleRegistry.SuiteRoles, "example-writer.md", Retired(Role("example-writer", "draft-example-document", "publish-example-document")));
        Write(RoleRegistry.SuiteRoles, "example-drafter.md", Role("example-drafter", "draft-example-document"));
        Write(RoleRegistry.SuiteRoles, "example-publisher.md", Role("example-publisher", "publish-example-document"));

        var problems = new List<SuiteProblem>();
        var registry = RoleRegistry.Load(repository, problems);

        Assert.Empty(problems);
        Assert.True(registry.Roles["example-writer"].Retired);
        Assert.False(registry.Roles["example-drafter"].Retired);
        Assert.Equal([$"{RoleRegistry.SuiteRoles}/example-writer.md"], registry.Replaced);
    }

    [Fact]
    public void Retiring_the_only_role_holding_a_responsibility_is_refused()
    {
        Write(RoleRegistry.SuiteRoles, "example-reviewer.md", Retired(Role("example-reviewer", "review-example-document")));

        var problem = Assert.Single(Load());

        Assert.Equal("responsibility-unheld", problem.Code);
        Assert.Contains("`review-example-document`", problem.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void A_retired_role_holds_nothing_so_its_pairs_arent_checked()
    {
        Write(RoleRegistry.SuiteRoles, "example-solo.md", Retired(Role("example-solo", "draft-example-document", "review-example-document", "retire-example-document")));

        Assert.Empty(Load());
    }

    [Fact]
    public void A_role_in_use_may_not_hold_a_retired_responsibility_and_none_need_hold_it()
    {
        Write(RoleRegistry.SuiteResponsibilities, "publish-example-document.md", Retired(Responsibility("publish-example-document")));

        var problem = Assert.Single(Load());
        Assert.Equal("responsibility-retired", problem.Code);
        Assert.Equal($"{RoleRegistry.DefaultRoles}/example-writer.md", problem.Path);

        Write(RoleRegistry.SuiteRoles, "example-writer.md", Role("example-writer", "draft-example-document"));
        Assert.Empty(Load());
    }

    [Theory]
    [InlineData("retired: yes")]
    [InlineData("retired: \"true\"")]
    [InlineData("retired: [\"true\"]")]
    public void Retired_is_true_or_false_unquoted(string field)
    {
        var problems = new List<SuiteProblem>();
        var document = Role("example-writer", "draft-example-document").Replace("---\n\n", $"{field}\n---\n\n", StringComparison.Ordinal);

        Assert.Null(RoleDocuments.ReadRole(document, $"{RoleRegistry.SuiteRoles}/example-writer.md", problems));
        Assert.Equal("retired-invalid", Assert.Single(problems).Code);
    }

    [Theory]
    [InlineData("retired: false", false)]
    [InlineData("retired: True  # out of use", true)]
    public void Reads_retired(string field, bool expected)
    {
        var problems = new List<SuiteProblem>();
        var document = Responsibility("draft-example-document").Replace("---\n\n", $"{field}\n---\n\n", StringComparison.Ordinal);

        var read = RoleDocuments.ReadResponsibility(document, $"{RoleRegistry.SuiteResponsibilities}/draft-example-document.md", problems);

        Assert.Empty(problems);
        Assert.Equal(expected, read!.Retired);
    }

    [Theory]
    [InlineData("---\nformat: role/2\nid: \"example-writer\"\nname: \"W\"\ngroup: operational\nresponsibilities: [\"draft-example-document\"]\n---\n", "format-unknown")]
    [InlineData("---\nid: \"example-writer\"\nname: \"W\"\ngroup: operational\nresponsibilities: [\"draft-example-document\"]\n---\n", "format-missing")]
    [InlineData("---\nformat: role/1\nid: \"example-writer\"\nname: \"W\"\ngroup: technical\nresponsibilities: [\"draft-example-document\"]\n---\n", "group-invalid")]
    [InlineData("---\nformat: role/1\nid: \"example-writer\"\nname: \"W\"\ngroup: operational\nresponsibilities: []\n---\n", "responsibilities-invalid")]
    [InlineData("---\nformat: role/1\nid: \"example-writer\"\nname: \"W\"\ngroup: operational\n---\n", "responsibilities-missing")]
    [InlineData("---\nformat: role/1\nid: \"example-writer\"\nname: \"W\"\ngroup: operational\nresponsibilities: [\"draft-example-document\", \"draft-example-document\"]\n---\n", "responsibilities-repeated")]
    [InlineData("---\nformat: role/1\nid: \"example-writer\"\nname: \"W\"\ngroup: operational\nresponsibilities: [\"draft-example-document\"]\nskills: [\"Not An Id\"]\n---\n", "skills-invalid")]
    [InlineData("---\nformat: role/1\nid: \"example-author\"\nname: \"W\"\ngroup: operational\nresponsibilities: [\"draft-example-document\"]\n---\n", "file-name-mismatch")]
    [InlineData("---\nformat: role/1\nid: \"example-writer\"\nname: \"\"\ngroup: operational\nresponsibilities: [\"draft-example-document\"]\n---\n", "name-invalid")]
    [InlineData("---\nformat: role/1\nid: [\"example-writer\"]\nname: \"W\"\ngroup: operational\nresponsibilities: [\"draft-example-document\"]\n---\n", "id-invalid")]
    [InlineData("# Not a manifest\n", "role-unreadable")]
    public void A_role_manifest_the_contract_doesnt_allow_is_refused(string document, string code)
    {
        var problems = new List<SuiteProblem>();

        Assert.Null(RoleDocuments.ReadRole(document, $"{RoleRegistry.SuiteRoles}/example-writer.md", problems));
        Assert.Equal(code, Assert.Single(problems).Code);
    }

    [Theory]
    [InlineData("---\nformat: responsibility/1\nid: \"draft-example-document\"\nname: \"D\"\nincompatible-with: \"review-example-document\"\n---\n", "incompatible-with-invalid")]
    [InlineData("---\nformat: responsibility/1\nid: \"-draft\"\nname: \"D\"\n---\n", "id-invalid")]
    [InlineData("---\nformat: responsibility/1\nid: \"draft-example-document\"\n---\n", "name-missing")]
    [InlineData("---\nformat: role/1\nid: \"draft-example-document\"\nname: \"D\"\n---\n", "format-unknown")]
    public void A_responsibility_the_contract_doesnt_allow_is_refused(string document, string code)
    {
        var problems = new List<SuiteProblem>();

        Assert.Null(RoleDocuments.ReadResponsibility(document, $"{RoleRegistry.SuiteResponsibilities}/draft-example-document.md", problems));
        Assert.Equal(code, Assert.Single(problems).Code);
    }

    [Fact]
    public void Reads_lists_written_as_indented_lines_too()
    {
        var problems = new List<SuiteProblem>();
        var role = RoleDocuments.ReadRole(
            "---\nformat: role/1\nid: \"example-writer\"\nname: \"W\"\ngroup: operational\nresponsibilities:\n  - draft-example-document\n  - \"publish-example-document\"\n---\nBody.\n",
            $"{RoleRegistry.SuiteRoles}/example-writer.md",
            problems);

        Assert.Empty(problems);
        Assert.Equal(["draft-example-document", "publish-example-document"], role!.Responsibilities);
    }

    [Fact]
    public void A_document_that_cant_be_read_is_reported_and_the_rest_are_still_checked()
    {
        Write(RoleRegistry.SuiteRoles, "example-auditor.md", "# Not a manifest\n");
        Write(RoleRegistry.SuiteRoles, "example-editor.md", Role("example-editor", "audit-example-document"));

        Assert.Equal(["responsibility-unknown", "role-unreadable"], Load().Select(p => p.Code).Order(StringComparer.Ordinal));
    }

    [Fact]
    public void The_folders_readme_is_not_read_as_a_document()
    {
        Write(RoleRegistry.SuiteRoles, "README.md", "# About this folder\n");

        Assert.Empty(Load());
    }

    [Fact]
    public void A_registry_can_be_checked_before_anything_is_written()
    {
        var registry = RoleRegistry.From(
            [new Responsibility("make-example", "Make", ["check-example"], "a.md"), new Responsibility("check-example", "Check", ["make-example"], "b.md")],
            [new Role("example-solo", "Solo", "operational", ["make-example", "check-example"], [], "c.md")]);

        Assert.Equal("pair-held", Assert.Single(registry.Check()).Code);
        Assert.Empty(registry.Check([("make-example", "check-example")]));
    }

    private List<SuiteProblem> Load(IEnumerable<(string, string)>? choices = null)
    {
        var problems = new List<SuiteProblem>();
        _ = RoleRegistry.Load(repository, problems, choices);
        return problems;
    }

    private void Copy(string from, string to)
    {
        var target = Path.Combine(repository, to);
        Directory.CreateDirectory(target);
        foreach (var file in Directory.EnumerateFiles(from))
        {
            File.Copy(file, Path.Combine(target, Path.GetFileName(file)));
        }
    }

    private void Write(string folder, string name, string text)
    {
        Directory.CreateDirectory(Path.Combine(repository, folder));
        File.WriteAllText(Path.Combine(repository, folder, name), text);
    }

    private static string Role(string id, params string[] responsibilities) =>
        $"---\nformat: role/1\nid: \"{id}\"\nname: \"Example Reviewer\"\ngroup: supportive\nresponsibilities: [{string.Join(", ", responsibilities.Select(r => $"\"{r}\""))}]\n---\n\nA role.\n";

    private static string Retired(string document) => document.Replace("---\n\n", "retired: true\n---\n\n", StringComparison.Ordinal);

    private static string Responsibility(string id, params string[] pairs) =>
        $"---\nformat: responsibility/1\nid: \"{id}\"\nname: \"Example\"\nincompatible-with: [{string.Join(", ", pairs.Select(r => $"\"{r}\""))}]\n---\n\nA responsibility.\n";
}

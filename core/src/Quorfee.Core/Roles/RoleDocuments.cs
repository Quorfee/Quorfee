// SPDX-FileCopyrightText: 2026 David Billingham (Quorfee)
//
// SPDX-License-Identifier: MPL-2.0

using Quorfee.Core.Suites;

namespace Quorfee.Core.Roles;

/// <summary>A responsibility (contracts/responsibilities, format responsibility/1).</summary>
/// <param name="Id">Its id, an action and then what it acts on.</param>
/// <param name="Name">Its name, as people see it.</param>
/// <param name="IncompatibleWith">The responsibilities it must not share a role or an actor with.</param>
/// <param name="Path">The file it was read from, relative to the repository.</param>
public sealed record Responsibility(string Id, string Name, IReadOnlyList<string> IncompatibleWith, string Path);

/// <summary>A role manifest (contracts/role, format role/1). Who fills the role is the profile's, never the manifest's.</summary>
/// <param name="Id">Its id, naming the role as people would.</param>
/// <param name="Name">Its name, as people see it.</param>
/// <param name="Group">managerial, supportive or operational.</param>
/// <param name="Responsibilities">The responsibilities it holds.</param>
/// <param name="Skills">The process skills it uses.</param>
/// <param name="Path">The file it was read from, relative to the repository.</param>
public sealed record Role(string Id, string Name, string Group, IReadOnlyList<string> Responsibilities, IReadOnlyList<string> Skills, string Path);

/// <summary>Reads role manifests and responsibilities, checking each against its schema's rules.</summary>
internal static class RoleDocuments
{
    /// <summary>Reads a responsibility. Returns null, with the problems, when it isn't valid.</summary>
    public static Responsibility? ReadResponsibility(string document, string path, List<SuiteProblem> problems)
    {
        var fields = Fields(document, path, RoleContract.ResponsibilityFormat, "responsibility", problems);
        if (fields is null)
        {
            return null;
        }

        var before = problems.Count;
        var id = Text(fields, "id", RoleContract.IsId, IdRule, path, problems);
        var name = Text(fields, "name", RoleContract.IsName, NameRule, path, problems);
        var pairs = Ids(fields, "incompatible-with", required: false, minimum: 0, path, problems);
        if (id is not null)
        {
            FileNamedAfter(id, path, problems);
        }

        return problems.Count == before ? new Responsibility(id!, name!, pairs!, path) : null;
    }

    /// <summary>Reads a role manifest. Returns null, with the problems, when it isn't valid.</summary>
    public static Role? ReadRole(string document, string path, List<SuiteProblem> problems)
    {
        var fields = Fields(document, path, RoleContract.RoleFormat, "role", problems);
        if (fields is null)
        {
            return null;
        }

        var before = problems.Count;
        var id = Text(fields, "id", RoleContract.IsId, IdRule, path, problems);
        var name = Text(fields, "name", RoleContract.IsName, NameRule, path, problems);
        var group = Text(fields, "group", RoleContract.Groups.Contains, string.Join(", ", RoleContract.Groups), path, problems);
        var responsibilities = Ids(fields, "responsibilities", required: true, minimum: 1, path, problems);
        var skills = Ids(fields, "skills", required: false, minimum: 0, path, problems);
        if (id is not null)
        {
            FileNamedAfter(id, path, problems);
        }

        return problems.Count == before ? new Role(id!, name!, group!, responsibilities!, skills!, path) : null;
    }

    private const string IdRule = "lower-case kebab case, such as example-id, of at most 64 characters";
    private const string NameRule = "one line of at most 200 characters";

    private static Dictionary<string, FrontMatter.Value>? Fields(string document, string path, string expected, string kind, List<SuiteProblem> problems)
    {
        var fields = FrontMatter.ReadFields(document, out var error);
        if (fields is null)
        {
            problems.Add(new($"{kind}-unreadable", path, $"{path} can't be read: {error}."));
            return null;
        }

        if (!fields.TryGetValue("format", out var format) || format.Text is null)
        {
            problems.Add(new("format-missing", path, $"{path} has no `format` field, so there is no telling which contract it follows."));
            return null;
        }

        if (format.Text != expected)
        {
            problems.Add(new("format-unknown", path, $"{path} is in format `{format.Text}`, and this version of Quorfee reads only `{expected}` here. It isn't guessed at."));
            return null;
        }

        return fields;
    }

    private static string? Text(Dictionary<string, FrontMatter.Value> fields, string key, Func<string, bool> allows, string rule, string path, List<SuiteProblem> problems)
    {
        if (!fields.TryGetValue(key, out var value))
        {
            problems.Add(new($"{key}-missing", path, $"{path} has no `{key}`."));
            return null;
        }

        if (value.Text is null || !allows(value.Text))
        {
            problems.Add(new($"{key}-invalid", path, $"{path}'s `{key}` isn't allowed: it must be {rule}."));
            return null;
        }

        return value.Text;
    }

    private static List<string>? Ids(Dictionary<string, FrontMatter.Value> fields, string key, bool required, int minimum, string path, List<SuiteProblem> problems)
    {
        if (!fields.TryGetValue(key, out var value))
        {
            if (required)
            {
                problems.Add(new($"{key}-missing", path, $"{path} has no `{key}`."));
                return null;
            }

            return [];
        }

        if (value.Items is null || value.Items.Count < minimum || value.Items.Any(i => !RoleContract.IsId(i)))
        {
            var least = minimum > 0 ? $"at least {minimum}, " : "";
            problems.Add(new($"{key}-invalid", path, $"{path}'s `{key}` isn't allowed: it must be a list of ids, {least}each {IdRule}."));
            return null;
        }

        var repeated = value.Items.GroupBy(i => i, StringComparer.Ordinal).Where(g => g.Count() > 1).Select(g => g.Key).ToList();
        if (repeated.Count > 0)
        {
            problems.Add(new($"{key}-repeated", path, $"{path}'s `{key}` lists {string.Join(", ", repeated)} more than once."));
            return null;
        }

        return [.. value.Items];
    }

    private static void FileNamedAfter(string id, string path, List<SuiteProblem> problems)
    {
        if (System.IO.Path.GetFileNameWithoutExtension(path) != id)
        {
            problems.Add(new("file-name-mismatch", path, $"{path} holds id `{id}`, so it must be named {id}.md."));
        }
    }
}

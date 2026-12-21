// SPDX-FileCopyrightText: 2026 David Billingham (Quorfee)
//
// SPDX-License-Identifier: MPL-2.0

using Quorfee.Core.Suites;

namespace Quorfee.Core.Apps;

/// <summary>
/// An app's <c>app.md</c> (contracts/app, format app/1): its id, name and owner, and the suite and suite version it is
/// on. The same inside a suite and at the root of a standalone app repository (ADR 0009).
/// </summary>
public sealed record AppDescription(string Id, string Name, string Owner, string Suite, string SuiteVersion)
{
    /// <summary>Writes the document, with a short body for people.</summary>
    public string Render() =>
        FrontMatter.Render([
            ("format", AppContract.Format, false), ("id", Id, true), ("name", Name, true), ("owner", Owner, true),
            ("suite", Suite, true), ("suite-version", SuiteVersion, true),
        ])
        + $"# {Name}\n\nSay here what {Name} is for.\n";

    /// <summary>
    /// The app description <paramref name="document"/> on suite version <paramref name="version"/>: its
    /// <c>suite-version</c> line replaced, and every other line, the body included, kept as it is.
    /// </summary>
    public static string WithSuiteVersion(string document, string version) =>
        System.Text.RegularExpressions.Regex.Replace(document, "^suite-version:.*$", $"suite-version: {FrontMatter.Quote(version)}", System.Text.RegularExpressions.RegexOptions.Multiline | System.Text.RegularExpressions.RegexOptions.CultureInvariant, TimeSpan.FromSeconds(1));

    /// <summary>
    /// Reads and checks an app description, naming <paramref name="path"/> in its problems. Returns null, with the
    /// problems, when it isn't valid.
    /// </summary>
    public static AppDescription? Read(string document, string path, List<SuiteProblem> problems)
    {
        var fields = FrontMatter.Read(document, out var error);
        if (fields is null)
        {
            problems.Add(new("app-unreadable", path, $"{path} can't be read: {error}."));
            return null;
        }

        if (!fields.TryGetValue("format", out var format))
        {
            problems.Add(new("format-missing", path, $"{path} has no `format` field, so there is no telling which contract it follows."));
            return null;
        }

        if (format != AppContract.Format)
        {
            problems.Add(new("format-unknown", path, $"{path} is in format `{format}`, and this version of Quorfee reads only `{AppContract.Format}`. It isn't guessed at."));
            return null;
        }

        var before = problems.Count;
        string? Field(string key, Func<string, bool> allows, string rule)
        {
            if (!fields.TryGetValue(key, out var value))
            {
                problems.Add(new($"{key}-missing", path, $"{path} has no `{key}`."));
                return null;
            }

            if (!allows(value))
            {
                problems.Add(new($"{key}-invalid", path, $"{path}'s `{key}` isn't allowed: it must be {rule}."));
                return null;
            }

            return value;
        }

        const string Kebab = "lower-case kebab case, of at most 64 characters";
        const string Line = "one line of at most 200 characters";
        var id = Field("id", AppContract.IsId, Kebab);
        var name = Field("name", AppContract.IsLine, Line);
        var owner = Field("owner", AppContract.IsLine, Line);
        var suite = Field("suite", AppContract.IsId, Kebab);
        var version = Field("suite-version", AppContract.IsVersion, "a semantic version, such as 0.1.0");
        return problems.Count == before ? new AppDescription(id!, name!, owner!, suite!, version!) : null;
    }
}

// SPDX-FileCopyrightText: 2026 David Billingham (Quorfee)
//
// SPDX-License-Identifier: MPL-2.0

using System.Text;

namespace Quorfee.Core.Suites;

/// <summary>A suite repository's <c>suite.md</c> (contracts/suite, format suite/1): its id, name and suite version.</summary>
public sealed record SuiteDescription(string Id, string Name, string Version)
{
    /// <summary>Writes the document, with a short body for people.</summary>
    public string Render() =>
        FrontMatter.Render([("format", SuiteContract.Format, false), ("id", Id, true), ("name", Name, true), ("version", Version, true)])
        + $"# {Name}\n\nThe suite repository for {Name}, made by `quorfee init`. Say here what the suite is for.\n";

    /// <summary>Reads and checks a suite description. Returns null, with the problems, when it isn't valid.</summary>
    public static SuiteDescription? Read(string document, List<SuiteProblem> problems)
    {
        var fields = Strings(document, problems);
        if (fields is null)
        {
            return null;
        }

        if (!fields.TryGetValue("format", out var format))
        {
            problems.Add(new("format-missing", SuiteContract.FileName, $"{SuiteContract.FileName} has no `format` field, so there is no telling which contract it follows."));
            return null;
        }

        if (format != SuiteContract.Format)
        {
            problems.Add(new("format-unknown", SuiteContract.FileName, $"{SuiteContract.FileName} is in format `{format}`, and this version of Quorfee reads only `{SuiteContract.Format}`. It isn't guessed at."));
            return null;
        }

        var before = problems.Count;
        var id = Field(fields, "id", SuiteContract.IsId, "lower-case kebab case, such as my-suite, of at most 64 characters", problems);
        var name = Field(fields, "name", SuiteContract.IsName, "one line of at most 200 characters", problems);
        var version = Field(fields, "version", SuiteContract.IsVersion, "a semantic version, such as 0.1.0", problems);
        return problems.Count == before ? new SuiteDescription(id!, name!, version!) : null;
    }

    /// <summary>
    /// Reads the standalone app repositories <c>suite.md</c> lists under <c>apps</c> (suite/1, M2-07): none when it
    /// lists none. Returns null, with the problems, when the list isn't valid.
    /// </summary>
    public static IReadOnlyList<StandaloneApp>? ReadApps(string document, List<SuiteProblem> problems)
    {
        var fields = FrontMatter.ReadFields(document, out var error);
        if (fields is null)
        {
            problems.Add(new("suite-unreadable", SuiteContract.FileName, $"{SuiteContract.FileName} can't be read: {error}."));
            return null;
        }

        if (!fields.TryGetValue("apps", out var value))
        {
            return [];
        }

        if (value.Maps is null)
        {
            problems.Add(new("apps-invalid", SuiteContract.FileName, $"{SuiteContract.FileName}'s `apps` isn't a list of apps, each with an `id` and a `location`."));
            return null;
        }

        var apps = new List<StandaloneApp>();
        var before = problems.Count;
        foreach (var map in value.Maps)
        {
            if (!map.TryGetValue("id", out var id) || !SuiteContract.IsId(id) || !map.TryGetValue("location", out var location) || !SuiteContract.IsLocation(location))
            {
                problems.Add(new("apps-invalid", SuiteContract.FileName, $"An app in {SuiteContract.FileName}'s `apps` needs an `id`, in lower-case kebab case, and a `location` of one line."));
                continue;
            }

            if (apps.Any(a => a.Id == id))
            {
                problems.Add(new("apps-invalid", SuiteContract.FileName, $"{SuiteContract.FileName}'s `apps` lists {id} twice."));
                continue;
            }

            apps.Add(new(id, location));
        }

        return problems.Count == before ? apps : null;
    }

    /// <summary>
    /// The suite description <paramref name="document"/> with its <c>apps</c> replaced by <paramref name="apps"/>, sorted
    /// by id, or removed when there are none. Every other line, and the body, are kept as they are.
    /// </summary>
    public static string WithApps(string document, IReadOnlyList<StandaloneApp> apps)
    {
        var lines = document.Replace("\r\n", "\n", StringComparison.Ordinal).Split('\n').ToList();
        var close = lines.IndexOf("---", 1);
        if (lines.Count == 0 || lines[0] != "---" || close < 0)
        {
            throw new FormatException($"{SuiteContract.FileName} doesn't start with a front matter block.");
        }

        var start = lines.FindIndex(1, close - 1, l => l.StartsWith("apps:", StringComparison.Ordinal));
        if (start >= 0)
        {
            var end = start + 1;
            while (end < close && (lines[end].Length == 0 || lines[end].StartsWith(' ')))
            {
                end++;
            }

            lines.RemoveRange(start, end - start);
            close -= end - start;
        }

        if (apps.Count > 0)
        {
            lines.Insert(close++, "apps:");
            foreach (var app in apps.OrderBy(a => a.Id, StringComparer.Ordinal))
            {
                lines.Insert(close++, $"  - id: {FrontMatter.Quote(app.Id)}");
                lines.Insert(close++, $"    location: {FrontMatter.Quote(app.Location)}");
            }
        }

        return string.Join('\n', lines);
    }

    // The front matter's fields, each but `apps` a string. A field that isn't, or front matter that can't be read,
    // makes the document unreadable, as it was before `apps` could be read.
    private static Dictionary<string, string>? Strings(string document, List<SuiteProblem> problems)
    {
        var fields = FrontMatter.ReadFields(document, out var error);
        var notText = fields?.FirstOrDefault(f => f.Key != "apps" && f.Value.Text is null).Key;
        if (fields is null || notText is not null)
        {
            var why = error ?? $"the value of `{notText}` isn't a string";
            problems.Add(new("suite-unreadable", SuiteContract.FileName, $"{SuiteContract.FileName} can't be read: {why}."));
            return null;
        }

        return fields.Where(f => f.Key != "apps").ToDictionary(f => f.Key, f => f.Value.Text!, StringComparer.Ordinal);
    }

    private static string? Field(Dictionary<string, string> fields, string key, Func<string, bool> allows, string rule, List<SuiteProblem> problems)
    {
        if (!fields.TryGetValue(key, out var value))
        {
            problems.Add(new($"{key}-missing", SuiteContract.FileName, $"{SuiteContract.FileName} has no `{key}`."));
            return null;
        }

        if (!allows(value))
        {
            problems.Add(new($"{key}-invalid", SuiteContract.FileName, $"{SuiteContract.FileName}'s `{key}` isn't allowed: it must be {rule}."));
            return null;
        }

        return value;
    }

    /// <summary>
    /// Makes an id from a name: lower case, each run of other characters turned into one hyphen, at most the
    /// contract's length. Returns null when no id can be made, for example from a name with no letter a to z.
    /// </summary>
    public static string? IdFrom(string name)
    {
        var id = new StringBuilder();
        foreach (var c in name.ToLowerInvariant())
        {
            if (c is (>= 'a' and <= 'z') or (>= '0' and <= '9'))
            {
                id.Append(c);
            }
            else if (id.Length > 0 && id[^1] != '-')
            {
                id.Append('-');
            }
        }

        var text = id.ToString();
        text = text[..Math.Min(text.Length, SuiteContract.IdMaxLength)].TrimEnd('-');
        while (text.Length > 0 && !char.IsAsciiLetter(text[0]))
        {
            text = text[1..].TrimStart('-');
        }

        return SuiteContract.IsId(text) ? text : null;
    }
}

/// <summary>A standalone app repository a suite lists in its <c>suite.md</c> (suite/1, <c>apps</c>).</summary>
/// <param name="Id">The app's id, as its <c>app.md</c> gives it.</param>
/// <param name="Location">Where it is, as text the suite's repository adapter understands. Never read by the core.</param>
public sealed record StandaloneApp(string Id, string Location);

// SPDX-FileCopyrightText: 2026 David Billingham (Quorfee)
//
// SPDX-License-Identifier: MPL-2.0

using System.Globalization;
using System.Text.RegularExpressions;
using Quorfee.Core.Suites;

namespace Quorfee.Core.Requirements;

/// <summary>One requirements document: its path, as problems should name it, and its text.</summary>
public sealed record RequirementsDocument(string Path, string Text);

/// <summary>
/// What reading an app's requirements gave: the model, when nothing was wrong, and every problem found, so nothing is
/// reported one at a time.
/// </summary>
public sealed record RequirementsResult(RequirementsModel? Model, IReadOnlyList<RequirementsProblem> Problems)
{
    /// <summary>Whether the requirements were read and passed every check.</summary>
    public bool Accepted => Model is not null;
}

/// <summary>
/// Reads an app's requirements documents into the requirements model, as contracts/requirements/README.md says
/// ("Reading the Markdown"), then checks the model (<see cref="RequirementsCheck"/>). The core is the only reader
/// (ADR 0002). It reads only the parts the contract names; everything else is for people.
/// </summary>
public static partial class RequirementsReader
{
    private const string DetailsHeader = "| Id | Detail | Kind | Rules |";
    private const string ExistingDataStart = "Existing data it refuses is ";

    /// <summary>
    /// Reads every requirements document directly in a folder, an app's <c>requirements/</c> folder (ADR 0009), into
    /// one model. Every <c>.md</c> file is read except <c>README.md</c>, which describes the folder. Problems name each
    /// document by its file name.
    /// </summary>
    public static RequirementsResult ReadFolder(string folder)
    {
        if (!Directory.Exists(folder))
        {
            return new RequirementsResult(null, [new RequirementsProblem("requirements-missing", null, null, $"there is no requirements folder at {folder}")]);
        }

        var documents = Directory.EnumerateFiles(folder, "*.md", SearchOption.TopDirectoryOnly)
            .Where(path => !string.Equals(Path.GetFileName(path), "README.md", StringComparison.OrdinalIgnoreCase))
            .Order(StringComparer.Ordinal)
            .Select(path => new RequirementsDocument(Path.GetFileName(path), File.ReadAllText(path)))
            .ToList();
        return Read(documents);
    }

    /// <summary>Reads requirements documents into one model, and checks it.</summary>
    public static RequirementsResult Read(IEnumerable<RequirementsDocument> documents)
    {
        var reading = new Reading();
        var list = documents.Select(d => d with { Text = d.Text.Replace("\r\n", "\n", StringComparison.Ordinal) }).ToList();
        if (list.Count == 0)
        {
            reading.Problems.Add(new RequirementsProblem("requirements-missing", null, null, "there are no requirements documents to read"));
            return new RequirementsResult(null, reading.Problems);
        }

        var bodies = new List<(RequirementsDocument Document, string[] Lines, int First)>();
        foreach (var document in list)
        {
            if (Body(document, reading.Problems) is { } body)
            {
                bodies.Add((document, body.Lines, body.First));
            }
        }

        // The things' names come first, from every document, so a link can name a thing written later or elsewhere.
        foreach (var (document, lines, first) in bodies)
        {
            var fenced = false;
            for (var n = first; n < lines.Length; n++)
            {
                if (IsFence(lines[n]))
                {
                    fenced = !fenced;
                }
                else if (!fenced && ConstructHeading().Match(lines[n]) is { Success: true } m && m.Groups[1].Value == "THING")
                {
                    reading.ThingNames.TryAdd(m.Groups[3].Value.Trim(), $"THING-{m.Groups[2].Value}");
                }
            }
        }

        foreach (var (document, lines, first) in bodies)
        {
            reading.ReadDocument(document.Path, lines, first);
        }

        return reading.Finish();
    }

    // The document's lines, and the index of the first line after its front matter, once its format is checked.
    private static (string[] Lines, int First)? Body(RequirementsDocument document, List<RequirementsProblem> problems)
    {
        var fields = FrontMatter.ReadFields(document.Text, out var error);
        if (fields is null)
        {
            problems.Add(new RequirementsProblem("front-matter", document.Path, 1, $"its front matter can't be read: {error}"));
            return null;
        }

        if (!fields.TryGetValue("format", out var format) || format.Text is null)
        {
            problems.Add(new RequirementsProblem("format-missing", document.Path, 1, $"its front matter doesn't say `format: {RequirementsContract.Format}`"));
            return null;
        }

        if (format.Text != RequirementsContract.Format)
        {
            problems.Add(new RequirementsProblem("format-unknown", document.Path, format.Line, $"its format is {format.Text}, and this version of Quorfee reads {RequirementsContract.Format}"));
            return null;
        }

        var lines = document.Text.Split('\n');
        var close = Array.IndexOf(lines, "---", 1);
        return (lines, close + 1);
    }

    private static bool IsFence(string line)
    {
        var trimmed = line.TrimStart();
        return trimmed.StartsWith("```", StringComparison.Ordinal) || trimmed.StartsWith("~~~", StringComparison.Ordinal);
    }

    private static List<string> Sentences(string cell) =>
        [.. SentenceBreak().Split(cell.Trim()).Where(s => s.Length > 0)];

    // The existing-data clause a sentence, or the rest of a statement, is. Null when it isn't one.
    private static ExistingData? ReadExistingData(string text)
    {
        var m = ExistingDataSentence().Match(text);
        if (!m.Success)
        {
            return null;
        }

        return m.Groups[1].Success ? new ExistingData("keep", null)
            : m.Groups[2].Success ? new ExistingData("fix-at-next-change", null)
            : new ExistingData("fix-on-upgrade", m.Groups[3].Value);
    }

    private static decimal? ReadNumber(string text, bool whole)
    {
        var m = (whole ? WholeNumber() : Number()).Match(text);
        return m.Success ? decimal.Parse(text, NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture) : null;
    }

    private enum Part
    {
        None,
        App,
        Person,
        Thing,
        Screen,
        Group,
    }

    private sealed class ThingBuilder
    {
        public required string Id { get; init; }
        public required string Name { get; init; }
        public string? Description { get; set; }
        public List<string> CanBe { get; set; } = ["added", "changed", "removed"];
        public bool CanBeSaid { get; set; }
        public bool History { get; set; }
        public bool HistorySaid { get; set; }
        public List<RequirementsDetail> Details { get; } = [];
        public int Table { get; set; } // 0: none yet; 1: header read; 2: in rows; 3: finished
    }

    private sealed class Reading
    {
        private readonly Dictionary<string, RequirementsPlace> places = new(StringComparer.Ordinal);
        private readonly List<RequirementsPerson> people = [];
        private readonly List<ThingBuilder> things = [];
        private readonly List<RequirementsRule> rules = [];
        private readonly List<RequirementsNeed> needs = [];
        private readonly List<RequirementsScreen> screens = [];
        private readonly List<string> prose = [];
        private string? appName;
        private string? appDescription;
        private RequirementsPlace? appPlace;

        // The part being read, and what it is building.
        private Part part;
        private string? path;
        private string? id;
        private string? name;
        private RequirementsPlace? partPlace;
        private ThingBuilder? thing;
        private List<string> statements = [];

        public List<RequirementsProblem> Problems { get; } = [];

        public Dictionary<string, string> ThingNames { get; } = new(StringComparer.Ordinal);

        public void ReadDocument(string documentPath, string[] lines, int first)
        {
            path = documentPath;
            part = Part.None;
            var appHere = false;
            var fenced = false;
            for (var n = first; n < lines.Length; n++)
            {
                var line = lines[n];
                var place = new RequirementsPlace(documentPath, n + 1);
                if (IsFence(line))
                {
                    fenced = !fenced;
                    continue;
                }

                if (fenced)
                {
                    continue;
                }

                if (thing is { Table: 2 } && !line.TrimStart().StartsWith('|'))
                {
                    thing.Table = 3;
                }

                if (Heading().Match(line) is { Success: true } heading)
                {
                    EndPart();
                    StartPart(heading.Groups[1].Value.Length, heading.Groups[2].Value.Trim(), place, ref appHere);
                }
                else if (line.TrimStart().StartsWith('|'))
                {
                    Row(line.Trim(), place);
                }
                else if (Bullet().Match(line) is { Success: true } bullet)
                {
                    Item(bullet.Groups[1].Value.Trim(), place);
                }
                else
                {
                    Prose(line);
                }
            }

            EndPart();
        }

        public RequirementsResult Finish()
        {
            if (appName is null)
            {
                Problems.Add(new RequirementsProblem("app-missing", null, null, "no document has the app's heading, a `#` heading naming the app"));
            }

            if (things.Count == 0)
            {
                Problems.Add(new RequirementsProblem("things-missing", null, null, "the requirements have no thing (`### THING-<words>: <Name>`): an app keeps at least one"));
            }

            if (appName is null || things.Count == 0)
            {
                return new RequirementsResult(null, Problems);
            }

            var model = new RequirementsModel(
                RequirementsContract.Language,
                new RequirementsApp(appName, appDescription),
                people,
                [.. things.Select(t => new RequirementsThing(t.Id, t.Name, t.Description, t.CanBe, t.History, t.Details))],
                rules,
                needs,
                screens)
            {
                Places = places,
            };

            Problems.AddRange(RequirementsCheck.Check(model));
            return new RequirementsResult(Problems.Count == 0 ? model : null, Problems);
        }

        private void Problem(string code, RequirementsPlace place, string message) =>
            Problems.Add(RequirementsProblem.At(code, place, message));

        private void Place(string itemId, RequirementsPlace place) => places.TryAdd(itemId, place);

        private void StartPart(int level, string text, RequirementsPlace place, ref bool appHere)
        {
            part = Part.Group;
            if (level == 1 && !appHere)
            {
                appHere = true;
                if (appName is not null)
                {
                    Problem("app-heading-twice", place, $"the app's heading is already in {appPlace!.Path}: one document holds it, and the others use `##` or lower headings");
                    return;
                }

                if (!RequirementsContract.IsLine(text))
                {
                    Problem("name", place, "the app's name must be one line of at most 200 characters");
                }

                appName = text;
                appPlace = place;
                partPlace = place;
                part = Part.App;
                return;
            }

            var m = ConstructHeading().Match(new string('#', level) + " " + text);
            if (level == 3 && m.Success)
            {
                var kind = m.Groups[1].Value;
                id = $"{kind}-{m.Groups[2].Value}";
                name = m.Groups[3].Value.Trim();
                partPlace = place;
                var idAllowed = kind switch
                {
                    "THING" => RequirementsContract.IsThingId(id),
                    "PERSON" => RequirementsContract.IsPersonId(id),
                    _ => RequirementsContract.IsScreenId(id),
                };
                if (!idAllowed)
                {
                    Problem("id", place, $"{id} isn't an id the language allows: lower-case words joined by single hyphens, at most 60 characters after the prefix");
                }

                if (!RequirementsContract.IsLine(name))
                {
                    Problem("name", place, $"{id}: its name must be one line of at most 200 characters");
                }

                Place(id, place);
                statements = [];
                part = kind switch
                {
                    "THING" => Part.Thing,
                    "PERSON" => Part.Person,
                    _ => Part.Screen,
                };
                if (part == Part.Thing)
                {
                    thing = new ThingBuilder { Id = id, Name = name };
                }

                return;
            }

            if (ConstructLike().IsMatch(text))
            {
                Problem("construct-heading", place, $"`{text}` looks like a construct but isn't read as one: a thing, a person or a screen is a `###` heading, `### <ID>: <Name>`, and a rule or a need is a bullet");
            }
        }

        private void EndPart()
        {
            var description = Paragraphs();
            prose.Clear();
            if (description is not null && part is Part.App or Part.Person or Part.Thing or Part.Screen && !RequirementsContract.IsProse(description))
            {
                Problem("description", partPlace ?? appPlace!, $"{(part == Part.App ? "the app" : id)}: its description is longer than 10,000 characters");
            }

            switch (part)
            {
                case Part.App:
                    appDescription = description;
                    break;
                case Part.Person:
                    people.Add(new RequirementsPerson(id!, name!, description, statements));
                    break;
                case Part.Screen:
                    if (statements.Count == 0)
                    {
                        Problem("screen-empty", partPlace!, $"{id}: a screen says at least one thing it shows or lets people do, one bullet each");
                    }

                    screens.Add(new RequirementsScreen(id!, name!, description, statements));
                    break;
                case Part.Thing:
                    thing!.Description = description;
                    if (thing.Table is 0 or 1)
                    {
                        Problem("details-missing", partPlace!, $"{id}: a thing has a details table, headed exactly `{DetailsHeader}`, with at least one detail");
                    }
                    else if (thing.Details.Count == 0 && thing.Table >= 2)
                    {
                        Problem("details-missing", partPlace!, $"{id}: its details table has no details: a thing has at least one");
                    }

                    things.Add(thing);
                    thing = null;
                    break;
                default:
                    break;
            }

            part = Part.Group;
        }

        private string? Paragraphs()
        {
            var paragraphs = new List<string>();
            var current = new List<string>();
            foreach (var line in prose.Append(""))
            {
                if (line.Trim().Length == 0)
                {
                    if (current.Count > 0)
                    {
                        paragraphs.Add(string.Join(' ', string.Join(' ', current).Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)));
                        current.Clear();
                    }
                }
                else
                {
                    current.Add(line);
                }
            }

            return paragraphs.Count == 0 ? null : string.Join("\n\n", paragraphs);
        }

        private void Prose(string line)
        {
            if (part is Part.App or Part.Person or Part.Thing or Part.Screen)
            {
                prose.Add(line);
            }
        }

        private void Item(string content, RequirementsPlace place)
        {
            if (content.StartsWith("**RULE-", StringComparison.Ordinal))
            {
                OwnRule(content, place);
            }
            else if (content.StartsWith("**NEED-", StringComparison.Ordinal))
            {
                Need(content, place);
            }
            else if (ThingField().Match(content) is { Success: true } field)
            {
                Field(field.Groups[1].Value, field.Groups[2].Value.Trim(), place);
            }
            else if (part == Part.Person || part == Part.Screen)
            {
                if (!RequirementsContract.IsStatement(content))
                {
                    Problem("statement", place, $"{id}: a statement is one line of at most 2,000 characters");
                }

                statements.Add(content);
            }
            else
            {
                Prose(content);
            }
        }

        private void OwnRule(string content, RequirementsPlace place)
        {
            var m = RuleBullet().Match(content);
            if (!m.Success || !RequirementsContract.IsRuleId(m.Groups[1].Value))
            {
                Problem("construct-bullet", place, "a rule of its own is written `- **RULE-<words>:** <statement>`, with lower-case words joined by single hyphens");
                return;
            }

            var ruleId = m.Groups[1].Value;
            var statement = m.Groups[2].Value.Trim();
            if (!RequirementsContract.IsStatement(statement))
            {
                Problem("statement", place, $"{ruleId}: a statement is one line of at most 2,000 characters");
            }

            ExistingData? data = null;
            var at = statement.IndexOf(ExistingDataStart, StringComparison.Ordinal);
            if (at >= 0)
            {
                data = at == 0 || statement[..at].EndsWith(". ", StringComparison.Ordinal) ? ReadExistingData(statement[at..]) : null;
                if (data is null)
                {
                    Problem("existing-data", place, $"{ruleId}: a sentence about existing data comes at the end of the rule, as one of the three the language knows (contracts/requirements, \"When a rule is tightened\")");
                }
                else if (data.How is { } how && !RequirementsContract.IsStatement(how))
                {
                    Problem("existing-data", place, $"{ruleId}: how existing data is fixed must be said in words");
                }
            }

            Place(ruleId, place);
            rules.Add(new RequirementsRule(ruleId, statement, part == Part.Thing ? id : null, data));
        }

        private void Need(string content, RequirementsPlace place)
        {
            var m = NeedBullet().Match(content);
            if (!m.Success || !RequirementsContract.IsNeedId(m.Groups[1].Value))
            {
                Problem("construct-bullet", place, "a need is written `- **NEED-<words>:** <statement>`, or `- **NEED-<words>** (two people at once): <statement>`, with lower-case words joined by single hyphens");
                return;
            }

            var needId = m.Groups[1].Value;
            var twoAtOnce = m.Groups[2].Value.Length > 3;
            var statement = m.Groups[3].Value.Trim();
            if (!RequirementsContract.IsStatement(statement))
            {
                Problem("statement", place, $"{needId}: a statement is one line of at most 2,000 characters");
            }

            var same = new List<SameThing>();
            if (twoAtOnce)
            {
                var said = SameThingStart().Count(statement);
                var sentences = SameThingSentence().Matches(statement);
                if (sentences.Count == 0)
                {
                    Problem("same-thing-missing", place, $"{needId}: a need for two people at once says what counts as the same thing, for each thing it covers: `The same thing is a whole <Thing>.` or `The same thing is one detail of a <Thing>.` (M4-01.R3)");
                }
                else if (said != sentences.Count)
                {
                    Problem("same-thing", place, $"{needId}: a sentence about the same thing isn't one the language knows: `The same thing is a whole <Thing>.` or `The same thing is one detail of a <Thing>.`");
                }

                foreach (Match sentence in sentences)
                {
                    var thingName = sentence.Groups[2].Value.Trim();
                    if (!ThingNames.TryGetValue(thingName, out var thingId))
                    {
                        Problem("unknown-thing", place, $"{needId}: no thing is called {thingName}");
                    }
                    else if (same.Any(s => s.Thing == thingId))
                    {
                        Problem("same-thing", place, $"{needId}: says what counts as the same {thingName} twice");
                    }
                    else
                    {
                        same.Add(new SameThing(thingId, sentence.Groups[1].Value == "a whole" ? "whole" : "one-detail"));
                    }
                }
            }

            Place(needId, place);
            needs.Add(new RequirementsNeed(needId, twoAtOnce ? "two-people-at-once" : "general", statement, same));
        }

        private void Field(string field, string value, RequirementsPlace place)
        {
            if (part != Part.Thing)
            {
                Problem("field-outside-thing", place, $"`{field}` is said only under a thing's heading");
                return;
            }

            if (field == "Can be")
            {
                if (thing!.CanBeSaid)
                {
                    Problem("can-be", place, $"{id}: says what it can be twice");
                    return;
                }

                thing.CanBeSaid = true;
                if (value == "only added by the app")
                {
                    thing.CanBe = [];
                    return;
                }

                var values = value.Split(',').Select(v => v.Trim()).ToList();
                if (values.Any(v => v is not ("added" or "changed" or "removed")) || values.Distinct(StringComparer.Ordinal).Count() != values.Count)
                {
                    Problem("can-be", place, $"{id}: `Can be` is any of added, changed and removed, each once and separated by commas, or `only added by the app`");
                    return;
                }

                thing.CanBe = values;
                return;
            }

            if (thing!.HistorySaid || value != "kept")
            {
                Problem("change-history", place, $"{id}: `Change history` is said once, as `kept`; without the line it isn't kept");
                return;
            }

            thing.HistorySaid = true;
            thing.History = true;
        }

        private void Row(string row, RequirementsPlace place)
        {
            if (part != Part.Thing)
            {
                return;
            }

            var t = thing!;
            switch (t.Table)
            {
                case 0 or 3 when Cells(row) is ["Id", "Detail", "Kind", "Rules"]:
                    if (t.Table == 3)
                    {
                        Problem("details-twice", place, $"{id}: has a second details table: a thing has one");
                    }

                    t.Table = 1;
                    return;
                case 1:
                    if (Cells(row) is not { Count: 4 } separator || separator.Any(c => !TableRule().IsMatch(c)))
                    {
                        Problem("details-table", place, $"{id}: its details table's header is followed by a line of dashes, `|---|---|---|---|`");
                    }

                    t.Table = 2;
                    return;
                case 2:
                    Detail(t, row, place);
                    return;
                default:
                    return;
            }
        }

        private static List<string> Cells(string row)
        {
            var inner = row.Trim();
            inner = inner.StartsWith('|') ? inner[1..] : inner;
            inner = inner.EndsWith('|') && !inner.EndsWith("\\|", StringComparison.Ordinal) ? inner[..^1] : inner;
            return [.. CellBreak().Split(inner).Select(c => c.Replace("\\|", "|", StringComparison.Ordinal).Trim())];
        }

        private void Detail(ThingBuilder t, string row, RequirementsPlace place)
        {
            var cells = Cells(row);
            if (cells.Count != 4)
            {
                Problem("details-row", place, $"{t.Id}: a details row has four cells: id, detail, kind and rules");
                return;
            }

            var (detailId, detailName, kindText, rulesCell) = (cells[0], cells[1], cells[2], cells[3]);
            if (!RequirementsContract.IsDetailId(detailId))
            {
                Problem("id", place, $"`{detailId}` isn't a detail's id: the thing's words, a full stop, then lower-case words joined by single hyphens");
                return;
            }

            Place(detailId, place);
            if (!RequirementsContract.IsLine(detailName))
            {
                Problem("name", place, $"{detailId}: its name must be one line of at most 200 characters");
            }

            var kind = Kind(detailId, kindText, place);
            if (kind is null)
            {
                return;
            }

            var detail = kind with { Id = detailId, Name = detailName };
            var rules = DetailRulesOf(detail, rulesCell, place, out var kindData);
            t.Details.Add(detail with { Rules = rules, ExistingData = kindData });
        }

        private RequirementsDetail? Kind(string detailId, string text, RequirementsPlace place)
        {
            RequirementsDetail Of(string kind, IReadOnlyList<string>? options = null, string? to = null, bool? many = null) =>
                new(detailId, "", kind, options, to, many, []);

            switch (text)
            {
                case "Text": return Of("text");
                case "Whole number": return Of("whole-number");
                case "Number": return Of("number");
                case "Date": return Of("date");
                case "Date and time": return Of("date-and-time");
                default: break;
            }

            if (text.StartsWith("One of:", StringComparison.Ordinal))
            {
                var options = text["One of:".Length..].Split(',').Select(o => o.Trim()).ToList();
                if (options.Count < 2 || options.Any(o => !RequirementsContract.IsLine(o)) || options.Distinct(StringComparer.Ordinal).Count() != options.Count)
                {
                    Problem("kind", place, $"{detailId}: a one-of has at least two different choices, separated by commas, each a name on one line");
                    return null;
                }

                return Of("one-of", options);
            }

            if (LinkKind().Match(text) is { Success: true } link)
            {
                var thingName = link.Groups[2].Value.Trim();
                if (!ThingNames.TryGetValue(thingName, out var thingId))
                {
                    Problem("unknown-thing", place, $"{detailId}: links to {thingName}, but no thing is called that");
                    return null;
                }

                return Of("link", to: thingId, many: link.Groups[1].Value == "Links");
            }

            Problem("unknown-kind", place, $"{detailId}: `{text}` isn't a kind of detail the language knows: Text, Whole number, Number, Date, Date and time, One of: …, Link to … or Links to …");
            return null;
        }

        private List<DetailRule> DetailRulesOf(RequirementsDetail detail, string cell, RequirementsPlace place, out ExistingData? kindData)
        {
            kindData = null;
            var result = new List<DetailRule>();
            var parts = Sentences(cell);
            var choices = 0;
            var lastWasOptional = false;
            for (var i = 0; i < parts.Count; i++)
            {
                var s = parts[i];
                DetailRule? rule = null;
                Match m;
                if (s == "Required.")
                {
                    rule = new DetailRule("", DetailRules.Required);
                    choices++;
                }
                else if (s == "Optional.")
                {
                    choices++;
                    lastWasOptional = true;
                    continue;
                }
                else if (s is "One line." or "Can run over several lines.")
                {
                    rule = new DetailRule("", DetailRules.Lines) { Lines = s == "One line." ? "one" : "several" };
                }
                else if ((m = AtMostCharacters().Match(s)).Success && int.TryParse(m.Groups[1].Value, NumberStyles.None, CultureInfo.InvariantCulture, out var characters))
                {
                    rule = new DetailRule("", DetailRules.AtMostCharacters) { Characters = characters };
                }
                else if ((m = Between().Match(s)).Success)
                {
                    rule = new DetailRule("", DetailRules.Between) { From = ReadNumber(m.Groups[1].Value, false), To = ReadNumber(m.Groups[2].Value, false) };
                }
                else if ((m = DecimalPlaces().Match(s)).Success && int.TryParse(m.Groups[1].Value, NumberStyles.None, CultureInfo.InvariantCulture, out var places))
                {
                    rule = new DetailRule("", DetailRules.DecimalPlaces) { Places = places };
                }
                else if (s is "No two the same." or "No two the same, ignoring upper and lower case.")
                {
                    rule = new DetailRule("", DetailRules.NoTwoTheSame) { IgnoringCase = s != "No two the same." };
                }
                else if ((m = StartsAs().Match(s)).Success)
                {
                    var follow = i + 1 < parts.Count ? parts[i + 1] : "";
                    if (follow is not ("People can choose otherwise." or "People can't choose otherwise."))
                    {
                        Problem("starts-as", place, $"{detail.Id}: a starting value is followed by whether people can change it: `People can choose otherwise.` or `People can't choose otherwise.` (M4-01.R3)");
                        continue;
                    }

                    i++;
                    var text = m.Groups[1].Value;
                    StartingValue value;
                    if (detail.Kind is "whole-number" or "number")
                    {
                        if (ReadNumber(text, detail.Kind == "whole-number") is not { } number)
                        {
                            Problem("starts-as", place, $"{detail.Id}: starts as {text}, which isn't a {(detail.Kind == "number" ? "number" : "whole number")}");
                            continue;
                        }

                        value = new StartingValue(null, number);
                    }
                    else
                    {
                        value = new StartingValue(text, null);
                    }

                    rule = new DetailRule("", DetailRules.StartsAs) { Value = value, PeopleCanChoose = follow == "People can choose otherwise." };
                }
                else if ((m = GivenByApp().Match(s)).Success)
                {
                    choices++;
                    rule = m.Groups[2].Success
                        ? new DetailRule("", DetailRules.GivenByApp) { Gives = "as-rule-says", See = m.Groups[2].Value }
                        : new DetailRule("", DetailRules.GivenByApp) { Gives = m.Groups[1].Value.Replace(' ', '-') };
                }
                else if ((m = LinkedRemoved().Match(s)).Success)
                {
                    var linked = m.Groups[1].Success ? m.Groups[1].Value : m.Groups[2].Value;
                    if (detail.Kind != "link" || ThingNames.GetValueOrDefault(linked) != detail.To)
                    {
                        Problem("linked-thing", place, $"{detail.Id}: `{s}` names {linked}, but {(detail.Kind == "link" ? "it links to something else" : "it isn't a link")}");
                        continue;
                    }

                    rule = new DetailRule("", DetailRules.WhenLinkedRemoved)
                    {
                        Then = m.Groups[1].Success ? "refuse" : m.Groups[3].Value == "the link" ? "unlink" : "remove-this",
                    };
                }
                else if ((m = RemovedChoiceSentence().Match(s)).Success)
                {
                    var choice = m.Groups[1].Value;
                    var slug = Slug().Replace(choice.ToLowerInvariant(), "-").Trim('-');
                    if (detail.Kind != "one-of")
                    {
                        Problem("removed-choice", place, $"{detail.Id}: `{s}` removes a choice, and only a one-of has choices");
                        continue;
                    }

                    if (slug.Length == 0 || !char.IsAsciiLetterLower(slug[0]) || !RequirementsContract.IsLine(choice))
                    {
                        Problem("removed-choice", place, $"{detail.Id}: a removed choice is a name on one line that starts with a letter");
                        continue;
                    }

                    var how = m.Groups[4].Success ? m.Groups[4].Value : null;
                    if (how is not null && !RequirementsContract.IsStatement(how))
                    {
                        Problem("removed-choice", place, $"{detail.Id}: what the upgrade does to the ones that have {choice} must be said in words");
                        continue;
                    }

                    var removed = new DetailRule($"{detail.Id}/{DetailRules.RemovedChoice}-{slug}", DetailRules.RemovedChoice)
                    {
                        Choice = choice,
                        Stage = m.Groups[2].Success ? "deactivated" : m.Groups[3].Success ? "archived" : "deleted",
                        How = how,
                    };
                    lastWasOptional = false;
                    Place(removed.Id, place);
                    result.Add(removed);
                    continue;
                }
                else if (ReadExistingData(s) is { } kindClause && i == 0)
                {
                    // The cell's first sentence is about the detail's kind (language 1.1).
                    if (kindClause.How is { } how && !RequirementsContract.IsStatement(how))
                    {
                        Problem("existing-data", place, $"{detail.Id}: how existing data is fixed must be said in words");
                    }
                    else
                    {
                        kindData = kindClause;
                    }

                    continue;
                }
                else if (ReadExistingData(s) is { } data)
                {
                    if (lastWasOptional || result.Count == 0 || result[^1].Rule is DetailRules.StartsAs or DetailRules.GivenByApp or DetailRules.WhenLinkedRemoved or DetailRules.RemovedChoice)
                    {
                        Problem("existing-data", place, $"{detail.Id}: a sentence about existing data follows the rule it is about, which can't be a starting value, a value the app gives or what happens when a linked thing is removed");
                    }
                    else if (result[^1].ExistingData is not null)
                    {
                        Problem("existing-data", place, $"{detail.Id}: says what happens to existing data twice for one rule");
                    }
                    else if (data.How is { } how && !RequirementsContract.IsStatement(how))
                    {
                        Problem("existing-data", place, $"{detail.Id}: how existing data is fixed must be said in words");
                    }
                    else
                    {
                        result[^1] = result[^1] with { ExistingData = data };
                    }

                    continue;
                }
                else
                {
                    Problem("unknown-rule", place, $"{detail.Id}: `{s}` isn't a rule the language knows; a rule it can't say is written as a rule of its own, `- **RULE-<words>:** <statement>`");
                    continue;
                }

                lastWasOptional = false;
                var ruleId = $"{detail.Id}/{rule.Rule}";
                Place(ruleId, place);
                result.Add(rule with { Id = ruleId });
            }

            if (choices != 1)
            {
                Problem("required-or-optional", place, $"{detail.Id}: says exactly one of `Required.`, `Optional.` or a `Given by the app` sentence");
            }

            return result;
        }
    }

    [GeneratedRegex(@"^(#{1,6})[ \t]+(.*?)[ \t]*$", RegexOptions.CultureInvariant)]
    private static partial Regex Heading();

    [GeneratedRegex(@"^### (THING|PERSON|SCREEN)-([a-z](?:[a-z0-9]|-(?=[a-z0-9]))*): (\S.*)$", RegexOptions.CultureInvariant)]
    private static partial Regex ConstructHeading();

    [GeneratedRegex(@"^(?:THING|PERSON|SCREEN|RULE|NEED)-", RegexOptions.CultureInvariant)]
    private static partial Regex ConstructLike();

    [GeneratedRegex(@"^[ \t]*[-*+][ \t]+(.*)$", RegexOptions.CultureInvariant)]
    private static partial Regex Bullet();

    [GeneratedRegex(@"^\*\*(RULE-[A-Za-z0-9-]*):\*\*[ \t]+(\S.*)$", RegexOptions.CultureInvariant)]
    private static partial Regex RuleBullet();

    [GeneratedRegex(@"^\*\*(NEED-[A-Za-z0-9-]*)(:\*\*|\*\* \(two people at once\):)[ \t]+(\S.*)$", RegexOptions.CultureInvariant)]
    private static partial Regex NeedBullet();

    [GeneratedRegex(@"^\*\*(Can be|Change history):\*\*(.*)$", RegexOptions.CultureInvariant)]
    private static partial Regex ThingField();

    [GeneratedRegex(@"The same thing is", RegexOptions.CultureInvariant)]
    private static partial Regex SameThingStart();

    [GeneratedRegex(@"The same thing is (a whole|one detail of a) ([^.]+)\.", RegexOptions.CultureInvariant)]
    private static partial Regex SameThingSentence();

    [GeneratedRegex(@"(?<!\\)\|", RegexOptions.CultureInvariant)]
    private static partial Regex CellBreak();

    [GeneratedRegex(@"^:?-+:?$", RegexOptions.CultureInvariant)]
    private static partial Regex TableRule();

    [GeneratedRegex(@"^(Link|Links) to (\S.*)$", RegexOptions.CultureInvariant)]
    private static partial Regex LinkKind();

    [GeneratedRegex(@"(?<=\.)\s+", RegexOptions.CultureInvariant)]
    private static partial Regex SentenceBreak();

    [GeneratedRegex(@"^At most ([1-9][0-9]*) characters\.$", RegexOptions.CultureInvariant)]
    private static partial Regex AtMostCharacters();

    [GeneratedRegex(@"^Between (-?(?:0|[1-9][0-9]*)(?:\.[0-9]+)?) and (-?(?:0|[1-9][0-9]*)(?:\.[0-9]+)?)\.$", RegexOptions.CultureInvariant)]
    private static partial Regex Between();

    [GeneratedRegex(@"^Up to ([1-9][0-9]*) decimal places?\.$", RegexOptions.CultureInvariant)]
    private static partial Regex DecimalPlaces();

    [GeneratedRegex(@"^Starts as (\S.*)\.$", RegexOptions.CultureInvariant)]
    private static partial Regex StartsAs();

    [GeneratedRegex(@"^Given by the app(?:: (who added it|when it was added)|, as (RULE-[a-z](?:[a-z0-9]|-(?=[a-z0-9]))*) says)\.$", RegexOptions.CultureInvariant)]
    private static partial Regex GivenByApp();

    [GeneratedRegex(@"^(?:A linked (\S.*) can't be removed|Removing a linked (\S.*) removes (the link|this too))\.$", RegexOptions.CultureInvariant)]
    private static partial Regex LinkedRemoved();

    [GeneratedRegex(@"^Existing data it refuses is (?:(kept as it is)|(kept, and must be fixed when it is next changed)|fixed during the upgrade: (\S.*))\.$", RegexOptions.CultureInvariant)]
    private static partial Regex ExistingDataSentence();

    [GeneratedRegex(@"^(\S.*?) is (?:(no longer offered, and ones that have it keep it)|(archived, and ones that have it must be changed soon)|deleted: during the upgrade, (\S.*))\.$", RegexOptions.CultureInvariant)]
    private static partial Regex RemovedChoiceSentence();

    [GeneratedRegex(@"[^a-z0-9]+", RegexOptions.CultureInvariant)]
    private static partial Regex Slug();

    [GeneratedRegex(@"^-?(?:0|[1-9][0-9]*)$", RegexOptions.CultureInvariant)]
    private static partial Regex WholeNumber();

    [GeneratedRegex(@"^-?(?:0|[1-9][0-9]*)(?:\.[0-9]+)?$", RegexOptions.CultureInvariant)]
    private static partial Regex Number();
}

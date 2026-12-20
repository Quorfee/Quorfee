// SPDX-FileCopyrightText: 2026 David Billingham (Quorfee)
//
// SPDX-License-Identifier: MPL-2.0

using System.Globalization;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;

namespace Quorfee.Core.Requirements;

/// <summary>
/// An app's requirements model, as contracts/requirements says: what the core reads an app's requirements documents
/// into, and the only form adapters, checks and tests use (ADR 0002). <see cref="ToJson"/> writes it as the JSON
/// document the contract's schema checks.
/// </summary>
public sealed record RequirementsModel(
    string Language,
    RequirementsApp App,
    IReadOnlyList<RequirementsPerson> People,
    IReadOnlyList<RequirementsThing> Things,
    IReadOnlyList<RequirementsRule> Rules,
    IReadOnlyList<RequirementsNeed> Needs,
    IReadOnlyList<RequirementsScreen> Screens)
{
    /// <summary>Where each construct, detail and detail rule was written, by id, so a problem can point at it.</summary>
    internal IReadOnlyDictionary<string, RequirementsPlace> Places { get; init; } = new Dictionary<string, RequirementsPlace>(StringComparer.Ordinal);

    /// <summary>The place an id was written, when the model was read from documents.</summary>
    public RequirementsPlace? PlaceOf(string id) => Places.TryGetValue(id, out var place) ? place : null;

    /// <summary>Writes the model as the JSON document <c>requirements.schema.json</c> checks, with its fields in the contract's order.</summary>
    public string ToJson()
    {
        using var stream = new MemoryStream();
        using (var json = new Utf8JsonWriter(stream, new JsonWriterOptions { Indented = true, Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping }))
        {
            json.WriteStartObject();
            json.WriteString("language", Language);
            json.WriteStartObject("app");
            json.WriteString("name", App.Name);
            Optional(json, "description", App.Description);
            json.WriteEndObject();

            if (People.Count > 0)
            {
                json.WriteStartArray("people");
                foreach (var person in People)
                {
                    json.WriteStartObject();
                    json.WriteString("id", person.Id);
                    json.WriteString("name", person.Name);
                    Optional(json, "description", person.Description);
                    if (person.Can.Count > 0)
                    {
                        Strings(json, "can", person.Can);
                    }

                    json.WriteEndObject();
                }

                json.WriteEndArray();
            }

            json.WriteStartArray("things");
            foreach (var thing in Things)
            {
                json.WriteStartObject();
                json.WriteString("id", thing.Id);
                json.WriteString("name", thing.Name);
                Optional(json, "description", thing.Description);
                Strings(json, "can-be", thing.CanBe);
                json.WriteBoolean("history", thing.History);
                json.WriteStartArray("details");
                foreach (var detail in thing.Details)
                {
                    WriteDetail(json, detail);
                }

                json.WriteEndArray();
                json.WriteEndObject();
            }

            json.WriteEndArray();

            if (Rules.Count > 0)
            {
                json.WriteStartArray("rules");
                foreach (var rule in Rules)
                {
                    json.WriteStartObject();
                    json.WriteString("id", rule.Id);
                    json.WriteString("statement", rule.Statement);
                    Optional(json, "on", rule.On);
                    WriteExistingData(json, rule.ExistingData);
                    json.WriteEndObject();
                }

                json.WriteEndArray();
            }

            if (Needs.Count > 0)
            {
                json.WriteStartArray("needs");
                foreach (var need in Needs)
                {
                    json.WriteStartObject();
                    json.WriteString("id", need.Id);
                    json.WriteString("kind", need.Kind);
                    json.WriteString("statement", need.Statement);
                    if (need.SameThing.Count > 0)
                    {
                        json.WriteStartArray("same-thing");
                        foreach (var same in need.SameThing)
                        {
                            json.WriteStartObject();
                            json.WriteString("thing", same.Thing);
                            json.WriteString("is", same.Is);
                            json.WriteEndObject();
                        }

                        json.WriteEndArray();
                    }

                    json.WriteEndObject();
                }

                json.WriteEndArray();
            }

            if (Screens.Count > 0)
            {
                json.WriteStartArray("screens");
                foreach (var screen in Screens)
                {
                    json.WriteStartObject();
                    json.WriteString("id", screen.Id);
                    json.WriteString("name", screen.Name);
                    Optional(json, "description", screen.Description);
                    Strings(json, "statements", screen.Statements);
                    json.WriteEndObject();
                }

                json.WriteEndArray();
            }

            json.WriteEndObject();
        }

        return Encoding.UTF8.GetString(stream.ToArray()) + "\n";
    }

    private static void WriteDetail(Utf8JsonWriter json, RequirementsDetail detail)
    {
        json.WriteStartObject();
        json.WriteString("id", detail.Id);
        json.WriteString("name", detail.Name);
        json.WriteString("kind", detail.Kind);
        if (detail.Options is { } options)
        {
            Strings(json, "options", options);
        }

        if (detail.To is { } to)
        {
            json.WriteString("to", to);
            json.WriteBoolean("many", detail.Many ?? false);
        }

        WriteExistingData(json, detail.ExistingData);
        json.WriteStartArray("rules");
        foreach (var rule in detail.Rules)
        {
            json.WriteStartObject();
            json.WriteString("id", rule.Id);
            json.WriteString("rule", rule.Rule);
            switch (rule.Rule)
            {
                case DetailRules.AtMostCharacters:
                    json.WriteNumber("characters", rule.Characters!.Value);
                    break;
                case DetailRules.Lines:
                    json.WriteString("lines", rule.Lines);
                    break;
                case DetailRules.Between:
                    json.WriteNumber("from", rule.From!.Value);
                    json.WriteNumber("to", rule.To!.Value);
                    break;
                case DetailRules.DecimalPlaces:
                    json.WriteNumber("places", rule.Places!.Value);
                    break;
                case DetailRules.NoTwoTheSame:
                    json.WriteBoolean("ignoring-case", rule.IgnoringCase ?? false);
                    break;
                case DetailRules.StartsAs:
                    if (rule.Value is { Number: { } number })
                    {
                        json.WriteNumber("value", number);
                    }
                    else
                    {
                        json.WriteString("value", rule.Value?.Text);
                    }

                    json.WriteBoolean("people-can-choose", rule.PeopleCanChoose ?? false);
                    break;
                case DetailRules.GivenByApp:
                    json.WriteString("gives", rule.Gives);
                    Optional(json, "see", rule.See);
                    break;
                case DetailRules.WhenLinkedRemoved:
                    json.WriteString("then", rule.Then);
                    break;
                case DetailRules.RemovedChoice:
                    json.WriteString("choice", rule.Choice);
                    json.WriteString("stage", rule.Stage);
                    Optional(json, "how", rule.How);
                    break;
                default:
                    break;
            }

            WriteExistingData(json, rule.ExistingData);
            json.WriteEndObject();
        }

        json.WriteEndArray();
        json.WriteEndObject();
    }

    private static void WriteExistingData(Utf8JsonWriter json, ExistingData? data)
    {
        if (data is null)
        {
            return;
        }

        json.WriteStartObject("existing-data");
        json.WriteString("then", data.Then);
        Optional(json, "how", data.How);
        json.WriteEndObject();
    }

    private static void Optional(Utf8JsonWriter json, string name, string? value)
    {
        if (value is not null)
        {
            json.WriteString(name, value);
        }
    }

    private static void Strings(Utf8JsonWriter json, string name, IEnumerable<string> values)
    {
        json.WriteStartArray(name);
        foreach (var value in values)
        {
            json.WriteStringValue(value);
        }

        json.WriteEndArray();
    }
}

/// <summary>The app the requirements describe.</summary>
public sealed record RequirementsApp(string Name, string? Description);

/// <summary>A kind of person who uses the app, and what they may do, in their own words.</summary>
public sealed record RequirementsPerson(string Id, string Name, string? Description, IReadOnlyList<string> Can);

/// <summary>Something the app keeps.</summary>
/// <param name="CanBe">What people can do to one: any of <c>added</c>, <c>changed</c>, <c>removed</c>.</param>
/// <param name="History">Whether the app keeps every change to one.</param>
public sealed record RequirementsThing(string Id, string Name, string? Description, IReadOnlyList<string> CanBe, bool History, IReadOnlyList<RequirementsDetail> Details);

/// <summary>One piece of a thing, with its kind and its rules.</summary>
/// <param name="Kind">One of <see cref="RequirementsContract.Kinds"/>.</param>
/// <param name="Options">For a one-of: its choices, in the order people see them.</param>
/// <param name="To">For a link: the id of the thing it links to.</param>
/// <param name="Many">For a link: whether it links to any number of that thing.</param>
public sealed record RequirementsDetail(string Id, string Name, string Kind, IReadOnlyList<string>? Options, string? To, bool? Many, IReadOnlyList<DetailRule> Rules)
{
    /// <summary>What happens to data already kept when the detail's kind changes, when it says (language 1.1).</summary>
    public ExistingData? ExistingData { get; init; }
}

/// <summary>
/// One of a detail's rules. <see cref="Rule"/> names it, as in <see cref="DetailRules"/>, and only the values that rule
/// takes are set.
/// </summary>
public sealed record DetailRule(string Id, string Rule)
{
    /// <summary>For at-most-characters: the most characters.</summary>
    public int? Characters { get; init; }

    /// <summary>For lines: <c>one</c> or <c>several</c>.</summary>
    public string? Lines { get; init; }

    /// <summary>For between: the smallest value, included.</summary>
    public decimal? From { get; init; }

    /// <summary>For between: the largest value, included.</summary>
    public decimal? To { get; init; }

    /// <summary>For decimal-places: the most decimal places kept.</summary>
    public int? Places { get; init; }

    /// <summary>For no-two-the-same: whether texts are compared ignoring upper and lower case.</summary>
    public bool? IgnoringCase { get; init; }

    /// <summary>For starts-as: the value a new one starts with.</summary>
    public StartingValue? Value { get; init; }

    /// <summary>For starts-as: whether the person adding one can choose another value.</summary>
    public bool? PeopleCanChoose { get; init; }

    /// <summary>For given-by-app: <c>who-added-it</c>, <c>when-it-was-added</c> or <c>as-rule-says</c>.</summary>
    public string? Gives { get; init; }

    /// <summary>For given-by-app as a rule says: the id of that rule of its own.</summary>
    public string? See { get; init; }

    /// <summary>For when-linked-removed: <c>refuse</c>, <c>unlink</c> or <c>remove-this</c>.</summary>
    public string? Then { get; init; }

    /// <summary>What happens to data already kept that the rule now refuses, when it says.</summary>
    public ExistingData? ExistingData { get; init; }

    /// <summary>For removed-choice: the choice a one-of no longer offers.</summary>
    public string? Choice { get; init; }

    /// <summary>For removed-choice: <c>deactivated</c>, <c>archived</c> or <c>deleted</c>.</summary>
    public string? Stage { get; init; }

    /// <summary>For removed-choice, deleted: what the upgrade does to the ones that have it, in the users' words.</summary>
    public string? How { get; init; }
}

/// <summary>A starting value: a text or one of a one-of's options (<see cref="Text"/>), or a number (<see cref="Number"/>).</summary>
public sealed record StartingValue(string? Text, decimal? Number)
{
    public override string ToString() => Number is { } number ? number.ToString(CultureInfo.InvariantCulture) : Text ?? "";
}

/// <summary>
/// What happens to data already kept that a tightened rule now refuses (M4-01.R5): <c>keep</c>,
/// <c>fix-at-next-change</c> or <c>fix-on-upgrade</c>, with <see cref="How"/>.
/// </summary>
public sealed record ExistingData(string Then, string? How);

/// <summary>A rule of its own: something that must always be true that no single detail's rules say.</summary>
/// <param name="On">The thing it was written with, if any.</param>
public sealed record RequirementsRule(string Id, string Statement, string? On, ExistingData? ExistingData);

/// <summary>A goal that isn't about one feature.</summary>
/// <param name="Kind"><c>general</c> or <c>two-people-at-once</c>.</param>
/// <param name="SameThing">For two people at once: what counts as the same thing, for each thing it covers.</param>
public sealed record RequirementsNeed(string Id, string Kind, string Statement, IReadOnlyList<SameThing> SameThing);

/// <summary>For a thing a two-people-at-once need covers: whether the same thing is a <c>whole</c> one or <c>one-detail</c>.</summary>
public sealed record SameThing(string Thing, string Is);

/// <summary>What people see and can do in one place, never how it looks.</summary>
public sealed record RequirementsScreen(string Id, string Name, string? Description, IReadOnlyList<string> Statements);

/// <summary>Where something was written: a document, and the line in it, counted from 1.</summary>
public sealed record RequirementsPlace(string Path, int Line);

/// <summary>The names of a detail's rules in the model, and the other fixed words of the model.</summary>
public static class DetailRules
{
    public const string Required = "required";
    public const string AtMostCharacters = "at-most-characters";
    public const string Lines = "lines";
    public const string Between = "between";
    public const string DecimalPlaces = "decimal-places";
    public const string NoTwoTheSame = "no-two-the-same";
    public const string StartsAs = "starts-as";
    public const string GivenByApp = "given-by-app";
    public const string WhenLinkedRemoved = "when-linked-removed";
    public const string RemovedChoice = "removed-choice";

    /// <summary>The stages of a removed choice, in the order they go (language 1.1).</summary>
    public static readonly IReadOnlyList<string> Stages = ["deactivated", "archived", "deleted"];
}

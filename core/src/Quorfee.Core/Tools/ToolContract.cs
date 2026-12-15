// SPDX-FileCopyrightText: 2026 David Billingham (Quorfee)
//
// SPDX-License-Identifier: MPL-2.0

using System.Text.Json;

namespace Quorfee.Core.Tools;

/// <summary>One tool, as the tool server contract's schema describes it.</summary>
/// <param name="Name">The tool's name, such as <c>status</c>.</param>
/// <param name="Title">A short title for people.</param>
/// <param name="Description">What it does, in plain words.</param>
/// <param name="InputSchema">The JSON Schema for its input, as the contract's <c>$defs/inputs</c> gives it.</param>
public sealed record ToolDefinition(string Name, string Title, string Description, JsonElement InputSchema);

/// <summary>
/// The tool server contract (contracts/tool-server, format tool-server/1), read from its schema, which is built into
/// the core so the schema stays the source of truth for every tool's input (ADR 0001, rule 1).
/// </summary>
public static class ToolContract
{
    /// <summary>The format every tool result carries.</summary>
    public const string Format = "tool-server/1";

    private const string Resource = "contracts/tool-server/tool-server.schema.json";

    private static readonly Lazy<(IReadOnlyList<ToolDefinition> Tools, JsonElement Result)> Loaded = new(Load);

    /// <summary>Every tool, in the order the contract lists them.</summary>
    public static IReadOnlyList<ToolDefinition> Tools => Loaded.Value.Tools;

    /// <summary>The JSON Schema every tool's result meets: the contract's <c>$defs/result</c>.</summary>
    public static JsonElement ResultSchema => Loaded.Value.Result;

    /// <summary>The tool with this name, or null when Quorfee has none.</summary>
    public static ToolDefinition? Find(string name) => Tools.FirstOrDefault(t => t.Name == name);

    private static (IReadOnlyList<ToolDefinition>, JsonElement) Load()
    {
        using var stream = typeof(ToolContract).Assembly.GetManifestResourceStream(Resource)
            ?? throw new InvalidOperationException($"The core was built without {Resource}.");
        using var schema = JsonDocument.Parse(stream);
        var defs = schema.RootElement.GetProperty("$defs");
        var tools = new List<ToolDefinition>();
        foreach (var input in defs.GetProperty("inputs").EnumerateObject())
        {
            tools.Add(new(
                input.Name,
                input.Value.GetProperty("title").GetString()!,
                input.Value.GetProperty("description").GetString()!,
                input.Value.Clone()));
        }

        return (tools, defs.GetProperty("result").Clone());
    }
}

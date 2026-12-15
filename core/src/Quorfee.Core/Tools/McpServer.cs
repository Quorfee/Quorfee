// SPDX-FileCopyrightText: 2026 David Billingham (Quorfee)
//
// SPDX-License-Identifier: MPL-2.0

using System.Text;
using System.Text.Json;

namespace Quorfee.Core.Tools;

/// <summary>
/// The tool server over the Model Context Protocol: JSON-RPC 2.0 messages, one per line, on standard input and
/// output (the tool server contract's first way in). It only carries calls to and from <see cref="ToolServer"/>.
/// </summary>
public sealed class McpServer
{
    /// <summary>The protocol versions understood, newest first. Asked for another, the server answers with the first.</summary>
    public static readonly IReadOnlyList<string> Versions = ["2025-06-18", "2025-03-26", "2024-11-05"];

    /// <summary>The first version whose tools carry an output schema and whose results carry structured content.</summary>
    private const string StructuredFrom = "2025-06-18";

    private const string Transport = "mcp";

    private readonly ToolServer server;
    private readonly string? token;
    private readonly string serverVersion;
    private string version = Versions[0];

    /// <param name="server">The tools, behind their gate.</param>
    /// <param name="token">The caller's token: the QUORFEE_TOKEN the client started the server with, if any.</param>
    /// <param name="serverVersion">Quorfee's version, as the handshake gives it.</param>
    public McpServer(ToolServer server, string? token, string serverVersion)
    {
        this.server = server;
        this.token = token;
        this.serverVersion = serverVersion;
    }

    /// <summary>Answers each message from <paramref name="input"/> on <paramref name="output"/> until the input ends.</summary>
    public void Run(TextReader input, TextWriter output)
    {
        while (input.ReadLine() is { } line)
        {
            if (line.Trim().Length == 0)
            {
                continue;
            }

            if (Handle(line) is { } answer)
            {
                output.Write(answer);
                output.Write('\n');
                output.Flush();
            }
        }
    }

    /// <summary>The answer to one message, as one line of JSON, or null when it needs none.</summary>
    public string? Handle(string line)
    {
        JsonDocument document;
        try
        {
            document = JsonDocument.Parse(line);
        }
        catch (JsonException)
        {
            return Error(null, -32700, "The message isn't JSON.");
        }

        using (document)
        {
            var message = document.RootElement;
            if (message.ValueKind != JsonValueKind.Object)
            {
                return Error(null, -32600, "A message must be one JSON-RPC 2.0 request or notification. Batches aren't accepted.");
            }

            var hasId = message.TryGetProperty("id", out var id) && id.ValueKind is JsonValueKind.String or JsonValueKind.Number;
            if (!message.TryGetProperty("method", out var method) || method.ValueKind != JsonValueKind.String)
            {
                // An answer from the client to a request the server never sends: nothing to do.
                return message.TryGetProperty("result", out _) || message.TryGetProperty("error", out _)
                    ? null
                    : Error(hasId ? id : null, -32600, "A request needs a method.");
            }

            if (!message.TryGetProperty("jsonrpc", out var jsonrpc) || jsonrpc.ValueKind != JsonValueKind.String || jsonrpc.GetString() != "2.0")
            {
                return Error(hasId ? id : null, -32600, "A message must say \"jsonrpc\": \"2.0\".");
            }

            if (!hasId)
            {
                // A notification. notifications/initialized and the rest need no answer.
                return null;
            }

            var parameters = message.TryGetProperty("params", out var p) && p.ValueKind == JsonValueKind.Object ? p : default;
            try
            {
                return method.GetString() switch
                {
                    "initialize" => Initialize(id, parameters),
                    "ping" => Answer(id, w => { w.WriteStartObject(); w.WriteEndObject(); }),
                    "tools/list" => ListTools(id),
                    "tools/call" => CallTool(id, parameters),
                    var other => Error(id, -32601, $"The server has no method \"{other}\"."),
                };
            }
            catch (Exception e) when (e is not OutOfMemoryException)
            {
                return Error(id, -32603, "The server stopped this request because of an unexpected failure.");
            }
        }
    }

    private string Initialize(JsonElement id, JsonElement parameters)
    {
        var asked = parameters.ValueKind == JsonValueKind.Object && parameters.TryGetProperty("protocolVersion", out var v) && v.ValueKind == JsonValueKind.String
            ? v.GetString()
            : null;
        version = asked is not null && Versions.Contains(asked) ? asked : Versions[0];
        return Answer(id, w =>
        {
            w.WriteStartObject();
            w.WriteString("protocolVersion", version);
            w.WriteStartObject("capabilities");
            w.WriteStartObject("tools");
            w.WriteBoolean("listChanged", false);
            w.WriteEndObject();
            w.WriteEndObject();
            w.WriteStartObject("serverInfo");
            w.WriteString("name", "quorfee");
            w.WriteString("version", serverVersion);
            w.WriteEndObject();
            w.WriteString("instructions", "Quorfee's tools work on one suite repository: the one this server was started for. Start with the status tool.");
            w.WriteEndObject();
        });
    }

    private bool Structured => string.CompareOrdinal(version, StructuredFrom) >= 0;

    private string ListTools(JsonElement id)
    {
        if (server.Admit(Transport, token, "tools/list", "none", logAllowed: true, out _) is { } refused)
        {
            return Refused(id, refused);
        }

        return Answer(id, w =>
        {
            w.WriteStartObject();
            w.WritePropertyName("tools");
            ToolServer.WriteTools(w, Structured);
            w.WriteEndObject();
        });
    }

    private string CallTool(JsonElement id, JsonElement parameters)
    {
        var name = parameters.ValueKind == JsonValueKind.Object && parameters.TryGetProperty("name", out var n) && n.ValueKind == JsonValueKind.String
            ? n.GetString()!
            : "";
        var request = $"tools/call {name}";
        if (server.Admit(Transport, token, request, name, logAllowed: false, out var caller) is { } refused)
        {
            return Refused(id, refused);
        }

        using var empty = JsonDocument.Parse("{}");
        var arguments = parameters.ValueKind == JsonValueKind.Object && parameters.TryGetProperty("arguments", out var a) ? a : empty.RootElement;
        var result = server.Run(Transport, caller!, request, name, arguments);
        if (result.Tool == "none" || result.Problems.Any(p => p.Code == "input-not-object"))
        {
            return Error(id, -32602, result.Problems[0].Message, result);
        }

        if (result.Outcome == "error")
        {
            return Error(id, -32603, result.Problems[0].Message, result);
        }

        return Answer(id, w =>
        {
            w.WriteStartObject();
            w.WriteStartArray("content");
            w.WriteStartObject();
            w.WriteString("type", "text");
            w.WriteString("text", ToolServer.Json(result));
            w.WriteEndObject();
            w.WriteEndArray();
            if (Structured)
            {
                w.WritePropertyName("structuredContent");
                ToolServer.WriteResult(w, result);
            }

            w.WriteBoolean("isError", result.Outcome != "done");
            w.WriteEndObject();
        });
    }

    private static string Refused(JsonElement id, ToolResult refused) => refused.Outcome == "unauthenticated"
        ? Error(id, -32001, refused.Problems[0].Message, refused)
        : Error(id, -32003, refused.Problems[0].Message, refused);

    private static string Answer(JsonElement id, Action<Utf8JsonWriter> result) => Message(w =>
    {
        id.WriteTo(w);
    }, w =>
    {
        w.WritePropertyName("result");
        result(w);
    });

    private static string Error(JsonElement? id, int code, string text, ToolResult? data = null) => Message(w =>
    {
        if (id is { } given)
        {
            given.WriteTo(w);
        }
        else
        {
            w.WriteNullValue();
        }
    }, w =>
    {
        w.WriteStartObject("error");
        w.WriteNumber("code", code);
        w.WriteString("message", text);
        if (data is not null)
        {
            w.WritePropertyName("data");
            ToolServer.WriteResult(w, data);
        }

        w.WriteEndObject();
    });

    private static string Message(Action<Utf8JsonWriter> id, Action<Utf8JsonWriter> body)
    {
        using var stream = new MemoryStream();
        using (var w = ToolServer.Writer(stream))
        {
            w.WriteStartObject();
            w.WriteString("jsonrpc", "2.0");
            w.WritePropertyName("id");
            id(w);
            body(w);
            w.WriteEndObject();
        }

        return Encoding.UTF8.GetString(stream.ToArray());
    }
}

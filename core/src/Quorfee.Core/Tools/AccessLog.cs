// SPDX-FileCopyrightText: 2026 David Billingham (Quorfee)
//
// SPDX-License-Identifier: MPL-2.0

using System.Text;
using System.Text.Json;

namespace Quorfee.Core.Tools;

/// <summary>
/// The tool server's access log (the tool server contract's The access log): one JSON object per line for every
/// call that needs a caller, allowed or not. It never holds a token, a tool's input or anything from the suite.
/// </summary>
public sealed class AccessLog
{
    /// <summary>The log's file, in Quorfee's folder beside the callers.</summary>
    public const string FileName = "access.log";

    private static readonly Lock Writing = new();

    public AccessLog(string home)
    {
        FilePath = Path.Combine(home, FileName);
    }

    public string FilePath { get; }

    /// <summary>Adds one line. A log that can't be written stops the call, so no call goes unlogged.</summary>
    /// <param name="transport"><c>mcp</c> or <c>http</c>.</param>
    /// <param name="caller">The caller, or null when unauthenticated.</param>
    /// <param name="request">The method, <c>tools/call &lt;tool&gt;</c>, or the HTTP method and path.</param>
    /// <param name="decision">What the authorisation hook decided.</param>
    /// <param name="outcome">The tool's outcome, for a call that ran.</param>
    public void Write(string transport, Caller? caller, string request, ToolDecision decision, string? outcome = null)
    {
        using var stream = new MemoryStream();
        using (var w = new Utf8JsonWriter(stream))
        {
            w.WriteStartObject();
            w.WriteString("time", DateTimeOffset.UtcNow);
            w.WriteString("transport", transport);
            if (caller is null)
            {
                w.WriteNull("caller");
            }
            else
            {
                w.WriteString("caller", caller.Name);
            }

            w.WriteString("request", request);
            w.WriteString("decision", decision switch
            {
                ToolDecision.Allowed => "allowed",
                ToolDecision.Unauthenticated => "unauthenticated",
                _ => "forbidden",
            });
            if (outcome is not null)
            {
                w.WriteString("outcome", outcome);
            }

            w.WriteEndObject();
        }

        var line = Encoding.UTF8.GetString(stream.ToArray()) + "\n";
        lock (Writing)
        {
            var directory = Path.GetDirectoryName(FilePath)!;
            Directory.CreateDirectory(directory);
            var isNew = !File.Exists(FilePath);
            File.AppendAllText(FilePath, line);
            if (isNew)
            {
                CallerStore.OwnerOnly(FilePath);
            }
        }
    }
}

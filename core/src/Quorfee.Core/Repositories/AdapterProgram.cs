// SPDX-FileCopyrightText: 2026 David Billingham (Quorfee)
//
// SPDX-License-Identifier: MPL-2.0

using System.Diagnostics;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace Quorfee.Core.Repositories;

/// <summary>How an adapter's program answered one operation (ADR 0003, decision 2).</summary>
public enum AdapterStatus
{
    /// <summary>The operation was done; the result holds what it returns.</summary>
    Done,

    /// <summary>The work stops for a choice; the informers say what it is.</summary>
    NeedsChoice,

    /// <summary>The request is outside what the adapter can do; the reason is in users' terms.</summary>
    Refused,

    /// <summary>The operation failed, or the program couldn't be run or didn't answer as the protocol says.</summary>
    Failed,
}

/// <summary>One informer an adapter raised: what it is about, the options and the one it recommends (INFORMERS.md).</summary>
public sealed record AdapterInformer(string Summary, IReadOnlyList<(string Choice, string Consequence)> Options, string? Recommended)
{
    /// <summary>The informer in plain words, on one line.</summary>
    public override string ToString() =>
        Options.Count == 0 ? Summary : $"{Summary} Options: {string.Join("; ", Options.Select(o => $"{o.Choice} ({o.Consequence})"))}." + (Recommended is null ? "" : $" Recommended: {Recommended}.");
}

/// <summary>An adapter program's response to one operation.</summary>
/// <param name="Status">How it answered.</param>
/// <param name="Result">The result, when it is done; otherwise what it gave, such as a reason.</param>
/// <param name="Informers">The informers it raised.</param>
public sealed record AdapterResponse(AdapterStatus Status, JsonObject Result, IReadOnlyList<AdapterInformer> Informers)
{
    /// <summary>The reason a refused or failed operation gave, or a plain default.</summary>
    public string Reason => Result["reason"] is JsonValue v && v.TryGetValue<string>(out var s) && !string.IsNullOrWhiteSpace(s) ? s : "The repository adapter gave no reason.";

    /// <summary>A failed response, for a program that couldn't be run or didn't answer as the protocol says.</summary>
    public static AdapterResponse Fail(string reason) => new(AdapterStatus.Failed, new JsonObject { ["reason"] = reason }, []);
}

/// <summary>Runs one operation of an adapter's program. The core's only way to reach an adapter (ADR 0003).</summary>
public interface IAdapterProgram
{
    /// <summary>Runs one operation in <paramref name="workingFolder"/>, and returns the response.</summary>
    AdapterResponse Run(string capability, string operation, JsonObject input, string workingFolder);
}

/// <summary>
/// An adapter program run as ADR 0003 decides: one process per operation, a JSON request on standard input, a JSON
/// response on standard output. Standard error is a log, never parsed. It runs from an argument list with no shell,
/// in the repository's folder only, with nothing but its own environment.
/// </summary>
public sealed class ProcessAdapterProgram : IAdapterProgram
{
    /// <summary>The protocol version this core speaks.</summary>
    public const string Protocol = "1.0";

    private readonly TimeSpan _timeout;

    /// <summary>A program started one way: the program and its arguments.</summary>
    public ProcessAdapterProgram(IReadOnlyList<string> command, TimeSpan? timeout = null)
        : this([command], timeout)
    {
    }

    /// <summary>
    /// A program that may be started in several ways, tried in order until one starts, as one package may need on
    /// different operating systems, where the same runtime goes by different names.
    /// </summary>
    public ProcessAdapterProgram(IReadOnlyList<IReadOnlyList<string>> ways, TimeSpan? timeout = null)
    {
        Ways = ways;
        _timeout = timeout ?? TimeSpan.FromMinutes(10);
    }

    /// <summary>The ways to start the program, each a program and its arguments.</summary>
    public IReadOnlyList<IReadOnlyList<string>> Ways { get; }

    /// <summary>The way that started last, once one has.</summary>
    private IReadOnlyList<string>? _started;

    public AdapterResponse Run(string capability, string operation, JsonObject input, string workingFolder)
    {
        var tried = new List<string>();
        foreach (var way in _started is null ? Ways : [_started])
        {
            var response = RunOnce(way, capability, operation, input, workingFolder, out var notFound);
            if (!notFound)
            {
                _started = way;
                return response;
            }

            tried.Add(way[0]);
        }

        return AdapterResponse.Fail($"The repository adapter's program couldn't be started: none of {string.Join(", ", tried.Distinct())} was found. Check that what it needs is installed.");
    }

    private AdapterResponse RunOnce(IReadOnlyList<string> command, string capability, string operation, JsonObject input, string workingFolder, out bool notFound)
    {
        notFound = false;
        var request = new JsonObject
        {
            ["protocol"] = Protocol,
            ["capability"] = capability,
            ["operation"] = operation,
            ["input"] = input.DeepClone(),
        };
        var start = new ProcessStartInfo(command[0])
        {
            WorkingDirectory = workingFolder,
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            StandardInputEncoding = new UTF8Encoding(false),
            StandardOutputEncoding = Encoding.UTF8,
            StandardErrorEncoding = Encoding.UTF8,
        };
        foreach (var argument in command.Skip(1))
        {
            start.ArgumentList.Add(argument);
        }

        string output;
        string log;
        try
        {
            // The command is the adapter's, as its package names it, and the owner chose the package. It runs from
            // an argument list with no shell, so nothing is injected.
            using var process = Process.Start(start); // nosemgrep
            if (process is null)
            {
                return AdapterResponse.Fail($"The repository adapter's program, {command[0]}, couldn't be started.");
            }

            var errors = process.StandardError.ReadToEndAsync();
            var reading = process.StandardOutput.ReadToEndAsync();
            process.StandardInput.Write(request.ToJsonString());
            process.StandardInput.Close();
            if (!process.WaitForExit(_timeout))
            {
                process.Kill(entireProcessTree: true);
                return AdapterResponse.Fail($"The repository adapter didn't answer {operation} within {_timeout.TotalMinutes:0} minutes, so it was stopped.");
            }

            output = reading.GetAwaiter().GetResult();
            log = errors.GetAwaiter().GetResult();
        }
        catch (System.ComponentModel.Win32Exception)
        {
            // The program isn't there, or can't be started: the next way is tried.
            notFound = true;
            return AdapterResponse.Fail($"The repository adapter's program, {command[0]}, couldn't be started.");
        }
        catch (Exception e) when (e is IOException or InvalidOperationException)
        {
            return AdapterResponse.Fail($"The repository adapter's program, {command[0]}, couldn't be run: {e.Message}.");
        }

        return Parse(output, log);
    }

    /// <summary>Reads a response as the protocol says it is written. Anything else is a failure, with the program's log.</summary>
    public static AdapterResponse Parse(string output, string log = "")
    {
        JsonNode? node;
        try
        {
            node = JsonNode.Parse(output);
        }
        catch (JsonException)
        {
            node = null;
        }

        var tail = string.IsNullOrWhiteSpace(log) ? "" : $" Its log says: {log.Trim().Split('\n')[^1].Trim()}";
        if (node is not JsonObject response || response["status"] is not JsonValue statusValue || !statusValue.TryGetValue<string>(out var statusText))
        {
            return AdapterResponse.Fail($"The repository adapter didn't answer with a response the adapter protocol allows.{tail}");
        }

        AdapterStatus? status = statusText switch
        {
            "done" => AdapterStatus.Done,
            "needs-choice" => AdapterStatus.NeedsChoice,
            "refused" => AdapterStatus.Refused,
            "failed" => AdapterStatus.Failed,
            _ => null,
        };
        if (status is null || response["result"] is not JsonObject result)
        {
            return AdapterResponse.Fail($"The repository adapter answered with a status or result the adapter protocol doesn't allow.{tail}");
        }

        var informers = new List<AdapterInformer>();
        if (response["informers"] is JsonArray list)
        {
            foreach (var item in list.OfType<JsonObject>())
            {
                var summary = Text(item["summary"]);
                if (string.IsNullOrWhiteSpace(summary))
                {
                    continue;
                }

                var options = (item["options"] as JsonArray ?? [])
                    .OfType<JsonObject>()
                    .Select(o => (Text(o["choice"]) ?? "", Text(o["consequence"]) ?? ""))
                    .Where(o => o.Item1.Length > 0)
                    .ToList();
                informers.Add(new(summary!, options, Text(item["recommended"])));
            }
        }

        if (status == AdapterStatus.NeedsChoice && informers.Count == 0)
        {
            return AdapterResponse.Fail($"The repository adapter stopped for a choice without saying what it was.{tail}");
        }

        return new(status.Value, (JsonObject)result.DeepClone(), informers);
    }

    private static string? Text(JsonNode? node) => node is JsonValue v && v.TryGetValue<string>(out var s) ? s : null;
}

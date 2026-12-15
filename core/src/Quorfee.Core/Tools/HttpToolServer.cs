// SPDX-FileCopyrightText: 2026 David Billingham (Quorfee)
//
// SPDX-License-Identifier: MPL-2.0

using System.Net;
using System.Text;
using System.Text.Json;
using Quorfee.Core.Suites;

namespace Quorfee.Core.Tools;

/// <summary>
/// The tool server's chat endpoint: JSON over HTTP, on this machine's loopback address only (the tool server
/// contract's second way in). It only carries calls to and from <see cref="ToolServer"/>, one request at a time.
/// </summary>
public sealed class HttpToolServer : IDisposable
{
    /// <summary>The port it listens on when none is given.</summary>
    public const int DefaultPort = 47100;

    /// <summary>The largest request body accepted, in bytes.</summary>
    public const int MaxBody = 1024 * 1024;

    private const string Transport = "http";

    private readonly ToolServer server;
    private readonly HttpListener listener = new();

    public HttpToolServer(ToolServer server, int port)
    {
        this.server = server;
        Port = port;
        listener.Prefixes.Add($"http://localhost:{port}/");
    }

    public int Port { get; }

    /// <summary>Starts listening. Throws <see cref="HttpListenerException"/> when the port can't be listened on.</summary>
    public void Start() => listener.Start();

    /// <summary>Answers requests, one at a time, until <paramref name="stop"/> is cancelled.</summary>
    public async Task RunAsync(CancellationToken stop)
    {
        using var registration = stop.Register(listener.Stop);
        while (!stop.IsCancellationRequested)
        {
            HttpListenerContext context;
            try
            {
                context = await listener.GetContextAsync().ConfigureAwait(false);
            }
            catch (Exception e) when (e is HttpListenerException or ObjectDisposedException or InvalidOperationException && stop.IsCancellationRequested)
            {
                break;
            }

            try
            {
                Handle(context);
            }
            catch (Exception e) when (e is HttpListenerException or IOException or ObjectDisposedException)
            {
                // The caller went away part-way, or the listener already answered (such as a 411 for a POST with
                // no length): nothing more to send.
            }
            catch (Exception e) when (e is not OutOfMemoryException)
            {
                // One request's failure never stops the server: say so to that caller, if it can still be told.
                var log = server.WriteFailureLog(e);
                TrySend(context, 500, new ToolResult("none", "error")
                {
                    Problems = [new("unexpected-failure", log, log is null
                        ? "The request stopped because of an unexpected failure, and no log of it could be written. The server is still running."
                        : $"The request stopped because of an unexpected failure. The details are in {log}. The server is still running.")],
                });
            }
        }
    }

    private void Handle(HttpListenerContext context)
    {
        var request = context.Request;
        var path = request.Url?.AbsolutePath ?? "/";
        var described = $"{request.HttpMethod} {path}";
        // Only from this machine, whatever the listener binds to: on some systems it listens on every address and
        // only matches the Host header, which another machine could send.
        if (request.RemoteEndPoint is not { } remote || !IPAddress.IsLoopback(remote.Address))
        {
            server.Settings.Log.Write(Transport, null, described, ToolDecision.Forbidden);
            Send(context, 403, new ToolResult("none", "forbidden")
            {
                Problems = [new("not-this-machine", null, "This server answers only requests from this machine.")],
            });
            return;
        }

        if (!HostAllowed(request.Headers["Host"]))
        {
            server.Settings.Log.Write(Transport, null, described, ToolDecision.Forbidden);
            Send(context, 403, new ToolResult("none", "forbidden")
            {
                Problems = [new("host-not-allowed", null, $"This server answers only requests to localhost:{Port}.")],
            });
            return;
        }

        if (path == "/tools")
        {
            if (request.HttpMethod != "GET")
            {
                MethodNotAllowed(context, "GET");
                return;
            }

            if (server.Admit(Transport, BearerToken(request), described, "none", logAllowed: true, out _) is { } refused)
            {
                Send(context, StatusOf(refused), refused);
                return;
            }

            SendJson(context, 200, w =>
            {
                w.WriteStartObject();
                w.WriteString("format", ToolContract.Format);
                w.WritePropertyName("tools");
                ToolServer.WriteTools(w, withOutputSchema: true);
                w.WriteEndObject();
            });
            return;
        }

        if (!path.StartsWith("/tools/", StringComparison.Ordinal) || path.Length == "/tools/".Length)
        {
            Send(context, 404, new ToolResult("none", "usage") { Problems = [new("no-such-path", null, $"There is nothing at {path}. GET /tools lists the tools.")] });
            return;
        }

        if (request.HttpMethod != "POST")
        {
            MethodNotAllowed(context, "POST");
            return;
        }

        var tool = Uri.UnescapeDataString(path["/tools/".Length..]);
        if (server.Admit(Transport, BearerToken(request), described, tool, logAllowed: false, out var caller) is { } denied)
        {
            Send(context, StatusOf(denied), denied);
            return;
        }

        if (ReadInput(request, tool, out var input, out var status) is { } unusable)
        {
            server.LogEnded(Transport, caller!, described, unusable);
            Send(context, status, unusable);
            return;
        }

        using (input)
        {
            var result = server.Run(Transport, caller!, described, tool, input!.RootElement);
            Send(context, result switch
            {
                { Tool: "none" } => 404,
                { Outcome: "usage" } => 400,
                { Outcome: "error" } => 500,
                _ => 200,
            }, result);
        }
    }

    private bool HostAllowed(string? host) => string.Equals(host, $"localhost:{Port}", StringComparison.OrdinalIgnoreCase);

    private static string? BearerToken(HttpListenerRequest request)
    {
        var header = request.Headers["Authorization"];
        return header is not null && header.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase) ? header["Bearer ".Length..].Trim() : null;
    }

    private static ToolResult? ReadInput(HttpListenerRequest request, string tool, out JsonDocument? input, out int status)
    {
        input = null;
        status = 400;
        var name = ToolResult.ToolOf(tool);
        if (request.ContentLength64 > MaxBody)
        {
            status = 413;
            return new(name, "usage") { Problems = [new("body-too-large", null, $"A request's body may be at most {MaxBody} bytes.")] };
        }

        using var buffer = new MemoryStream();
        var chunk = new byte[16 * 1024];
        int read;
        while ((read = request.InputStream.Read(chunk, 0, chunk.Length)) > 0)
        {
            if (buffer.Length + read > MaxBody)
            {
                status = 413;
                return new(name, "usage") { Problems = [new("body-too-large", null, $"A request's body may be at most {MaxBody} bytes.")] };
            }

            buffer.Write(chunk, 0, read);
        }

        if (buffer.Length == 0)
        {
            input = JsonDocument.Parse("{}");
            return null;
        }

        var type = request.ContentType ?? "";
        if (!type.Split(';')[0].Trim().Equals("application/json", StringComparison.OrdinalIgnoreCase))
        {
            return new(name, "usage") { Problems = [new("not-json", null, "A request's body must be sent as application/json.")] };
        }

        try
        {
            input = JsonDocument.Parse(buffer.ToArray());
        }
        catch (JsonException)
        {
            return new(name, "usage") { Problems = [new("not-json", null, "A request's body must be one JSON object.")] };
        }

        if (input.RootElement.ValueKind != JsonValueKind.Object)
        {
            input.Dispose();
            input = null;
            return new(name, "usage") { Problems = [new("input-not-object", null, "A tool's input must be a JSON object.")] };
        }

        return null;
    }

    private static int StatusOf(ToolResult refused) => refused.Outcome == "unauthenticated" ? 401 : 403;

    private void MethodNotAllowed(HttpListenerContext context, string allowed)
    {
        context.Response.AddHeader("Allow", allowed);
        Send(context, 405, new ToolResult("none", "usage")
        {
            Problems = [new("method-not-allowed", null, $"Use {allowed} here.")],
        });
    }

    private static void TrySend(HttpListenerContext context, int status, ToolResult result)
    {
        try
        {
            Send(context, status, result);
        }
        catch (Exception e) when (e is HttpListenerException or IOException or ObjectDisposedException or InvalidOperationException)
        {
            // Nothing more can be sent on this request.
        }
    }

    private static void Send(HttpListenerContext context, int status, ToolResult result)
    {
        if (status == 401)
        {
            context.Response.AddHeader("WWW-Authenticate", "Bearer");
        }

        SendJson(context, status, w => ToolServer.WriteResult(w, result));
    }

    private static void SendJson(HttpListenerContext context, int status, Action<Utf8JsonWriter> body)
    {
        using var stream = new MemoryStream();
        using (var w = ToolServer.Writer(stream))
        {
            body(w);
        }

        stream.WriteByte((byte)'\n');
        var bytes = stream.ToArray();
        var response = context.Response;
        response.StatusCode = status;
        response.ContentType = "application/json; charset=utf-8";
        response.AddHeader("Cache-Control", "no-store");
        response.AddHeader("X-Content-Type-Options", "nosniff");
        response.ContentLength64 = bytes.Length;
        response.OutputStream.Write(bytes, 0, bytes.Length);
        response.Close();
    }

    public void Dispose() => ((IDisposable)listener).Dispose();
}

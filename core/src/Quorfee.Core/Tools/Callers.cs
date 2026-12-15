// SPDX-FileCopyrightText: 2026 David Billingham (Quorfee)
//
// SPDX-License-Identifier: MPL-2.0

using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Quorfee.Core.Suites;

namespace Quorfee.Core.Tools;

/// <summary>Someone who may call the tool server, by the name their token was made for.</summary>
/// <param name="Name">The caller's name.</param>
/// <param name="Owner">Whether the caller is the owner: made when there was no owner on this machine.</param>
/// <param name="Created">When the token was made, in UTC.</param>
public sealed record Caller(string Name, bool Owner, DateTimeOffset Created);

/// <summary>What a change to the callers did: the caller, a new token, or why it was refused.</summary>
public sealed record CallerResult(Caller? Caller, string? Token, IReadOnlyList<SuiteProblem> Problems)
{
    public bool Refused => Problems.Count > 0;
}

/// <summary>
/// The caller tokens the tool server checks (the tool server contract's Authentication). Only a hash of each token
/// is kept, in <c>callers.json</c> in Quorfee's folder for this account, never in a repository.
/// </summary>
public sealed class CallerStore
{
    /// <summary>The file the callers are kept in, in Quorfee's folder.</summary>
    public const string FileName = "callers.json";

    /// <summary>The start of every token, so one is easy to recognise, and to find if it is ever leaked.</summary>
    public const string TokenPrefix = "qft_";

    /// <summary>The longest name a caller may have, in characters.</summary>
    public const int MaxNameLength = 100;

    public CallerStore(string home)
    {
        Home = home;
    }

    /// <summary>Quorfee's folder for this account: where the callers and the access log are kept.</summary>
    public string Home { get; }

    public string FilePath => Path.Combine(Home, FileName);

    /// <summary>
    /// Quorfee's folder for this account: <c>QUORFEE_HOME</c> when it is set, otherwise a <c>quorfee</c> folder in the
    /// account's application data folder.
    /// </summary>
    public static string DefaultHome(Func<string, string?> environment)
    {
        var given = environment("QUORFEE_HOME");
        return string.IsNullOrEmpty(given)
            ? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "quorfee")
            : Path.GetFullPath(given);
    }

    /// <summary>Every caller, in the order they were made. A store that can't be read adds a problem.</summary>
    public IReadOnlyList<Caller> List(List<SuiteProblem> problems) => Read(problems).Select(e => e.Caller).ToList();

    /// <summary>Makes a token for a new caller. The caller is the owner when there is no owner yet.</summary>
    public CallerResult Create(string name)
    {
        var problems = new List<SuiteProblem>();
        if (!IsName(name))
        {
            problems.Add(new("name-not-allowed", null, $"A caller's name must be 1 to {MaxNameLength} characters, with no line breaks or other control characters."));
            return new(null, null, problems);
        }

        var entries = Read(problems);
        if (problems.Count > 0)
        {
            return new(null, null, problems);
        }

        if (entries.Any(e => string.Equals(e.Caller.Name, name, StringComparison.OrdinalIgnoreCase)))
        {
            problems.Add(new("name-taken", null, $"There is already a caller named \"{name}\". Choose another name, or withdraw theirs with quorfee token --revoke."));
            return new(null, null, problems);
        }

        var token = TokenPrefix + Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)).TrimEnd('=').Replace('+', '-').Replace('/', '_');
        var caller = new Caller(name, !entries.Any(e => e.Caller.Owner), DateTimeOffset.UtcNow);
        entries.Add(new(caller, Hash(token)));
        Write(entries);
        return new(caller, token, problems);
    }

    /// <summary>Withdraws the token of the caller with this name.</summary>
    public CallerResult Revoke(string name)
    {
        var problems = new List<SuiteProblem>();
        var entries = Read(problems);
        if (problems.Count > 0)
        {
            return new(null, null, problems);
        }

        var entry = entries.FirstOrDefault(e => string.Equals(e.Caller.Name, name, StringComparison.OrdinalIgnoreCase));
        if (entry is null)
        {
            problems.Add(new("no-such-caller", null, $"No caller is named \"{name}\". quorfee token --list lists them."));
            return new(null, null, problems);
        }

        entries.Remove(entry);
        Write(entries);
        return new(entry.Caller, null, problems);
    }

    /// <summary>The caller this token was made for, or null when it is missing or unknown.</summary>
    public Caller? Authenticate(string? token)
    {
        if (string.IsNullOrEmpty(token) || !token.StartsWith(TokenPrefix, StringComparison.Ordinal))
        {
            return null;
        }

        var hash = Hash(token);
        Caller? found = null;
        foreach (var entry in Read([]))
        {
            // Compare every entry, in constant time, so the time taken says nothing about the token.
            if (CryptographicOperations.FixedTimeEquals(hash, entry.Hash))
            {
                found = entry.Caller;
            }
        }

        return found;
    }

    private static bool IsName(string name) =>
        name.Length > 0 && name.Trim().Length == name.Length && name.EnumerateRunes().Count() <= MaxNameLength && !name.Any(char.IsControl);

    private static byte[] Hash(string token) => SHA256.HashData(Encoding.UTF8.GetBytes(token));

    private sealed record Entry(Caller Caller, byte[] Hash);

    private List<Entry> Read(List<SuiteProblem> problems)
    {
        var entries = new List<Entry>();
        if (!File.Exists(FilePath))
        {
            return entries;
        }

        try
        {
            using var document = JsonDocument.Parse(File.ReadAllBytes(FilePath));
            foreach (var item in document.RootElement.GetProperty("callers").EnumerateArray())
            {
                entries.Add(new(
                    new Caller(
                        item.GetProperty("name").GetString()!,
                        item.GetProperty("owner").GetBoolean(),
                        item.GetProperty("created").GetDateTimeOffset()),
                    Convert.FromHexString(item.GetProperty("sha256").GetString()!)));
            }
        }
        catch (Exception e) when (e is JsonException or KeyNotFoundException or InvalidOperationException or FormatException or IOException or UnauthorizedAccessException)
        {
            problems.Add(new("callers-unreadable", FilePath, $"Quorfee's list of callers can't be read, so nothing was changed. Fix or remove {FilePath}; removing it withdraws every token."));
            entries.Clear();
        }

        return entries;
    }

    private void Write(List<Entry> entries)
    {
        Directory.CreateDirectory(Home);
        using var stream = new MemoryStream();
        using (var w = new Utf8JsonWriter(stream, new JsonWriterOptions { Indented = true }))
        {
            w.WriteStartObject();
            w.WriteStartArray("callers");
            foreach (var entry in entries)
            {
                w.WriteStartObject();
                w.WriteString("name", entry.Caller.Name);
                w.WriteBoolean("owner", entry.Caller.Owner);
                w.WriteString("created", entry.Caller.Created);
                w.WriteString("sha256", Convert.ToHexStringLower(entry.Hash));
                w.WriteEndObject();
            }

            w.WriteEndArray();
            w.WriteEndObject();
        }

        // Written beside it and moved into place, so a failure part-way never leaves half a file.
        var staged = FilePath + ".new";
        File.WriteAllBytes(staged, stream.ToArray());
        OwnerOnly(staged);
        File.Move(staged, FilePath, overwrite: true);
    }

    /// <summary>Lets only the account that owns the file read or write it, on systems with file permissions.</summary>
    internal static void OwnerOnly(string path)
    {
        if (!OperatingSystem.IsWindows())
        {
            File.SetUnixFileMode(path, UnixFileMode.UserRead | UnixFileMode.UserWrite);
        }
    }
}

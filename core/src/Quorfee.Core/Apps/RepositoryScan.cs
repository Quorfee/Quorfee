// SPDX-FileCopyrightText: 2026 David Billingham (Quorfee)
//
// SPDX-License-Identifier: MPL-2.0

using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Quorfee.Core.Suites;

namespace Quorfee.Core.Apps;

/// <summary>
/// Finds secrets and the owner's live data in a suite or app repository (M2-07.R5), which never belong in one: a
/// secret is referenced through the owner's secret store, and live data stays in the storage the owner chose. Each
/// finding names the file and, for a secret, the line, but never repeats the secret. Changes nothing.
/// </summary>
public static partial class RepositoryScan
{
    /// <summary>Files larger than this aren't read for secrets; a data file is still found by its kind.</summary>
    public const long LargestRead = 5 * 1024 * 1024;

    /// <summary>
    /// The kinds of file that hold data exported from a store: tables, spreadsheets, database files and backups.
    /// They fail the check outside a <c>tests</c> folder, where an app keeps the data its tests use (ADR 0009).
    /// </summary>
    public static readonly IReadOnlyList<string> DataKinds =
        [".csv", ".tsv", ".xlsx", ".xlsm", ".xls", ".ods", ".sqlite", ".sqlite3", ".db", ".mdb", ".accdb", ".parquet", ".bak", ".dump"];

    /// <summary>
    /// The kinds of file that can hold records exported from a store without saying so in their name. They fail the
    /// check, outside a <c>tests</c> folder, when they hold at least <see cref="FewestRecords"/> records about people.
    /// </summary>
    public static readonly IReadOnlyList<string> RecordKinds = [".json", ".jsonl", ".ndjson"];

    /// <summary>How many records about people a JSON file holds before it is taken for exported data.</summary>
    public const int FewestRecords = 5;

    // Field names, lower case with nothing but letters and digits, that say a record is about a person.
    private static readonly HashSet<string> PersonalFields = new(StringComparer.Ordinal)
    {
        "email", "emailaddress", "mail", "phone", "phonenumber", "telephone", "mobile", "mobilenumber", "address",
        "streetaddress", "homeaddress", "postcode", "postalcode", "zip", "zipcode", "dateofbirth", "dob", "birthdate",
        "birthday", "firstname", "givenname", "lastname", "surname", "familyname", "fullname", "nationalinsurancenumber",
        "socialsecuritynumber", "ssn", "iban", "accountnumber", "sortcode",
    };

    /// <summary>
    /// Scans every file under <paramref name="root"/> but those in the repository adapter's own folders, which it
    /// names (<paramref name="ownFolders"/>). With no adapter to ask, folders whose names start with a dot, other than
    /// <c>.quorfee</c>, are skipped instead, and listed in <paramref name="skipped"/>. Problems name each file from the
    /// root.
    /// </summary>
    public static IReadOnlyList<SuiteProblem> Scan(string root, IReadOnlyCollection<string>? ownFolders = null, List<string>? skipped = null)
    {
        root = Path.GetFullPath(root);
        var problems = new List<SuiteProblem>();
        foreach (var file in Files(root, ownFolders, skipped ?? []))
        {
            var path = Path.GetRelativePath(root, file).Replace('\\', '/');
            var extension = Path.GetExtension(file).ToLowerInvariant();
            if (DataKinds.Contains(extension) && !path.Split('/').SkipLast(1).Contains("tests"))
            {
                problems.Add(new("live-data", path, $"{path} looks like data exported from a store ({extension}). The owner's live data never goes in a repository: it stays in the storage the owner chose, and the repository holds only what the data means. If it is test data, keep it in a tests folder."));
                continue;
            }

            var info = new FileInfo(file);
            if (info.Length == 0 || info.Length > LargestRead)
            {
                continue;
            }

            var bytes = File.ReadAllBytes(file);
            if (Array.IndexOf(bytes, (byte)0, 0, Math.Min(bytes.Length, 8192)) >= 0)
            {
                continue;
            }

            if (RecordKinds.Contains(extension) && !path.Split('/').SkipLast(1).Contains("tests") && PersonalRecords(bytes, extension) >= FewestRecords)
            {
                problems.Add(new("live-data", path, $"{path} looks like records about people exported from a store: it holds {FewestRecords} or more records with fields such as an email address, phone number or date of birth. The owner's live data never goes in a repository: it stays in the storage the owner chose, and the repository holds only what the data means. If it is test data, keep it in a tests folder."));
                continue;
            }

            var lines = Encoding.UTF8.GetString(bytes).Split('\n');
            for (var n = 0; n < lines.Length; n++)
            {
                if (Secret(lines[n]) is { } kind)
                {
                    problems.Add(new("secret", path, $"Line {n + 1} of {path} looks like {kind}. Secrets never go in a repository: keep it in the owner's secret store and refer to it from there. If it was ever shared or recorded, replace it, since removing it doesn't make it safe again."));
                    break;
                }
            }
        }

        return problems;
    }

    /// <summary>
    /// How many records about people a JSON file holds: objects with a field that names something personal, in an array
    /// at its root, in an array one of its root's fields holds, or one per line in JSON Lines. Zero when it isn't JSON.
    /// </summary>
    internal static int PersonalRecords(byte[] bytes, string extension)
    {
        try
        {
            if (extension == ".json")
            {
                using var document = JsonDocument.Parse(bytes);
                var root = document.RootElement;
                return root.ValueKind switch
                {
                    JsonValueKind.Array => Count(root.EnumerateArray()),
                    JsonValueKind.Object => root.EnumerateObject().Where(p => p.Value.ValueKind == JsonValueKind.Array).Select(p => Count(p.Value.EnumerateArray())).DefaultIfEmpty(0).Max(),
                    _ => 0,
                };
            }

            var count = 0;
            foreach (var line in Encoding.UTF8.GetString(bytes).Split('\n').Where(l => !string.IsNullOrWhiteSpace(l)))
            {
                using var document = JsonDocument.Parse(line);
                count += IsPersonal(document.RootElement) ? 1 : 0;
            }

            return count;
        }
        catch (JsonException)
        {
            return 0;
        }

        static int Count(JsonElement.ArrayEnumerator items) => items.Count(IsPersonal);
    }

    private static bool IsPersonal(JsonElement item) =>
        item.ValueKind == JsonValueKind.Object && item.EnumerateObject().Any(p => PersonalFields.Contains(FieldName(p.Name)));

    private static string FieldName(string name) => string.Concat(name.Where(char.IsAsciiLetterOrDigit)).ToLowerInvariant();

    /// <summary>What kind of secret a line looks like, or null when it looks like none.</summary>
    internal static string? Secret(string line)
    {
        if (PrivateKey().IsMatch(line))
        {
            return "a private key";
        }

        if (IssuedToken().IsMatch(line))
        {
            return "an access key or token issued by a service";
        }

        if (WebToken().IsMatch(line))
        {
            return "a signed web token";
        }

        if (Credential().Match(line) is { Success: true } assignment && !IsReference(assignment.Groups["value"].Value))
        {
            return "a password or key written into a file";
        }

        if (CredentialInAddress().IsMatch(line))
        {
            return "a password written into an address";
        }

        return null;
    }

    // A value that refers to a secret rather than holding one: a variable, a placeholder, or a secret store reference.
    private static bool IsReference(string value) =>
        value.StartsWith('$') || value.StartsWith('%') || value.StartsWith('<') || value.StartsWith('{') || value.Contains("secret:", StringComparison.OrdinalIgnoreCase)
        || Placeholder().IsMatch(value);

    // Every file under the root, except in the repository adapter's own folders at the root. With no adapter to ask,
    // folders whose names start with a dot are left out instead, which tools keep their own state in, other than
    // Quorfee's own .quorfee. Files whose names start with a dot, such as an environment file, are always scanned.
    private static IEnumerable<string> Files(string root, IReadOnlyCollection<string>? ownFolders, List<string> skipped)
    {
        var pending = new Stack<string>([root]);
        while (pending.Count > 0)
        {
            var folder = pending.Pop();
            foreach (var file in Directory.EnumerateFiles(folder).Order(StringComparer.Ordinal))
            {
                yield return file;
            }

            foreach (var sub in Directory.EnumerateDirectories(folder).Order(StringComparer.Ordinal).Reverse())
            {
                var name = Path.GetFileName(sub);
                var path = Path.GetRelativePath(root, sub).Replace('\\', '/');
                if (ownFolders is not null ? !ownFolders.Contains(path) : !name.StartsWith('.') || name == ".quorfee")
                {
                    pending.Push(sub);
                }
                else if (ownFolders is null)
                {
                    skipped.Add(path);
                }
            }
        }
    }

    [GeneratedRegex(@"-----BEGIN (?:[A-Z]+ )*PRIVATE KEY(?: BLOCK)?-----", RegexOptions.CultureInvariant)]
    private static partial Regex PrivateKey();

    // Shapes of access keys and tokens that services issue with a fixed prefix, so a match is rarely anything else.
    [GeneratedRegex(@"\b(?:AKIA[0-9A-Z]{16}|gh[pousr]_[A-Za-z0-9]{36,}|xox[abprs]-[A-Za-z0-9-]{10,}|sk-(?:proj-|ant-)?[A-Za-z0-9_-]{32,}|AIza[0-9A-Za-z_-]{35}|SG\.[A-Za-z0-9_-]{22}\.[A-Za-z0-9_-]{43})\b", RegexOptions.CultureInvariant)]
    private static partial Regex IssuedToken();

    [GeneratedRegex(@"\beyJ[A-Za-z0-9_-]{10,}\.eyJ[A-Za-z0-9_-]{10,}\.[A-Za-z0-9_-]{10,}", RegexOptions.CultureInvariant)]
    private static partial Regex WebToken();

    // A password, secret, key or token given a value of eight or more characters, with no spaces, in a file.
    [GeneratedRegex(@"(?i)\b(?:password|passwd|pwd|secret|client[_-]?secret|api[_-]?key|access[_-]?key|private[_-]?key|auth[_-]?token|access[_-]?token)\b[""']?\s*[:=]\s*[""']?(?<value>[^\s""',;]{8,})", RegexOptions.CultureInvariant)]
    private static partial Regex Credential();

    [GeneratedRegex(@"\b[a-z][a-z0-9+.-]*://[^\s:/@]+:[^\s:/@$<{]{3,}@", RegexOptions.CultureInvariant)]
    private static partial Regex CredentialInAddress();

    [GeneratedRegex(@"(?i)^(?:x{3,}|\*{3,}|\.{3,}|changeme|example\S*|your[_-]\S*|placeholder\S*|redacted|null|none|true|false)$", RegexOptions.CultureInvariant)]
    private static partial Regex Placeholder();
}

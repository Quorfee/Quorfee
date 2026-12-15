// SPDX-FileCopyrightText: 2026 David Billingham (Quorfee)
//
// SPDX-License-Identifier: MPL-2.0

using System.Security.Cryptography;

namespace Quorfee.Core.Bundles;

/// <summary>What checking a bundle on disk found: its manifest if the bundle is valid, otherwise the problems.</summary>
public sealed record BundleCheck(BundleManifest? Manifest, IReadOnlyList<BundleProblem> Problems)
{
    public bool IsValid => Manifest is not null && Problems.Count == 0;
}

/// <summary>
/// Checks a bundle laid out on disk, either a release (a tree with <c>bundle.json</c> at its root) or an
/// installation (the same tree under <c>.quorfee/</c>), against the bundle contract.
/// </summary>
public static class BundleTree
{
    /// <summary>Checks a release: nothing may sit beside the manifest but the five folders.</summary>
    public static BundleCheck CheckRelease(string directory) => Check(directory, isRelease: true);

    /// <summary>
    /// Checks an installation. Other entries in <c>.quorfee/</c>, such as an app's inherited copy, aren't part of it
    /// and aren't checked; the five folders may hold nothing the manifest doesn't list.
    /// </summary>
    public static BundleCheck CheckInstallation(string directory) => Check(directory, isRelease: false);

    /// <summary>Reads just the manifest of a tree, without checking its files.</summary>
    public static BundleManifest? ReadManifest(string directory, List<BundleProblem> problems)
    {
        var path = Path.Combine(directory, BundleContract.ManifestName);
        if (!File.Exists(path))
        {
            problems.Add(new("manifest-missing", BundleContract.ManifestName, "There is no manifest."));
            return null;
        }

        if (IsLink(path))
        {
            problems.Add(new("link-refused", BundleContract.ManifestName, "The manifest is a link. A bundle holds only ordinary files."));
            return null;
        }

        // The folder is the one the person running Quorfee chose, not a path from inside a bundle, so this isn't
        // traversal. Paths a bundle lists are checked by the contract's path rule and by Resolve below.
        return BundleManifest.Read(File.ReadAllBytes(path), problems); // nosemgrep
    }

    /// <summary>
    /// The full path of a file a manifest lists, inside <paramref name="root"/>. The contract's path rule already
    /// refuses absolute paths and "..", so this only guards against a bug that would let one through.
    /// </summary>
    /// <exception cref="IOException">The path would land outside <paramref name="root"/>.</exception>
    internal static string Resolve(string root, string relative)
    {
        var fullRoot = Path.TrimEndingDirectorySeparator(Path.GetFullPath(root)) + Path.DirectorySeparatorChar;
        var full = Path.GetFullPath(Path.Combine(fullRoot, relative));
        if (!full.StartsWith(fullRoot, StringComparison.Ordinal))
        {
            throw new IOException($"\"{relative}\" would land outside the bundle.");
        }

        return full;
    }

    /// <summary>The SHA-256 of a file's exact bytes, as lower-case hexadecimal.</summary>
    public static string HashFile(string path)
    {
        using var stream = File.OpenRead(path);
        return Convert.ToHexStringLower(SHA256.HashData(stream));
    }

    private static BundleCheck Check(string directory, bool isRelease)
    {
        var problems = new List<BundleProblem>();
        if (!Directory.Exists(directory))
        {
            problems.Add(new("not-found", null, $"There is nothing at \"{directory}\"."));
            return new(null, problems);
        }

        var manifest = ReadManifest(directory, problems);
        if (manifest is null)
        {
            return new(null, problems);
        }

        var listed = manifest.Files.ToDictionary(f => f.Path, f => f.Sha256, StringComparer.Ordinal);
        var found = new HashSet<string>(StringComparer.Ordinal);

        if (isRelease)
        {
            foreach (var entry in Directory.EnumerateFileSystemEntries(directory))
            {
                var name = Path.GetFileName(entry);
                if (name != BundleContract.ManifestName && !BundleContract.Folders.Contains(name))
                {
                    problems.Add(new("unexpected-entry", name, $"A bundle holds only {BundleContract.ManifestName} and the folders {string.Join(", ", BundleContract.Folders)}."));
                }
            }
        }

        foreach (var folder in BundleContract.Folders)
        {
            var root = Path.Combine(directory, folder);
            if (IsLink(root))
            {
                problems.Add(new("link-refused", folder, "This folder is a link. A bundle holds only ordinary files and folders."));
                continue;
            }

            if (!Directory.Exists(root))
            {
                continue;
            }

            var options = new EnumerationOptions { RecurseSubdirectories = true, AttributesToSkip = 0, IgnoreInaccessible = false };
            foreach (var entry in Directory.EnumerateFileSystemEntries(root, "*", options))
            {
                var relative = Path.GetRelativePath(directory, entry).Replace(Path.DirectorySeparatorChar, '/');
                if (IsLink(entry))
                {
                    problems.Add(new("link-refused", relative, "This is a link. A bundle holds only ordinary files and folders."));
                    continue;
                }

                if (Directory.Exists(entry))
                {
                    continue;
                }

                found.Add(relative);
                if (!listed.TryGetValue(relative, out var expected))
                {
                    problems.Add(new("file-unlisted", relative, "This file isn't in the manifest."));
                }
                else if (HashFile(entry) != expected)
                {
                    problems.Add(new("file-changed", relative, "This file has been changed: its hash doesn't match the manifest."));
                }
            }
        }

        foreach (var file in manifest.Files)
        {
            if (!found.Contains(file.Path) && !problems.Any(p => p.Path == file.Path))
            {
                problems.Add(new("file-missing", file.Path, "The manifest lists this file, and it isn't there."));
            }
        }

        return new(problems.Count == 0 ? manifest : null, problems);
    }

    // A link is refused wherever it points, even when it points nowhere, so a bundle can never reach outside itself.
    internal static bool IsLink(string path)
    {
        if (new FileInfo(path).LinkTarget is not null)
        {
            return true;
        }

        try
        {
            return File.GetAttributes(path).HasFlag(FileAttributes.ReparsePoint);
        }
        catch (Exception e) when (e is FileNotFoundException or DirectoryNotFoundException)
        {
            return false;
        }
    }
}

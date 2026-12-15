// SPDX-FileCopyrightText: 2026 David Billingham (Quorfee)
//
// SPDX-License-Identifier: MPL-2.0

using Quorfee.Core.Bundles;

namespace Quorfee.Core.Tests.Bundles;

/// <summary>
/// Paths inside a test bundle, built from the folders the bundle contract names. These are paths in a bundle,
/// not in Quorfee's own repository: the core never depends on its roles, skills, workflows or templates areas.
/// </summary>
internal static class InBundle
{
    public static string Roles(string path) => Join(1, path);

    public static string Skills(string path) => Join(2, path);

    public static string Workflows(string path) => Join(3, path);

    public static string Templates(string path) => Join(4, path);

    private static string Join(int folder, string path) => $"{BundleContract.Folders[folder]}/{path}";
}

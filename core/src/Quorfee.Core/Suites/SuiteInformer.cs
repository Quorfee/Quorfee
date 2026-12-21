// SPDX-FileCopyrightText: 2026 David Billingham (Quorfee)
//
// SPDX-License-Identifier: MPL-2.0

namespace Quorfee.Core.Suites;

/// <summary>One of an informer's options: the choice, and what follows from it.</summary>
public sealed record InformerOption(string Choice, string Consequence);

/// <summary>
/// An informer (INFORMERS.md): a limit was hit and a choice is needed. It says what limit and which need, the options
/// with the consequences of each, and a recommendation. Its fields are those an adapter's informer has (repository
/// capability), until M3-09 writes an informer's own contract.
/// </summary>
/// <param name="Summary">What limit has been hit, and the need it affects.</param>
/// <param name="Path">The file it is about, from the repository's root, when there is one.</param>
/// <param name="Options">The options, each with its consequences.</param>
/// <param name="Recommended">The choice recommended, as one of the options names it.</param>
public sealed record SuiteInformer(string Summary, string? Path, IReadOnlyList<InformerOption> Options, string Recommended);

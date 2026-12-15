// SPDX-FileCopyrightText: 2026 David Billingham (Quorfee)
//
// SPDX-License-Identifier: MPL-2.0

using System.Text;
using Quorfee.Cli;

Console.OutputEncoding = new UTF8Encoding(false);
return CliApp.Run(args, new CliEnvironment(
    Console.Out,
    Console.Error,
    Console.In,
    InputIsTerminal: !Console.IsInputRedirected,
    CurrentDirectory: Environment.CurrentDirectory,
    DefaultBundle: Path.Combine(AppContext.BaseDirectory, CliApp.BundleFolder),
    LogDirectory: Path.Combine(Path.GetTempPath(), "quorfee")));

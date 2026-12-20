// SPDX-FileCopyrightText: 2026 David Billingham (Quorfee)
//
// SPDX-License-Identifier: MPL-2.0

using System.Text;
using Quorfee.Cli;
using Quorfee.Core.Repositories;

Console.OutputEncoding = new UTF8Encoding(false);

// Ctrl+C stops `serve --http` cleanly. Elsewhere it ends the tool as it always would.
using var stop = new CancellationTokenSource();
Console.CancelKeyPress += (_, e) =>
{
    if (!stop.IsCancellationRequested)
    {
        e.Cancel = true;
        stop.Cancel();
    }
};

return CliApp.Run(args, new CliEnvironment(
    Console.Out,
    Console.Error,
    Console.In,
    InputIsTerminal: !Console.IsInputRedirected,
    CurrentDirectory: Environment.CurrentDirectory,
    DefaultBundle: Path.Combine(AppContext.BaseDirectory, CliApp.BundleFolder),
    LogDirectory: Path.Combine(Path.GetTempPath(), "quorfee"))
{
    Stop = stop.Token,
    DefaultAdapters = Path.Combine(AppContext.BaseDirectory, InstalledAdapters.FolderName),
});

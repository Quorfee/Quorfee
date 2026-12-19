// SPDX-FileCopyrightText: 2026 David Billingham (Quorfee)
//
// SPDX-License-Identifier: MPL-2.0

using System.Globalization;
using Quorfee.Core.Interview;

namespace Quorfee.Cli;

/// <summary>
/// Puts the setup interview's questions to the person at the terminal: questions and advice on standard error, as
/// the command line contract says, and answers read from standard input. A choice is answered by number, several
/// separated by commas; an empty line skips a question that can be skipped. The end of input stops the interview.
/// </summary>
internal sealed class ConsoleAsker(TextReader input, TextWriter output) : IInterviewAsker
{
    public void Tell(string message)
    {
        output.WriteLine();
        output.WriteLine(message);
    }

    public Reply Ask(Prompt prompt)
    {
        output.WriteLine();
        output.WriteLine(prompt.Ask);
        for (var i = 0; i < prompt.Options.Count; i++)
        {
            output.WriteLine(string.Create(CultureInfo.InvariantCulture, $"  {i + 1}. {prompt.Options[i].Label}"));
        }

        while (true)
        {
            var hint = prompt.Kind == AnswerKind.Text ? "Answer" : prompt.Multiple ? "Numbers, separated by commas" : "Number";
            output.Write(prompt.CanSkip ? $"{hint} (or Enter to skip: {prompt.SkipMeans}): " : $"{hint}: ");
            var line = input.ReadLine() ?? throw new InterviewStoppedException("The setup interview stopped before the end.");
            line = line.Trim();
            if (line.Length == 0)
            {
                if (prompt.CanSkip)
                {
                    return Reply.Skip;
                }

                output.WriteLine("This one needs an answer.");
                continue;
            }

            if (prompt.Kind == AnswerKind.Text)
            {
                return Reply.Say(line);
            }

            var chosen = Numbers(line, prompt.Options.Count);
            if (chosen is null || (!prompt.Multiple && chosen.Count != 1))
            {
                output.WriteLine(prompt.Multiple
                    ? $"Give one or more numbers from 1 to {prompt.Options.Count}, separated by commas."
                    : $"Give one number from 1 to {prompt.Options.Count}.");
                continue;
            }

            return Reply.Choose([.. chosen.Select(n => prompt.Options[n - 1].Id)]);
        }
    }

    private static List<int>? Numbers(string line, int count)
    {
        var numbers = new List<int>();
        foreach (var part in line.Split(',', StringSplitOptions.TrimEntries))
        {
            if (!int.TryParse(part, NumberStyles.None, CultureInfo.InvariantCulture, out var n) || n < 1 || n > count || numbers.Contains(n))
            {
                return null;
            }

            numbers.Add(n);
        }

        return numbers;
    }
}

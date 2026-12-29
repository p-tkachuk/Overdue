using System;
using System.Collections.Generic;
using System.Linq;
using Overdue.Dialogs;
using Overdue.Stories;

namespace Overdue.Tests
{
    /// <summary>The lines of dialogs by the names of their files, for who only looks into them.</summary>
    internal sealed class FlowDialogs : IDialogs
    {
        public Dictionary<string, string[]> Lines { get; } = new Dictionary<string, string[]>();

        public IDialogsRun Begin(Story story) => throw new NotSupportedException();

        public IReadOnlyCollection<string> CalledWith(
            string file, IReadOnlyCollection<string> commands, int argument) => throw new NotSupportedException();

        public IReadOnlyList<IReadOnlyList<string>> CallsOf(string file, string command) =>
            !Lines.TryGetValue(file, out string[] lines)
                ? new string[0][]
                : lines.Select(line => line.Split(' ')).Where(words => words[0] == command)
                    .Select(words => words.Skip(1).ToArray()).ToArray();
    }
}

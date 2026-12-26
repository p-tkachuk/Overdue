using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Overdue.Asking;

namespace Overdue.Tests
{
    /// <summary>The commands by their names, in any case.</summary>
    internal sealed class CommandTable : ICommands
    {
        private readonly Dictionary<string, Action<ICall>> known =
            new Dictionary<string, Action<ICall>>(StringComparer.OrdinalIgnoreCase);

        public void Add(string name, Action<ICall> command) => known.Add(name, command);

        public bool Has(string name) => known.ContainsKey(name);

        public bool Run(ICall call)
        {
            known[call.Name](call);
            return true;
        }
    }

    /// <summary>One command with its words.</summary>
    internal sealed class CommandLine : ICall
    {
        private readonly string[] words;

        public CommandLine(string[] words)
        {
            Name = words[0];
            this.words = words.Skip(1).ToArray();
        }

        /// <summary>What was answered, by the number of the argument.</summary>
        public Dictionary<int, double> Answers { get; } = new Dictionary<int, double>();

        public string Name { get; }

        public int Count => words.Length;

        public string Text(int index) => index < Count ? words[index] : string.Empty;

        public double Number(int index) => double.TryParse(
            Text(index), NumberStyles.Float, CultureInfo.InvariantCulture, out double number) ? number : 0.0;

        public void Answer(int index, double value) => Answers[index] = value;

        public string Rest => string.Join(" ", words);

        public string Word(int index) => Text(index);

        public void Answer(int index, string text) => throw new NotSupportedException();
    }
}

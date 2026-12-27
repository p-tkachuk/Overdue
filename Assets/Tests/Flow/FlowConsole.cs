using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Overdue.Asking;
using Overdue.Settings;

namespace Overdue.Tests
{
    /// <summary>
    /// A small console: lines with a ";" between them, and words with blanks between them or quotes round them. A line
    /// whose command nobody has added is noted.
    /// </summary>
    internal sealed class FlowConsole : IConsole
    {
        private readonly ICommands commands;
        private readonly List<string> waiting = new List<string>();
        private bool isHeldBack;

        public FlowConsole(ICommands commands)
        {
            this.commands = commands;
        }

        /// <summary>The lines that ran and were for nobody here.</summary>
        public List<string> Others { get; } = new List<string>();

        public void Add(string lines) => waiting.AddRange(
            lines.Split(new[] { ';', '\n' }, StringSplitOptions.RemoveEmptyEntries).Select(line => line.Trim()));

        public void Run()
        {
            isHeldBack = false;
            while (waiting.Count > 0 && !isHeldBack)
            {
                string line = waiting[0];
                waiting.RemoveAt(0);
                if (!commands.Run(new FlowCall(line)))
                {
                    Others.Add(line);
                }
            }
        }

        public void Wait() => isHeldBack = true;
    }

    internal sealed class FlowCommands : ICommands
    {
        private readonly Dictionary<string, Action<ICall>> all =
            new Dictionary<string, Action<ICall>>(StringComparer.OrdinalIgnoreCase);

        public void Add(string name, Action<ICall> command) => all.Add(name, command);

        public bool Has(string name) => all.ContainsKey(name);

        public bool Run(ICall call)
        {
            if (!all.TryGetValue(call.Name, out Action<ICall> command))
            {
                return false;
            }

            command(call);
            return true;
        }
    }

    internal sealed class FlowCall : ICall
    {
        private readonly List<string> words = new List<string>();

        public FlowCall(string line)
        {
            string[] parts = line.Split('"');
            for (int at = 0; at < parts.Length; at++)
            {
                if (at % 2 == 1)
                {
                    words.Add(parts[at]);
                }
                else
                {
                    words.AddRange(parts[at].Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries));
                }
            }
        }

        public string Name => words[0];

        public int Count => words.Count - 1;

        public string Rest => string.Join(" ", words.Skip(1));

        public string Text(int index) => index >= 0 && index < Count ? words[index + 1] : string.Empty;

        public string Word(int index) => Text(index);

        public double Number(int index) =>
            double.TryParse(Text(index), NumberStyles.Float, CultureInfo.InvariantCulture, out double number)
                ? number : 0.0;

        public void Answer(int index, double value) => throw new NotSupportedException();

        public void Answer(int index, string text) => throw new NotSupportedException();
    }
}

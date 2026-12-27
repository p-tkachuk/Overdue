using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Overdue.Asking;

namespace Overdue.Tests
{
    /// <summary>The commands of the dialogs, or the lines of the console, by their names in any case.</summary>
    internal sealed class BattleCallTable : ICommands
    {
        private readonly Dictionary<string, Action<ICall>> all =
            new Dictionary<string, Action<ICall>>(StringComparer.OrdinalIgnoreCase);

        /// <summary>The variables: a name that is one stands for its value. An answer is there at once.</summary>
        public Dictionary<string, string> Variables { get; } = new Dictionary<string, string>();

        public IReadOnlyCollection<string> Names => all.Keys;

        public void Add(string name, Action<ICall> command) => all.Add(name, command);

        public bool Has(string name) => all.ContainsKey(name);

        public bool Run(ICall call)
        {
            all[call.Name](call);
            return true;
        }

        public string Say(string line)
        {
            var call = new BattleCall(line, Variables);
            Run(call);
            return string.Join(" ", call.Answers);
        }
    }

    /// <summary>One command whose words are parted by blanks.</summary>
    internal sealed class BattleCall : ICall
    {
        private readonly string[] words;
        private readonly IDictionary<string, string> variables;

        public BattleCall(string line, IDictionary<string, string> variables)
        {
            words = line.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            this.variables = variables;
            Rest = line.Substring(line.IndexOf(Name, StringComparison.Ordinal) + Name.Length).Trim();
        }

        /// <summary>What was answered: "index=value" for a number, "index:text" for a text.</summary>
        public List<string> Answers { get; } = new List<string>();

        public string Name => words[0];

        public int Count => words.Length - 1;

        public string Rest { get; }

        public string Text(int index) => variables.TryGetValue(Word(index), out string text) ? text : Word(index);

        public double Number(int index) =>
            double.TryParse(Text(index), NumberStyles.Float, CultureInfo.InvariantCulture, out double number)
                ? number : 0.0;

        public string Word(int index) => index < Count ? words[index + 1].Trim('"') : string.Empty;

        public void Answer(int index, double value) =>
            Note(index, "=" + value.ToString("0.###", CultureInfo.InvariantCulture));

        public void Answer(int index, string text) => Note(index, ":" + text);

        private void Note(int index, string what)
        {
            if (index < Count)
            {
                Answers.Add(index + what);
                variables[Word(index)] = what.Substring(1);
            }
        }
    }
}

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Overdue.Asking;
using Overdue.Dialogs;
using Overdue.Parties;
using Overdue.Settings;

namespace Overdue.Tests
{
    /// <summary>A table of commands, which notes the lines that it is asked for and has nobody for.</summary>
    internal sealed class SkillTable : ICommands
    {
        private readonly Dictionary<string, Action<ICall>> known =
            new Dictionary<string, Action<ICall>>(StringComparer.OrdinalIgnoreCase);

        /// <summary>Each word as a text; a word that is a number is read as one, with two places.</summary>
        public List<string> Others { get; } = new List<string>();

        public void Add(string name, Action<ICall> command) => known.Add(name, command);

        public bool Has(string name) => known.ContainsKey(name);

        public bool Run(ICall call)
        {
            if (known.TryGetValue(call.Name, out Action<ICall> command))
            {
                command(call);
                return true;
            }

            IEnumerable<string> words = Enumerable.Range(0, call.Count).Select(index => Shown(call, index));
            Others.Add(call.Name + " " + string.Join(" ", words));
            return false;
        }

        private static string Shown(ICall call, int index) =>
            double.TryParse(call.Text(index), NumberStyles.Float, CultureInfo.InvariantCulture, out _)
                ? call.Number(index).ToString("0.##", CultureInfo.InvariantCulture) : call.Text(index);
    }

    /// <summary>
    /// A line whose words are parted by blanks. What is in quotes is one word and means itself. A word that ends in "$"
    /// is the name of a text, and any other that is no number the name of a number.
    /// </summary>
    internal sealed class SkillCall : ICall
    {
        private readonly List<(string Text, bool IsQuoted)> words = new List<(string, bool)>();
        private readonly SkillDialogs variables;

        public SkillCall(string line, SkillDialogs variables)
        {
            this.variables = variables;
            string[] parts = line.Split('"');
            for (int index = 0; index < parts.Length; index++)
            {
                words.AddRange(index % 2 == 1
                    ? new[] { (parts[index], true) }
                    : parts[index].Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(word => (word, false)));
            }

            Rest = line.Substring(line.Split(' ')[0].Length).Trim();
        }

        public string Name => words[0].Text;

        public int Count => words.Count - 1;

        public string Rest { get; }

        public string Text(int index) =>
            index < Count && !words[index + 1].IsQuoted && Word(index).EndsWith('$')
                ? variables.Text(Word(index)) : Word(index);

        public double Number(int index) =>
            double.TryParse(Word(index), NumberStyles.Float, CultureInfo.InvariantCulture, out double number)
                ? number : variables.Number(Word(index));

        public string Word(int index) => index < Count ? words[index + 1].Text : "";

        public void Answer(int index, double value)
        {
            if (index < Count)
            {
                variables.Set(Word(index), value);
            }
        }

        public void Answer(int index, string text) => throw new NotSupportedException();
    }

    /// <summary>The variables of the dialogs, and which windows are open. A number that was never set is 0.</summary>
    internal sealed class SkillDialogs : IDialogsRun
    {
        private readonly Dictionary<string, double> numbers =
            new Dictionary<string, double>(StringComparer.OrdinalIgnoreCase);

        private readonly Dictionary<string, string> texts =
            new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        public List<WindowPage> Open { get; } = new List<WindowPage>();

        public int PointedAt { get; set; }

        public int WindowInTurn => 0;

        public IReadOnlyList<WindowPage> Pages() => Open;

        public double Number(string name) => numbers.GetValueOrDefault(name);

        public void Set(string name, double number) => numbers[name] = number;

        public string Text(string name) => texts.GetValueOrDefault(name, "");

        public void Set(string name, string text) => texts[name] = text;

        public void SetUp() => throw new NotSupportedException();

        public void Leave() => throw new NotSupportedException();

        public void Read(string name) => throw new NotSupportedException();

        public void Enter(string mapName) => throw new NotSupportedException();

        public void Continue(string mapName) => throw new NotSupportedException();

        public bool Run(string entry) => throw new NotSupportedException();

        public void Frame() => throw new NotSupportedException();

        public void Choose(int window, int choice) => throw new NotSupportedException();

        public void GoOn(int window) => throw new NotSupportedException();

        public void Close(int window) => throw new NotSupportedException();

        public void CloseAll() => throw new NotSupportedException();
    }

    /// <summary>The records that a test puts in.</summary>
    internal sealed class SkillRecords : IGameRecords
    {
        private readonly Dictionary<string, GameRecord> all =
            new Dictionary<string, GameRecord>(StringComparer.OrdinalIgnoreCase);

        public IReadOnlyCollection<GameRecord> All => all.Values;

        public GameRecord Find(string name) => name == null ? null : all.GetValueOrDefault(name);

        /// <param name="drops">What it says under "battle_drop"; null for nothing.</param>
        public GameRecord Add(string name, string drops = null, string type = "item")
        {
            var values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase) { ["type"] = type };
            if (drops != null)
            {
                values["battle_drop"] = drops;
            }

            return all[name] = new GameRecord(name, RecordKind.Object, values);
        }
    }

    /// <summary>The console's variables.</summary>
    internal sealed class SkillSettings : ISettings
    {
        private readonly Dictionary<string, string> texts =
            new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        public int Changes => 0;

        public string User => null;

        public void Add(string name, string start) => texts.TryAdd(name, start);

        public string Text(string name) => texts.GetValueOrDefault(name, "");

        public float Number(string name) => float.TryParse(Text(name), out float number) ? number : 0f;

        public void Set(string name, string value) => texts[name] = value;

        public void Set(string name, float value) => texts[name] = value.ToString(CultureInfo.InvariantCulture);

        public float Start(string setting) => throw new NotSupportedException();

        public bool TryRange(string setting, out float lowest, out float highest) => throw new NotSupportedException();

        public void Apply(SettingsFor use) => throw new NotSupportedException();

        public IReadOnlyList<string> Users() => throw new NotSupportedException();

        public bool IsUserName(string name) => throw new NotSupportedException();

        public void Load(string user) => throw new NotSupportedException();

        public void Save() => throw new NotSupportedException();
    }
}

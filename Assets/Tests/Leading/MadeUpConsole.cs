using System;
using System.Collections.Generic;
using System.Globalization;
using Overdue.Asking;
using Overdue.Settings;

namespace Overdue.Tests
{
    /// <summary>The variables of the console, and what the player has set for walking and for standing.</summary>
    internal sealed class MadeUpSettings : ISettings
    {
        private readonly Dictionary<string, string> values =
            new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        private readonly Dictionary<SettingsFor, Dictionary<string, float>> sets =
            new Dictionary<SettingsFor, Dictionary<string, float>>
            {
                [SettingsFor.Walking] = AsAtFirst(lag: 2f),
                [SettingsFor.Standing] = AsAtFirst(lag: 5f),
            };

        /// <summary>What was put to use since the last frame began, in its order.</summary>
        public List<SettingsFor> Applied { get; } = new List<SettingsFor>();

        public int Changes { get; private set; }

        public string User => null;

        /// <summary>The player chooses another value, which counts from the next time these are put to use.</summary>
        public void Choose(SettingsFor use, string name, float value) => sets[use][name] = value;

        /// <summary>The same for both.</summary>
        public void Choose(string name, float value)
        {
            Choose(SettingsFor.Walking, name, value);
            Choose(SettingsFor.Standing, name, value);
        }

        public void Add(string name, string start) => values.TryAdd(name, start);

        public string Text(string name) => values.TryGetValue(name, out string value) ? value : string.Empty;

        public float Number(string name) => float.TryParse(
            Text(name), NumberStyles.Float, CultureInfo.InvariantCulture, out float number) ? number : 0f;

        public void Set(string name, string value)
        {
            values[name] = value;
            Changes++;
        }

        public void Set(string name, float value) => Set(name, value.ToString(CultureInfo.InvariantCulture));

        public float Start(string setting) => 0f;

        public bool TryRange(string setting, out float lowest, out float highest)
        {
            lowest = highest = 0f;
            return false;
        }

        public void Apply(SettingsFor use)
        {
            Applied.Add(use);
            foreach (KeyValuePair<string, float> one in sets[use])
            {
                Set(one.Key, one.Value);
            }
        }

        public IReadOnlyList<string> Users() => throw new NotSupportedException();

        public bool IsUserName(string name) => throw new NotSupportedException();

        public void Load(string user) => throw new NotSupportedException();

        public void Save() => throw new NotSupportedException();

        private static Dictionary<string, float> AsAtFirst(float lag) => new Dictionary<string, float>
        {
            ["sensitivity"] = 2f, ["m_yaw"] = 0.05f, ["m_pitch"] = 0.05f, ["cam_fardist"] = 64f, ["cam_lift"] = 72f,
            ["cam_fwddist"] = 0f, ["cam_lagfactor"] = lag, ["cam_oh"] = 50f, ["cam_ov"] = 50f, ["cam_ih"] = 90f, ["cam_iv"] = 90f,
        };
    }

    /// <summary>The console's commands, called with a line.</summary>
    internal sealed class LineCommands : ICommands
    {
        private readonly Dictionary<string, Action<ICall>> commands =
            new Dictionary<string, Action<ICall>>(StringComparer.OrdinalIgnoreCase);

        public void Add(string name, Action<ICall> command) => commands.Add(name, command);

        public bool Has(string name) => commands.ContainsKey(name);

        public bool Run(ICall call)
        {
            bool isThere = commands.TryGetValue(call.Name, out Action<ICall> command);
            command?.Invoke(call);
            return isThere;
        }

        /// <summary>Runs a line whose words are parted by blanks.</summary>
        public bool Run(string line) => Run(new Call(line.Split(' ')));

        private sealed class Call : ICall
        {
            private readonly string[] words;

            public Call(string[] words) => this.words = words;

            public string Name => words[0];

            public int Count => words.Length - 1;

            public string Text(int index) => words[index + 1];

            public double Number(int index) => double.Parse(Text(index), CultureInfo.InvariantCulture);

            public void Answer(int index, double value) => throw new NotSupportedException();

            public string Rest => throw new NotSupportedException();

            public string Word(int index) => throw new NotSupportedException();

            public void Answer(int index, string text) => throw new NotSupportedException();
        }
    }
}

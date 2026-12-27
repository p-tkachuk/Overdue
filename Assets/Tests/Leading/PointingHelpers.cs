using System;
using System.Collections.Generic;
using System.Numerics;
using Overdue.Asking;
using Overdue.Levels;
using Overdue.Movers;
using Overdue.Settings;

namespace Overdue.Tests
{
    /// <summary>Keys, of which only the left one of the mouse is ever pressed.</summary>
    internal sealed class KeysWithAClick : IKeys
    {
        /// <summary>Whether it goes down in this frame.</summary>
        public bool IsClicked { get; set; }

        public int InUse => throw new NotSupportedException();

        public IReadOnlyList<string> Choosable => throw new NotSupportedException();

        public ButtonState Button(string name) =>
            name == "lmb" ? new ButtonState(IsClicked, IsClicked, false) : default;

        public void Press(string key) => throw new NotSupportedException();

        public void Release(string key) => throw new NotSupportedException();

        public string Line(int set, int key) => throw new NotSupportedException();

        public void Bind(string key, string line) => throw new NotSupportedException();

        public void Bind(int key, string line) => throw new NotSupportedException();

        public bool Push() => throw new NotSupportedException();

        public void Remove(int set) => throw new NotSupportedException();

        public void Restore() => throw new NotSupportedException();

        public IReadOnlyList<string> KeysOf(string line) => throw new NotSupportedException();

        public IReadOnlyList<string> FirstKeysOf(string line) => throw new NotSupportedException();

        public void Choose(string line, IReadOnlyList<string> keys) => throw new NotSupportedException();
    }

    /// <summary>The variables of the console, and nothing more.</summary>
    internal sealed class VariablesForPointing : ISettings
    {
        private readonly Dictionary<string, string> values =
            new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        public int Changes { get; private set; }

        public string User => null;

        public void Add(string name, string start) => values.TryAdd(name, start);

        public string Text(string name) => values.TryGetValue(name, out string value) ? value : string.Empty;

        public float Number(string name) => float.TryParse(Text(name), out float number) ? number : 0f;

        public void Set(string name, string value)
        {
            values[name] = value;
            Changes++;
        }

        public void Set(string name, float value) => Set(name, value.ToString());

        public float Start(string setting) => 0f;

        public bool TryRange(string setting, out float lowest, out float highest)
        {
            lowest = highest = 0f;
            return false;
        }

        public void Apply(SettingsFor use)
        {
        }

        public IReadOnlyList<string> Users() => throw new NotSupportedException();

        public bool IsUserName(string name) => throw new NotSupportedException();

        public void Load(string user) => throw new NotSupportedException();

        public void Save() => throw new NotSupportedException();
    }

    /// <summary>The console's commands, called with numbers.</summary>
    internal sealed class LinesForPointing : ICommands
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

        public bool Run(string name, params double[] numbers) => Run(new Call(name, numbers));

        private sealed class Call : ICall
        {
            private readonly double[] numbers;

            public Call(string name, double[] numbers)
            {
                Name = name;
                this.numbers = numbers;
            }

            public string Name { get; }

            public int Count => numbers.Length;

            public string Text(int index) => numbers[index].ToString();

            public double Number(int index) => numbers[index];

            public void Answer(int index, double value) => throw new NotSupportedException();

            public string Rest => throw new NotSupportedException();

            public string Word(int index) => throw new NotSupportedException();

            public void Answer(int index, string text) => throw new NotSupportedException();
        }
    }

    /// <summary>Notes what is used.</summary>
    internal sealed class NotedUses : IMoversRun
    {
        public List<string> Said { get; set; }

        public void Tick(Entity entity) => throw new NotSupportedException();

        public void Use(Entity used, Entity user) => Said.Add($"{user.Number} uses {used.Number}");

        public void UseNamed(string name) => throw new NotSupportedException();

        public void Touch(Entity met, Entity mover) => throw new NotSupportedException();
    }

    /// <summary>Notes what is asked of others.</summary>
    internal sealed class NotedRequests : IRequests
    {
        public List<string> Said { get; } = new List<string>();

        public void RunLine(string line) => throw new NotSupportedException();

        public void RunEntry(string entry) => throw new NotSupportedException();

        public void Go(string mapName, string start) => throw new NotSupportedException();

        public void Fight(string battle) => throw new NotSupportedException();

        public void Talk(Entity with, string entry) => Said.Add($"talk {entry} with {with.Number}");

        public void PickUp(Entity thing) => Said.Add($"pick up {thing.Number}");

        public void Say(string message) => throw new NotSupportedException();

        public void Throw(Vector3 speed) => throw new NotSupportedException();
    }
}

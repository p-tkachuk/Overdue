using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Numerics;
using Overdue.Asking;
using Overdue.Levels;
using Overdue.Particles;
using Overdue.Showing;
using Overdue.Stories;

namespace Overdue.Tests
{
    /// <summary>A table of commands.</summary>
    internal sealed class AimTable : ICommands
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

    /// <summary>
    /// A line whose words are parted by blanks. A word that ends in "$" is the name of a text, and any other that is no
    /// number the name of a number. Both are the story's.
    /// </summary>
    internal sealed class AimCall : ICall
    {
        private readonly string[] words;
        private readonly Variables variables;

        public AimCall(string line, Variables variables)
        {
            this.variables = variables;
            words = line.Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
            Rest = line.Substring(words[0].Length).Trim();
        }

        public string Name => words[0];

        public int Count => words.Length - 1;

        public string Rest { get; }

        public string Text(int index) => Word(index).EndsWith('$') ? variables.Text(Word(index)) ?? "" : Word(index);

        public double Number(int index) =>
            double.TryParse(Word(index), NumberStyles.Float, CultureInfo.InvariantCulture, out double number)
                ? number : variables.Number(Word(index));

        public string Word(int index) => index < Count ? words[index + 1] : "";

        public void Answer(int index, double value)
        {
            if (index < Count)
            {
                variables.Set(Word(index), value);
            }
        }

        public void Answer(int index, string text)
        {
            if (index < Count)
            {
                variables.Set(Word(index), text);
            }
        }
    }

    /// <summary>Notes the entries that are asked for, and does what a test says of each.</summary>
    internal sealed class AimRequests : IRequests
    {
        public List<string> Entries { get; } = new List<string>();

        public Dictionary<string, Action> Does { get; } = new Dictionary<string, Action>();

        public void RunEntry(string entry)
        {
            Entries.Add(entry);
            if (Does.TryGetValue(entry, out Action does))
            {
                does();
            }
        }

        public void RunLine(string line) => throw new NotSupportedException();

        public void Go(string mapName, string start) => throw new NotSupportedException();

        public void Fight(string battle) => throw new NotSupportedException();

        public void Talk(Entity with, string entry) => throw new NotSupportedException();

        public void PickUp(Entity thing) => throw new NotSupportedException();

        public void Say(string message) => throw new NotSupportedException();

        public void Throw(Vector3 speed) => throw new NotSupportedException();
    }

    /// <summary>Notes what is asked of the particles.</summary>
    internal sealed class AimParticles : IParticles
    {
        public List<string> Asked { get; } = new List<string>();

        public void Start(Entity entity, Plume plume) =>
            Asked.Add($"start {entity.Number} {plume.Script} at {plume.Spot ?? "-"} number {plume.Number}");

        public void Stop(Entity entity, int number = 0) => Asked.Add($"stop {entity.Number} number {number}");

        public void Spray(Entity entity, string name, string digits) =>
            Asked.Add($"spray {entity.Number} {name} {digits}");

        public void EndSpray(Entity entity, string name = null) => Asked.Add($"end {entity.Number} {name ?? "all"}");

        public void Ahead(Level level) => throw new NotSupportedException();

        public void Ahead(string script) => throw new NotSupportedException();

        public void Enter(Level level) => throw new NotSupportedException();

        public void Leave() => throw new NotSupportedException();

        public void Frame(in Eye eye, ICollection<Patch> patches) => throw new NotSupportedException();

        public void Hurry(Entity entity, int number, float seconds) => throw new NotSupportedException();
    }
}

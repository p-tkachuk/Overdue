using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Numerics;
using Overdue.Asking;
using Overdue.Collision;
using Overdue.Leading;
using Overdue.Levels;
using Overdue.Maps;
using Overdue.Models;
using Overdue.Movers;
using Overdue.Walks;

namespace Overdue.Tests
{
    /// <summary>A table of commands.</summary>
    internal sealed class OrderTable : ICommands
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
    /// A line whose words are parted by blanks. What is in quotes is one word and means itself. A word that ends in "$"
    /// is the name of a text, and any other that is no number the name of a number, which is 0 before it is set.
    /// </summary>
    internal sealed class OrderCall : ICall
    {
        private readonly List<(string Text, bool IsQuoted)> words = new List<(string, bool)>();
        private readonly Dictionary<string, double> numbers;
        private readonly Dictionary<string, string> texts;

        public OrderCall(string line, Dictionary<string, double> numbers, Dictionary<string, string> texts)
        {
            this.numbers = numbers;
            this.texts = texts;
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
                ? texts.GetValueOrDefault(Word(index), "") : Word(index);

        public double Number(int index) =>
            double.TryParse(Word(index), NumberStyles.Float, CultureInfo.InvariantCulture, out double number)
                ? number : numbers.GetValueOrDefault(Word(index));

        public string Word(int index) => index < Count ? words[index + 1].Text : "";

        public void Answer(int index, double value)
        {
            if (index < Count)
            {
                numbers[Word(index)] = value;
            }
        }

        public void Answer(int index, string text) => throw new NotSupportedException();
    }

    /// <summary>Makes all but the class "nobody".</summary>
    internal sealed class OrderMakers : ILevels
    {
        /// <summary>What "Make" was asked with last.</summary>
        public (IReadOnlyDictionary<string, string> Words, Vector3 Place, Vector3 Angles, ISpace Ground) Asked
        {
            get; private set;
        }

        public Level Enter(IMap map, Arrival arrival) => throw new NotSupportedException();

        public Entity Make(
            Level level, IReadOnlyDictionary<string, string> words, Vector3 place, Vector3 angles, ISpace ground = null)
        {
            Asked = (new Dictionary<string, string>(words, StringComparer.OrdinalIgnoreCase), place, angles, ground);
            string name = Asked.Words["classname"];
            if (name == "nobody" || name == "")
            {
                return null;
            }

            Entity made = level.Add(Asked.Words, new EntityKind(name, Nature.Character));
            made.PutAt(place, angles);
            return made;
        }
    }

    /// <summary>
    /// Makes a lamp of "rgb" and "angles". The way to it is not the one of the game: it is what "angles" says, so that
    /// a test sees whether it was asked.
    /// </summary>
    internal sealed class OrderLights : IModelLights
    {
        public Lamp LampOf(IReadOnlyDictionary<string, string> world) =>
            new Lamp(Three(world, "rgb"), Three(world, "angles"));

        public Lighting LightingOf(IReadOnlyDictionary<string, string> thing, Lamp lamp) =>
            throw new NotSupportedException();

        public ModelLight On(Vector3 atPlace, in Stance stance, in Lighting lighting) =>
            throw new NotSupportedException();

        public void Shade(
            in ModelLight light, PassLight part, ReadOnlySpan<Vector3> normals, Span<Vector3> colors) =>
            throw new NotSupportedException();

        private static Vector3 Three(IReadOnlyDictionary<string, string> words, string key)
        {
            if (!words.TryGetValue(key, out string text))
            {
                return new Vector3(-1f);
            }

            float[] numbers = text.Split(' ', StringSplitOptions.RemoveEmptyEntries)
                .Select(word => float.Parse(word, CultureInfo.InvariantCulture)).ToArray();
            return new Vector3(numbers[0], numbers[1], numbers[2]);
        }
    }

    /// <summary>Notes what is asked for, and runs what a test has set for an entry.</summary>
    internal sealed class OrderRequests : IRequests
    {
        private readonly List<string> said;

        public OrderRequests(List<string> said) => this.said = said;

        public Dictionary<string, Action> Entries { get; } = new Dictionary<string, Action>();

        public void RunLine(string line) => said.Add("line " + line);

        public void RunEntry(string entry)
        {
            said.Add("entry " + entry);
            if (Entries.TryGetValue(entry, out Action run))
            {
                run();
            }
        }

        public void Go(string mapName, string start) => throw new NotSupportedException();

        public void Fight(string battle) => throw new NotSupportedException();

        public void Talk(Entity with, string entry) => throw new NotSupportedException();

        public void PickUp(Entity thing) => throw new NotSupportedException();

        public void Say(string message) => throw new NotSupportedException();

        public void Throw(Vector3 speed) => throw new NotSupportedException();
    }

    /// <summary>Notes what is used by its name.</summary>
    internal sealed class OrderMovers : IMoversRun
    {
        private readonly List<string> said;

        public OrderMovers(List<string> said) => this.said = said;

        public void Tick(Entity entity) => throw new NotSupportedException();

        public void Use(Entity used, Entity user) => throw new NotSupportedException();

        public void UseNamed(string name) => said.Add("use " + name);

        public void Touch(Entity met, Entity mover) => throw new NotSupportedException();
    }

    /// <summary>Notes what is asked of the walks. There is one corner, "gate".</summary>
    internal sealed class OrderWalks : IWalksRun
    {
        public const string CORNER = "gate";

        private readonly List<string> said;

        public OrderWalks(List<string> said) => this.said = said;

        /// <summary>The errand that somebody was sent on last.</summary>
        public Errand Errand { get; private set; }

        public void Tick(Entity who) => throw new NotSupportedException();

        public void Push(Entity met, Entity by) => throw new NotSupportedException();

        public void Send(Entity who, Errand errand, bool isAtOnce = true)
        {
            Errand = errand;
            said.Add($"{who.Number} is sent{(isAtOnce ? " at once" : "")}");
        }

        public bool SendAlong(Entity who, string corner)
        {
            said.Add($"{who.Number} goes along {corner}");
            return corner == CORNER;
        }

        public void Stand(Entity who, float seconds, float? yaw = null) =>
            said.Add(FormattableString.Invariant(
                $"{who.Number} stands {seconds:0.##}{(yaw is float turn ? $" facing {turn:0}" : "")}"));

        public void Follow(Entity who, Entity whom, float distance) =>
            said.Add(FormattableString.Invariant($"{who.Number} follows {whom.Number} at {distance:0.##}"));

        public void Stop(Entity who) => said.Add($"{who.Number} stops");

        public bool Turn(Entity who, float yaw) => throw new NotSupportedException();
    }

    /// <summary>Notes to which yaw of the leader the view was turned.</summary>
    internal sealed class OrderView : ILeaderViewRun
    {
        private readonly List<string> said;
        private readonly Level level;

        public OrderView(List<string> said, Level level)
        {
            this.said = said;
            this.level = level;
        }

        public float Yaw => throw new NotSupportedException();

        public bool IsFromHisEyes { get; set; }

        public IReadOnlyList<Entity> Near => throw new NotSupportedException();

        public Entity Unseen => throw new NotSupportedException();

        public void Frame(bool isLed) => throw new NotSupportedException();

        public void Center() =>
            said.Add(FormattableString.Invariant($"view turns to {level.Leader.Angles.Y:0}"));

        public void Zip() => said.Add("view zips");
    }

    /// <summary>Only there, so that it can be handed on.</summary>
    internal sealed class NoSpace : ISpace
    {
        public Meeting Move(Vector3 from, Vector3 to, Vector3 lowest, Vector3 highest, in Obstacles obstacles) =>
            throw new NotSupportedException();

        public Matter At(Vector3 point) => throw new NotSupportedException();

        public void FindTouched(Vector3 lowest, Vector3 highest, Stops kind, List<Entity> found) =>
            throw new NotSupportedException();
    }
}

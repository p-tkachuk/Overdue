using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Numerics;
using System.Text;
using Overdue.Animations;
using Overdue.Collision;
using Overdue.Files;
using Overdue.Levels;
using Overdue.Maps;
using Overdue.Models;
using Overdue.Mystech;
using Overdue.Parties;
using Overdue.Settings;
using Overdue.Stories;

namespace Overdue.Tests
{
    /// <summary>The other parts of the program, as small as the tests can have them.</summary>
    internal sealed class PartsForSaves
    {
        public IKinds Kinds { get; } = new FewKinds();

        public IModelLights Lights { get; } = new LampByWords();

        public OneWeather Weathers { get; } = new OneWeather();

        public EmptySpaces Collision { get; } = new EmptySpaces();

        public IAnimations Animations { get; } = new FewSequences();

        public FewKeys Keys { get; } = new FewKeys();

        public IGameTexts Texts { get; } = new OneTable();

        public IGameRecords Records { get; } = new FewRecords();

        public IBugs Bugs { get; } = new PetalsAlone();

        public IDevices Devices { get; } = new Lanterns();

        /// <summary>
        /// One class of each nature, called like it in small letters, with a speed of 5; "crate", which is a thing; and
        /// "runner", a character who has all that a kind can say.
        /// </summary>
        private sealed class FewKinds : IKinds
        {
            public IReadOnlyList<EntityKind> All { get; } = Enum.GetValues(typeof(Nature)).Cast<Nature>()
                .Select(nature => new EntityKind(nature.ToString().ToLowerInvariant(), nature, "models/of/kind.mda", speed: 5f))
                .Append(new EntityKind("crate", Nature.Thing))
                .Append(new EntityKind(
                    "Runner", Nature.Character, "models/of/runner.mda", walkSpeed: 40f, runSpeed: 90f, speed: 8f,
                    hasShadow: true)).ToArray();

            public EntityKind Find(string name) =>
                All.FirstOrDefault(kind => string.Equals(kind.Name, name, StringComparison.OrdinalIgnoreCase));
        }

        /// <summary>Has nothing but the table of what can happen: three actions, and texts that are none.</summary>
        private sealed class OneTable : IGameTexts
        {
            private const string ACTIONS =
                "none\0\0\0\0INVALID_none\0\0\0\0gate\0\0\0\0THINK_shut\0\0Gate_Shut\0\0\0DO_USE_it\0gate\0USE_open\0Use_Gate\0\0\0\0";

            public IReadOnlyList<string> Differing => Array.Empty<string>();

            public string Text(string name, params object[] values) => throw new NotSupportedException();

            public bool HasText(string name) => throw new NotSupportedException();

            public byte[] Table(string name) => name == "SaveActions" ? Encoding.ASCII.GetBytes(ACTIONS) : Array.Empty<byte>();
        }

        /// <summary>
        /// A lamp with the color of "rgb", or of "r", "g" and "b", and 1 where there is none; and "angles" for its direction,
        /// or "angle" for the second number of it, or 45 120 0.
        /// </summary>
        private sealed class LampByWords : IModelLights
        {
            public Lamp LampOf(IReadOnlyDictionary<string, string> world) =>
                new Lamp(
                    Three(world, "rgb", new Vector3(One(world, "r", 1f), One(world, "g", 1f), One(world, "b", 1f))),
                    Three(world, "angles",
                        world.ContainsKey("angle") ? new Vector3(0f, One(world, "angle", 0f), 0f) : new Vector3(45f, 120f, 0f)));

            public Lighting LightingOf(IReadOnlyDictionary<string, string> thing, Lamp lamp) =>
                throw new NotSupportedException("The save says how a thing is lit.");

            public ModelLight On(Vector3 atPlace, in Stance stance, in Lighting lighting) =>
                throw new NotSupportedException();

            public void Shade(
                in ModelLight light, PassLight part, ReadOnlySpan<Vector3> normals, Span<Vector3> colors) =>
                throw new NotSupportedException();

            private static float One(IReadOnlyDictionary<string, string> words, string key, float usual) =>
                words.TryGetValue(key, out string text) ? float.Parse(text, CultureInfo.InvariantCulture) : usual;

            private static Vector3 Three(IReadOnlyDictionary<string, string> words, string key, Vector3 usual)
            {
                if (!words.TryGetValue(key, out string text))
                {
                    return usual;
                }

                float[] numbers = text.Split(' ').Select(one => float.Parse(one, CultureInfo.InvariantCulture)).ToArray();
                return new Vector3(numbers[0], numbers[1], numbers[2]);
            }
        }

        /// <summary>Knows 1 for "amb", 2 for "walk" and 4 for "talk".</summary>
        private sealed class FewSequences : IAnimations
        {
            private static readonly string[] NAMES = { null, "amb", "walk", null, "talk" };

            public string NameOf(int number, char letter) =>
                number > 0 && number < NAMES.Length && NAMES[number] != null && letter >= 'a' && letter <= 'z'
                    ? $"{NAMES[number]}_{letter}" : null;

            public int NumberOf(string sequence) => Math.Max(0, Array.IndexOf(NAMES, sequence.Substring(0, sequence.Length - 2)));

            public IAnimationsRun Enter(Level level) => throw new NotSupportedException();
        }
    }

    /// <summary>The same weather for every map.</summary>
    internal sealed class OneWeather : IWeathers
    {
        public Weather Weather { get; } = new Weather();

        public Weather Of(IMap map) => Weather;

        public void ChangeSky(Weather weather, string words) => throw new NotSupportedException();

        public void ChangeFog(Weather weather, string words) => throw new NotSupportedException();

        public void Advance(Weather weather, float seconds) => throw new NotSupportedException();
    }

    /// <summary>
    /// Gives nothing to bump into but a floor, if a test lays one, and keeps what the level had when it was asked.
    /// </summary>
    internal sealed class EmptySpaces : ICollision
    {
        /// <summary>How many entities, how many open passages, and whether there was a leader, each time.</summary>
        public List<(int Entities, int Passages, bool HasLeader)> Asked { get; } = new List<(int, int, bool)>();

        /// <summary>How high a flat floor lies that holds what comes down onto it; null for none.</summary>
        public float? Floor { get; set; }

        /// <summary>The number of the entity that the floor is; null for the map's own.</summary>
        public int? FloorIs { get; set; }

        public ISpace Enter(Level level)
        {
            Asked.Add((level.Entities.Count, level.OpenPassages.Count, level.Leader != null));
            return new FloorAlone(this, level);
        }

        private sealed class FloorAlone : ISpace
        {
            private readonly EmptySpaces spaces;
            private readonly Level level;

            public FloorAlone(EmptySpaces spaces, Level level)
            {
                this.spaces = spaces;
                this.level = level;
            }

            public Meeting Move(Vector3 from, Vector3 to, Vector3 lowest, Vector3 highest, in Obstacles obstacles)
            {
                float above = from.Z + lowest.Z - (spaces.Floor ?? float.NegativeInfinity);
                float way = from.Z - to.Z;
                if (above < 0f || above >= way)
                {
                    return new Meeting(1f, to, Vector3.Zero, 0f, null, Matter.None, null, false, null, false);
                }

                Entity floor = spaces.FloorIs is int number ? level.Find(number) : null;
                return new Meeting(
                    above / way, Vector3.Lerp(from, to, above / way), Vector3.UnitZ, spaces.Floor.Value, floor,
                    Matter.Solid, null, false, null, false);
            }

            public Matter At(Vector3 point) => throw new NotSupportedException();

            public void FindTouched(Vector3 lowest, Vector3 highest, Stops kind, List<Entity> found) =>
                throw new NotSupportedException();
        }
    }

    /// <summary>The keys that a test binds, by the set and the number of the key.</summary>
    internal sealed class FewKeys : IKeys
    {
        public Dictionary<(int Set, int Key), string> Lines { get; } = new Dictionary<(int, int), string>();

        public int InUse { get; set; }

        public IReadOnlyList<string> Choosable => throw new NotSupportedException();

        public string Line(int set, int key) => Lines.TryGetValue((set, key), out string line) ? line : string.Empty;

        public void Press(string key) => throw new NotSupportedException();

        public void Release(string key) => throw new NotSupportedException();

        public ButtonState Button(string name) => throw new NotSupportedException();

        public void Bind(string key, string line) => throw new NotSupportedException();

        public void Bind(int key, string line) => throw new NotSupportedException();

        public bool Push() => throw new NotSupportedException();

        public void Remove(int set) => throw new NotSupportedException();

        public void Restore() => throw new NotSupportedException();

        public IReadOnlyList<string> KeysOf(string line) => throw new NotSupportedException();

        public IReadOnlyList<string> FirstKeysOf(string line) => throw new NotSupportedException();

        public void Choose(string line, IReadOnlyList<string> keys) => throw new NotSupportedException();
    }
}

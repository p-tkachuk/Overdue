using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Overdue.Collision;
using Overdue.Levels;
using Overdue.Maps;
using Overdue.Parties;
using Overdue.Stories;

namespace Overdue.Tests
{
    /// <summary>
    /// Stands in for all that knows the game's data. Every class is there but those with "lost" in the name, and its
    /// model is called after it.
    /// </summary>
    internal sealed class StandInMaker : ILevels, IKinds, IGameRecords, IThings
    {
        /// <summary>What was made, such as "monster_rat at 1 2 3 facing 0 90 0"; with "down" when let down.</summary>
        public List<string> Made { get; } = new List<string>();

        IReadOnlyList<EntityKind> IKinds.All => throw new NotSupportedException();

        IReadOnlyCollection<GameRecord> IGameRecords.All => throw new NotSupportedException();

        /// <param name="pairs">Keys and values in turn.</param>
        public static Dictionary<string, string> Words(IReadOnlyList<string> pairs, string className = null)
        {
            var words = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            if (className != null)
            {
                words["classname"] = className;
            }

            for (int at = 0; at < pairs.Count; at += 2)
            {
                words[pairs[at]] = pairs[at + 1];
            }

            return words;
        }

        public Level Enter(IMap map, Arrival arrival) => throw new NotSupportedException();

        public Entity Make(
            Level level, IReadOnlyDictionary<string, string> words, Vector3 place, Vector3 angles,
            ISpace ground = null)
        {
            EntityKind kind = ((IKinds)this).Find(words["classname"]);
            if (kind == null)
            {
                return null;
            }

            Entity one = level.Add(words, kind);
            one.Lowest = kind.Lowest;
            one.Highest = kind.Highest;
            one.Stops = Stops.Box;
            one.Look.Model = kind.Model;
            one.PutAt(place, angles);
            Made.Add($"{words["classname"]} at {Text(place)} facing {Text(angles)}"
                + (ground == null ? "" : " down") + (words.Count > 1 ? " with other words" : ""));
            return one;
        }

        EntityKind IKinds.Find(string name) => name.Contains("lost") ? null : new EntityKind(
            name, Nature.Character, name + ".mda", lowest: new Vector3(-10f, -10f, 0f),
            highest: new Vector3(10f, 10f, 50f), isSolid: true, speed: 8f);

        /// <summary>
        /// The record of a name: its first word, behind "monster_", is the class, and each other word a mark. A weapon
        /// begins with "weapon" and has the second word as its class; "nothing" is no record.
        /// </summary>
        public GameRecord Find(string name)
        {
            string[] parts = name.Split(' ');
            if (parts[0] == "nothing")
            {
                return null;
            }

            if (parts[0] == "weapon" || parts[0] == "belt")
            {
                return new GameRecord(
                    name, RecordKind.Object,
                    Words(parts.Length > 1 ? new[] { "classname", parts[1] } : new string[0]));
            }

            var values = Words(parts.Skip(1).SelectMany(mark => new[] { mark, "0" }).ToList(), "monster_" + parts[0]);
            return new GameRecord(name, RecordKind.Monster, values);
        }

        public Slot? SlotOf(GameRecord thing) => thing.Name.StartsWith("weapon") ? Slot.Weapon : (Slot?)Slot.Aux;

        public bool Give(Party party, string name, int count = 1) => throw new NotSupportedException();

        public int Take(Party party, string name, int count = 1) => throw new NotSupportedException();

        public void Sort(Party party) => throw new NotSupportedException();

        public string ShownName(Thing thing) => throw new NotSupportedException();

        public IReadOnlyList<Effect> Effects(string text) => throw new NotSupportedException();

        public IReadOnlyList<Effect> EffectsOf(Member member) => throw new NotSupportedException();

        public bool CanWear(Member member, GameRecord thing) => throw new NotSupportedException();

        public bool PutOn(Party party, Member member, Thing carried) => throw new NotSupportedException();

        public void TakeOff(Party party, Member member, Thing worn) => throw new NotSupportedException();

        public Member With(Member member, Thing off, Thing on) => throw new NotSupportedException();

        public void WearBest(Party party, Member member, Func<Thing, float?> worthOfDevice) =>
            throw new NotSupportedException();

        public Liking Likes(Member member, GameRecord thing) => throw new NotSupportedException();

        public Usability CanUse(Member member, GameRecord thing) => throw new NotSupportedException();

        public bool Use(Party party, Member member, string name, out string entry) =>
            throw new NotSupportedException();

        public bool Affect(Member member, IEnumerable<Effect> effects) => throw new NotSupportedException();

        public void AddNrg(Member member, float amount) => throw new NotSupportedException();

        public void SetShields(Member member, int shields) => throw new NotSupportedException();

        private static string Text(Vector3 one) => $"{one.X} {one.Y} {one.Z}";
    }
}

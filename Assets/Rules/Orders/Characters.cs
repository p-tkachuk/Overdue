using System;
using System.Collections.Generic;
using System.Numerics;
using Overdue.Levels;
using Overdue.Parties;
using Overdue.Stories;

namespace Overdue.Orders
{
    /// <summary>
    /// Which entity each character of the story has in the level. It is remembered for as long as the level runs, so
    /// that whoever comes back is the one he was. The party's own records have nothing of it.
    /// </summary>
    internal sealed class Characters
    {
        private const string SCALES_ANEW = "1";

        private readonly ILevels levels;
        private readonly IMembers members;
        private readonly Level level;
        private readonly Party party;
        private readonly Finder finder;
        private readonly Dictionary<string, Entity> had =
            new Dictionary<string, Entity>(StringComparer.OrdinalIgnoreCase);

        // Who has got a record since the change began.
        private readonly HashSet<string> metNow = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private readonly Newcomers newcomers;
        private bool wasPartyEmpty;

        public Characters(ILevels levels, IMembers members, Level level, Party party, Finder finder)
        {
            this.levels = levels;
            this.members = members;
            this.level = level;
            this.party = party;
            this.finder = finder;
            newcomers = new Newcomers(level);
            BeginChange();
        }

        /// <summary>
        /// Whether the party is in the level at all. In one that is only looked at the party has a leader and the level
        /// has none: then nobody gets an entity, and only the records change.
        /// </summary>
        public bool ArePlayed { get; private set; }

        /// <summary>Asked before anything changes the party: who gets which entity goes by how it was then.</summary>
        public void BeginChange()
        {
            ArePlayed = party.Leader == null || level.Leader != null;
            wasPartyEmpty = party.Members.Count == 0;
            metNow.Clear();
        }

        /// <summary>The record of a character, a new one if there was none.</summary>
        /// <returns>Null when the name is empty or the game has no such character.</returns>
        public Member Meet(string name)
        {
            if (name.Length == 0)
            {
                return null;
            }

            bool isKnown = party.Find(name) != null;
            Member met = members.Meet(party, name);
            if (met != null && !isKnown)
            {
                metNow.Add(met.Name);
            }

            return met;
        }

        /// <summary>The entity of a character; null for one who has none, or has lost it.</summary>
        public Entity Of(string name) =>
            had.TryGetValue(name, out Entity his) && level.Find(his.Number) == his ? his : null;

        /// <summary>
        /// The entity of a character who joins or takes the lead, and so gets one if he has none. Null when nobody can
        /// be made of him, or where nobody gets one.
        /// </summary>
        public Entity Give(string name)
        {
            if (!ArePlayed)
            {
                return null;
            }

            bool isLeader = wasPartyEmpty && level.Leader != null && IsOf(level.Leader, name);
            Entity his = isLeader ? level.Leader : Of(name);
            if (his == null)
            {
                his = metNow.Contains(name) ? MakeInsteadOfFirst(name) : FirstOf(name) ?? MakeNow(name);
            }

            return Remember(name, his);
        }

        /// <summary>
        /// Whether somebody was made as he joined or took the lead, and no tick has passed since. So he has not had his
        /// place behind the leader yet.
        /// </summary>
        public bool IsMadeNow(Entity who) => newcomers.Has(who);

        public Entity Remember(string name, Entity his)
        {
            if (his != null)
            {
                had[name] = his;
            }

            return his;
        }

        /// <summary>Whether an entity is of a character's class.</summary>
        public static bool IsOf(Entity who, string name) => who.Says(EntityWords.CLASS, ClassOf(name));

        /// <summary>The first in the level who is of a character's class; null for none.</summary>
        public Entity FirstOf(string name) => finder.ByClass(ClassOf(name));

        /// <summary>A new one where the leader of the level stands: so nobody sees him come from far away.</summary>
        public Entity Make(string name) =>
            Make(name, level.Leader?.Place ?? Vector3.Zero, level.Leader?.Angles ?? Vector3.Zero);

        /// <summary>A new one, who is remembered as the one that the character has.</summary>
        /// <param name="sequence">The word of that name; null to have none written.</param>
        public Entity Make(string name, Vector3 place, Vector3 angles, string sequence = null)
        {
            var words = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                [EntityWords.CLASS] = ClassOf(name),
                [EntityWords.SCALING] = SCALES_ANEW,
            };
            if (sequence != null)
            {
                words[EntityWords.SEQUENCE] = sequence;
            }

            return Remember(name, levels.Make(level, words, place, angles));
        }

        // A map can have somebody who only plays him until he joins.
        private Entity MakeInsteadOfFirst(string name)
        {
            Entity first = FirstOf(name);
            Entity made = MakeNow(name);
            if (first != null && made != null)
            {
                level.Remove(first);
            }

            return made;
        }

        private Entity MakeNow(string name)
        {
            Entity made = Make(name);
            if (made != null)
            {
                newcomers.Add(made);
            }

            return made;
        }

        private static string ClassOf(string name) => EntityWords.MEMBER + name.ToLowerInvariant();
    }
}

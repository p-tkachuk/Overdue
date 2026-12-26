using System;
using System.Collections.Generic;
using Overdue.Leading;
using Overdue.Levels;

namespace Overdue.Talks
{
    /// <summary>Who or what in the level is meant by the names in windows. Nobody is told when it is nobody.</summary>
    internal sealed class Names
    {
        private const string CHOSEN = "_click_";
        private const string PARTY = "PlayerChar";
        private const string MEMBER_CLASS = "character_";

        private const string SEQUENCE = "sequence";
        private const string TARGET_NAME = "targetname";
        private const string CLASS_NAME = "classname";

        private readonly Level level;
        private readonly ILeaderAheadRun ahead;

        public Names(Level level, ILeaderAheadRun ahead)
        {
            this.level = level;
            this.ahead = ahead;
        }

        /// <summary>Who talks under a name; null for nobody. It can be a thing.</summary>
        public Entity Find(string name)
        {
            string meant = Meant(name);
            return IsOfParty(meant) ? InParty(meant) : ByWord(SEQUENCE, meant) ?? ByWord(TARGET_NAME, meant);
        }

        /// <summary>The same for who is to play something: a member of the party has his short name too.</summary>
        public Entity FindWhoPlays(string name)
        {
            string meant = Meant(name);
            return IsOfParty(meant)
                ? InParty(meant)
                : ByWord(SEQUENCE, meant) ?? ByWord(TARGET_NAME, meant) ?? ByShortName(meant);
        }

        /// <summary>The same in the order in which the command that ends a talk looks for somebody.</summary>
        public Entity FindByShortNameFirst(string name)
        {
            string meant = Meant(name);
            return IsOfParty(meant)
                ? InParty(meant)
                : ByShortName(meant) ?? ByWord(TARGET_NAME, meant) ?? ByWord(SEQUENCE, meant);
        }

        private static bool IsOfParty(string name) => name.StartsWith(PARTY, StringComparison.OrdinalIgnoreCase);

        private static bool IsSame(string one, string other) =>
            string.Equals(one, other, StringComparison.OrdinalIgnoreCase);

        // The one whom the player has chosen is meant by a word of his, which others can have too.
        private string Meant(string name)
        {
            if (!IsSame(name, CHOSEN))
            {
                return name ?? string.Empty;
            }

            Entity chosen = ahead.PointedAt;
            if (chosen == null)
            {
                return string.Empty;
            }

            string target = People.Word(chosen, TARGET_NAME);
            return target.Length > 0 ? target : People.Word(chosen, SEQUENCE);
        }

        private Entity InParty(string name) => name.Substring(PARTY.Length) switch
        {
            "0" => level.Leader,
            "1" => level.Companions[0],
            "2" => level.Companions[1],
            _ => null,
        };

        private Entity ByShortName(string name) =>
            name.Length > 0 ? First(CLASS_NAME, MEMBER_CLASS + name, isMember: true) : null;

        private Entity ByWord(string key, string name) =>
            name.Length > 0 ? First(key, name, isMember: false) : null;

        // The world has words like others, but is never meant.
        private Entity First(string key, string value, bool isMember)
        {
            IReadOnlyList<Entity> all = level.Entities;
            for (int index = 0; index < all.Count; index++)
            {
                Entity one = all[index];
                if (one.Number != 0 && IsSame(People.Word(one, key), value)
                    && (!isMember || one.Kind?.Nature == Nature.Member))
                {
                    return one;
                }
            }

            return null;
        }
    }
}

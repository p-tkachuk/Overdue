using System;
using System.Collections.Generic;
using System.Linq;
using Overdue.Levels;

namespace Overdue.Tools.Npcs
{
    /// <summary>The groups in which the NPC viewer lists the classes of the game's table.</summary>
    internal enum NpcGroup
    {
        Party,
        Npc,
        Enemy,

        /// <summary>Everybody else who can walk or fly.</summary>
        Other,

        /// <summary>All that is nobody: lamps, crates, plants.</summary>
        Prop,
    }

    /// <summary>
    /// The classes of the game's table that have a model to be seen, by their names, in groups and to be searched.
    /// </summary>
    internal sealed class NpcCatalog
    {
        private const string NPC = "npc_";
        private const string ENEMY = "monster_";
        private const string MADE_BY_WHO_DRAWS = "#";
        private const string FLAT_PICTURE = ".sp2";

        private static readonly char[] BLANKS = { ' ', '\t' };

        public NpcCatalog(IKinds kinds)
        {
            Kinds = kinds.All.Where(HasModel).OrderBy(kind => kind.Name, StringComparer.OrdinalIgnoreCase).ToArray();
        }

        /// <summary>All of them, by their names.</summary>
        public IReadOnlyList<EntityKind> Kinds { get; }

        public static NpcGroup GroupOf(EntityKind kind)
        {
            if (kind.Nature == Nature.Member)
            {
                return NpcGroup.Party;
            }

            if (kind.Name.StartsWith(NPC, StringComparison.OrdinalIgnoreCase))
            {
                return NpcGroup.Npc;
            }

            if (kind.Name.StartsWith(ENEMY, StringComparison.OrdinalIgnoreCase))
            {
                return NpcGroup.Enemy;
            }

            return kind.Nature is Nature.Character or Nature.Scavenger or Nature.Flyer
                ? NpcGroup.Other : NpcGroup.Prop;
        }

        public int CountOf(NpcGroup group) => Kinds.Count(kind => GroupOf(kind) == group);

        /// <summary>
        /// Those of some groups that have every word of a search in their name, model, nature or description, in any
        /// case. Without a word it is all of these groups.
        /// </summary>
        public IReadOnlyList<EntityKind> Find(string search, ICollection<NpcGroup> groups)
        {
            string[] words = search.Split(BLANKS, StringSplitOptions.RemoveEmptyEntries);
            return Kinds.Where(kind => groups.Contains(GroupOf(kind)) && words.All(word => Has(kind, word))).ToArray();
        }

        private static bool Has(EntityKind kind, string word) =>
            new[] { kind.Name, kind.Model, kind.Nature.ToString(), kind.Description }
                .Any(text => text.IndexOf(word, StringComparison.OrdinalIgnoreCase) >= 0);

        private static bool HasModel(EntityKind kind) =>
            kind.Model != null
            && !kind.Model.StartsWith(MADE_BY_WHO_DRAWS, StringComparison.Ordinal)
            && !kind.Model.EndsWith(FLAT_PICTURE, StringComparison.OrdinalIgnoreCase);
    }
}

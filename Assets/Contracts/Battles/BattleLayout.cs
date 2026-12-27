using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace Overdue.Battles
{
    /// <summary>
    /// A battle as it is laid out in its file: the places on which one stands, the ways between them, and who is to be
    /// fought. Nobody changes it: what a battle makes of it is in the battle's own records. Made by the part Battles;
    /// read by its running battle and by tools.
    /// </summary>
    public sealed class BattleLayout
    {
        /// <param name="blocks">In the order of the file. One of them is the <see cref="BlockKind.Arena"/>.</param>
        public BattleLayout(IReadOnlyList<Block> blocks)
        {
            Blocks = blocks;
            Arena = blocks.First(block => block.Kind == BlockKind.Arena);
        }

        /// <summary>
        /// All blocks in the order of the file. Whatever goes through a battle goes in this order: who is made first,
        /// and whose entry runs first.
        /// </summary>
        public IReadOnlyList<Block> Blocks { get; }

        /// <summary>What counts for the whole battle: its middle, its camera, its music.</summary>
        public Block Arena { get; }
    }

    /// <summary>One block of a layout.</summary>
    public sealed class Block
    {
        public Block(
            BlockKind kind, int number, Vector3 place, Vector3 angles, IReadOnlyList<string> records,
            IReadOnlyList<Way> ways, IReadOnlyDictionary<string, string> words)
        {
            Kind = kind;
            Number = number;
            Place = place;
            Angles = angles;
            Records = records;
            Ways = ways;
            Words = words;
        }

        public BlockKind Kind { get; }

        /// <summary>By which ways, dialogs and tactics name it; 0 when the file gives none.</summary>
        public int Number { get; }

        public Vector3 Place { get; }

        /// <summary>Pitch, yaw and roll.</summary>
        public Vector3 Angles { get; }

        /// <summary>
        /// For a <see cref="BlockKind.Fighter"/>: the names of the records of the game's data of which he is one, each
        /// as likely as the next. A name can stand here more than once. Mostly there is just one. Empty for the others.
        /// </summary>
        public IReadOnlyList<string> Records { get; }

        /// <summary>
        /// For a <see cref="BlockKind.Spot"/>: where one can step from here, in the order of the file. A way leads
        /// there and not back. Empty for a spot that nobody steps from, and for the others.
        /// </summary>
        public IReadOnlyList<Way> Ways { get; }

        /// <summary>
        /// Everything that the file writes about it, also what the members above are read from. Keys are found without
        /// case.
        /// </summary>
        public IReadOnlyDictionary<string, string> Words { get; }

        /// <summary>A value as it is written; empty without the key.</summary>
        public string Word(string key) => Words.TryGetValue(key, out string value) ? value : string.Empty;
    }

    public enum BlockKind
    {
        /// <summary>A place on which one can stand.</summary>
        Spot,

        /// <summary>The one block for the battle as a whole.</summary>
        Arena,

        /// <summary>Somebody the party meets: a monster, or a friend.</summary>
        Fighter,
    }

    /// <summary>A way from a spot to another.</summary>
    public readonly struct Way
    {
        public Way(int to, string entry)
        {
            To = to;
            Entry = entry;
        }

        /// <summary>The number of the spot it leads to.</summary>
        public int To { get; }

        /// <summary>
        /// The entry of the dialogs that brings one there; null when one just walks.
        /// </summary>
        public string Entry { get; }
    }
}

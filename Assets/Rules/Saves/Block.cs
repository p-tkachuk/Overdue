namespace Overdue.Saves
{
    /// <summary>One of the blocks that a save consists of.</summary>
    internal readonly struct Block
    {
        /// <summary>The head: its module, its kind and the length of what follows.</summary>
        public const int HEAD_SIZE = 12;

        /// <summary>Where the head has the length.</summary>
        public const int LENGTH = 8;

        private const int MODULE = 0;
        private const int KIND = 4;

        /// <param name="whole">With its head.</param>
        public Block(Piece whole)
        {
            Whole = whole;
        }

        /// <param name="whole">With its head, and nothing else.</param>
        public Block(byte[] whole)
            : this(new Piece(whole, 0, whole.Length))
        {
        }

        /// <summary>All of it as it stands in the file, with its head.</summary>
        public Piece Whole { get; }

        public Piece Content => Whole.From(HEAD_SIZE);

        public uint Module => unchecked((uint)Whole.Whole(MODULE));

        public uint Kind => unchecked((uint)Whole.Whole(KIND));

        public bool Is((uint Module, uint Kind) kind) => Module == kind.Module && Kind == kind.Kind;
    }
}

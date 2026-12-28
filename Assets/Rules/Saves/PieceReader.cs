using System.IO;
using Overdue.Basics;

namespace Overdue.Saves
{
    /// <summary>Goes through a stretch of a save from its beginning to its end.</summary>
    internal sealed class PieceReader
    {
        private readonly Piece piece;
        private int at;

        public PieceReader(Piece piece)
        {
            this.piece = piece;
        }

        public bool IsAtEnd => at == piece.Length;

        /// <exception cref="InvalidDataException">It ends before.</exception>
        public int Whole() => Take(Piece.NUMBER_SIZE).Whole(0);

        /// <summary>A whole number of eight bytes.</summary>
        /// <exception cref="InvalidDataException">It ends before.</exception>
        public long Long() => Take(Piece.LONG_SIZE).Long(0);

        /// <summary>A number that need not be whole.</summary>
        /// <exception cref="InvalidDataException">It ends before.</exception>
        public float Number() => Take(Piece.NUMBER_SIZE).Number(0);

        /// <summary>A byte without a sign.</summary>
        /// <exception cref="InvalidDataException">It ends before.</exception>
        public int Byte() => Take(1).Byte(0);

        /// <summary>The number that a list begins with: how many come then.</summary>
        /// <exception cref="InvalidDataException">It is below 0, or it ends before.</exception>
        public int Count()
        {
            int count = Whole();
            FormatGuard.Require(count >= 0, "A list in the save has fewer than none.");
            return count;
        }

        /// <summary>Goes on behind a certain whole number if that comes next, and stays where it is if not.</summary>
        /// <returns>Whether it came.</returns>
        public bool Passes(int mark)
        {
            bool isNext = piece.Length - at >= Piece.NUMBER_SIZE && piece.Whole(at) == mark;
            at += isNext ? Piece.NUMBER_SIZE : 0;
            return isNext;
        }

        /// <summary>A text with its length before it.</summary>
        /// <exception cref="InvalidDataException">It has no such length, or ends before.</exception>
        public string Text() => Take(Whole()).Text();

        /// <summary>A text with its length before it and a 0 behind it, which is counted too, up to its end.</summary>
        /// <exception cref="InvalidDataException">Its length is not that of all that is left.</exception>
        public string LastEndedText()
        {
            Piece text = Take(Whole());
            FormatGuard.Require(IsAtEnd, "A text in the save is not as long as it says.");
            return text.EndedText();
        }

        /// <summary>The next bytes.</summary>
        /// <exception cref="InvalidDataException">There are not so many, or the count is below 0.</exception>
        public Piece Take(int count)
        {
            FormatGuard.Require(count >= 0 && count <= piece.Length - at, "Something in the save goes beyond its end.");
            Piece next = piece.Part(at, count);
            at += count;
            return next;
        }

        /// <summary>All that is left.</summary>
        public Piece Rest() => Take(piece.Length - at);

        /// <summary>A block with its head.</summary>
        /// <exception cref="InvalidDataException">It ends before.</exception>
        public Block Block()
        {
            Piece head = Take(Saves.Block.HEAD_SIZE);
            return new Block(head.With(Take(head.Whole(Saves.Block.LENGTH))));
        }
    }
}

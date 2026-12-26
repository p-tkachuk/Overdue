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

        /// <summary>A block with its head.</summary>
        /// <exception cref="InvalidDataException">It ends before.</exception>
        public Block Block()
        {
            Piece head = Take(Saves.Block.HEAD_SIZE);
            return new Block(head.With(Take(head.Whole(Saves.Block.LENGTH))));
        }
    }
}

namespace Overdue.Unity.Interface
{
    /// <summary>Pieces that follow each other and show the same picture, so that they are drawn at once.</summary>
    internal readonly struct PieceRun
    {
        public PieceRun(int first, int count, KeptPicture picture)
        {
            First = first;
            Count = count;
            Picture = picture;
        }

        /// <summary>The number of the first one among all pieces.</summary>
        public int First { get; }

        public int Count { get; }

        /// <summary>The number of the one after the last.</summary>
        public int End => First + Count;

        /// <summary>Null for pieces of colours alone.</summary>
        public KeptPicture Picture { get; }

        /// <summary>The same with another end.</summary>
        public PieceRun Until(int end) => new PieceRun(First, end - First, Picture);
    }
}

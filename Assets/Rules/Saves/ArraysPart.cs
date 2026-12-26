using Overdue.Stories;

namespace Overdue.Saves
{
    /// <summary>Some of the dialogs' arrays, whose numbers stand one behind the other with nothing between.</summary>
    internal sealed class ArraysPart : SizedPart
    {
        private readonly char first;
        private readonly char last;

        /// <param name="first">The letter of the first array.</param>
        /// <param name="last">That of the last one.</param>
        /// <param name="length">How many numbers each of them has.</param>
        public ArraysPart((uint, uint) kind, char first, char last, int length)
            : base(kind, (last - first + 1) * length * Piece.NUMBER_SIZE)
        {
            this.first = first;
            this.last = last;
        }

        protected override void Read(Piece content, Story story)
        {
            int at = 0;
            for (char letter = first; letter <= last; letter++)
            {
                float[] array = story.Variables.Array(letter);
                for (int index = 0; index < array.Length; index++, at += Piece.NUMBER_SIZE)
                {
                    array[index] = content.Number(at);
                }
            }
        }

        protected override void Write(Story story, Draft content)
        {
            int at = 0;
            for (char letter = first; letter <= last; letter++)
            {
                foreach (float number in story.Variables.Array(letter))
                {
                    content.Number(at, number);
                    at += Piece.NUMBER_SIZE;
                }
            }
        }
    }
}

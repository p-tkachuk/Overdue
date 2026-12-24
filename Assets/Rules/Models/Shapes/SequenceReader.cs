using System.Collections.Generic;
using Overdue.Basics;

namespace Overdue.Models
{
    /// <summary>Finds out from the names of the frames which of them belong together.</summary>
    internal static class SequenceReader
    {
        private const int AT_NAME = 24;

        // The field has one byte more, which does not count.
        private const int LETTERS = 15;

        // What comes behind the last one of these is the number of the frame within its sequence.
        private const char MARK = '_';

        public static IReadOnlyList<Sequence> Read(byte[] file, ModelHeader header)
        {
            var sequences = new List<Sequence>();
            string name = null;
            int first = 0;
            for (int frame = 0; frame < header.FrameCount; frame++)
            {
                string next = SequenceOf(
                    GameText.ReadFixed(file, header.Frames + frame * header.FrameSize + AT_NAME, LETTERS));
                if (next != name)
                {
                    Add(sequences, name, first, frame);
                    name = next;
                    first = frame;
                }
            }

            Add(sequences, name, first, header.FrameCount);
            return sequences.ToArray();
        }

        private static void Add(List<Sequence> sequences, string name, int first, int end)
        {
            if (name != null)
            {
                sequences.Add(new Sequence(name, first, end - first));
            }
        }

        private static string SequenceOf(string frame)
        {
            int end = frame.LastIndexOf(MARK);
            return end < 0 ? null : frame.Substring(0, end).ToLowerInvariant();
        }
    }
}

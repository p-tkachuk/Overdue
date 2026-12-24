using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.IO;
using Overdue.Basics;

namespace Overdue.Models
{
    /// <summary>Reads the sequences of a model with bones, whose frames follow each other.</summary>
    internal static class BoneSequences
    {
        private const int NAME = 16;
        private const int AT_FIRST = NAME;
        private const int AT_LAST = AT_FIRST + sizeof(int);

        public static IReadOnlyList<Sequence> Read(byte[] file, BoneHeader header)
        {
            var sequences = new List<Sequence>();
            long frame = 0;
            for (int index = 0; index < header.SequenceCount; index++)
            {
                int at = header.Sequences + index * BoneHeader.SEQUENCE;
                string name = GameText.ReadFixed(file, at, NAME).ToLowerInvariant();
                // The numbers themselves say nothing.
                long count = 1L + BinaryPrimitives.ReadInt32LittleEndian(file.AsSpan(at + AT_LAST))
                    - BinaryPrimitives.ReadInt32LittleEndian(file.AsSpan(at + AT_FIRST));
                if (count < 1 || frame + count > header.FrameCount)
                {
                    throw new InvalidDataException(
                        $"The sequence {name} has {count} frames from {frame} of {header.FrameCount}.");
                }

                Add(sequences, new Sequence(name, (int)frame, (int)count));
                frame += count;
            }

            return sequences.ToArray();
        }

        // One with the same name as the last one goes on with it.
        private static void Add(List<Sequence> sequences, Sequence next)
        {
            int last = sequences.Count - 1;
            if (last >= 0 && sequences[last].Name == next.Name)
            {
                sequences[last] = new Sequence(next.Name, sequences[last].First, sequences[last].Count + next.Count);
            }
            else
            {
                sequences.Add(next);
            }
        }
    }
}

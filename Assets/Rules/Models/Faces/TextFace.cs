using System;
using System.Buffers.Binary;
using System.IO;
using System.Linq;
using System.Numerics;
using Overdue.Basics;

namespace Overdue.Models
{
    /// <summary>Reads the face that is written at the end of a text about a model.</summary>
    internal static class TextFace
    {
        private const string TURNS = "BONE";
        private const int AT_BONE_OF_TURNS = 20;
        private const int AT_MATRICES = 24;
        private const int MATRIX = 64;
        private const int ROW = 16;

        private const string SHAPES = "MRPH";
        private const int AT_BONE_OF_SHAPES = 8;
        private const int AT_COUNT = 12;
        private const int AT_SHAPES = 16;
        private const int SHAPE = 12;
        private const int AT_START = 4;
        private const int AT_LENGTH = 8;

        private const int MOVE = 16;
        private const int AT_WAY = 4;

        private const string HEAD = "HEAD";

        // The last channel that opens a shape, and the one that keeps the mouth shut.
        private const int LAST_CHANNEL = 18;
        private const int SHUT_CHANNEL = 9;

        /// <param name="placeCount">How many places the text's model has.</param>
        /// <returns>Null when it has none.</returns>
        /// <exception cref="InvalidDataException">The face is damaged.</exception>
        public static Face Read(string text, int placeCount)
        {
            byte[] turns = null;
            byte[] shapes = null;
            foreach (FaceBlock block in FaceBlock.ReadAll(text))
            {
                if (block.Name == TURNS)
                {
                    turns ??= OfHead(block, AT_BONE_OF_TURNS);
                }
                else if (block.Name == SHAPES)
                {
                    shapes ??= OfHead(block, AT_BONE_OF_SHAPES);
                }
            }

            return turns == null || shapes == null
                ? null
                : new Face(ReadShapes(shapes, placeCount), new HeadTurns(ReadTurns(turns)));
        }

        // Null for a block that belongs to something else.
        private static byte[] OfHead(FaceBlock block, int atBone)
        {
            byte[] bytes = block.ToArray();
            return bytes.Length >= atBone + HEAD.Length
                && GameText.ENCODING.GetString(bytes, atBone, HEAD.Length) == HEAD ? bytes : null;
        }

        private static Transfer[] ReadTurns(byte[] block)
        {
            var turns = new Transfer[(block.Length - AT_MATRICES) / MATRIX];
            for (int frame = 0; frame < turns.Length; frame++)
            {
                int at = AT_MATRICES + frame * MATRIX;
                turns[frame] = new Transfer(
                    Floats.Vector(block, at), Floats.Vector(block, at + ROW), Floats.Vector(block, at + ROW + ROW),
                    Vector3.Zero);
            }

            return turns;
        }

        private static FaceMove[][] ReadShapes(byte[] block, int placeCount)
        {
            FormatGuard.Require(block.Length >= AT_SHAPES, "The shapes of a face end before they begin.");
            int count = BinaryPrimitives.ReadInt32LittleEndian(block.AsSpan(AT_COUNT));
            FormatGuard.RequireRange(block.Length, AT_SHAPES, (long)count * SHAPE, "The table of a face's shapes");
            return Enumerable.Range(0, LAST_CHANNEL + 1).Select(ShapeOf)
                .Select(shape => shape < count ? ReadShape(block, shape, placeCount) : Array.Empty<FaceMove>())
                .ToArray();
        }

        // The shape 0 is that of the shut mouth, and the shape 10 has no channel.
        private static int ShapeOf(int channel) => channel == SHUT_CHANNEL ? 0 : channel + 1;

        private static FaceMove[] ReadShape(byte[] block, int shape, int placeCount)
        {
            int entry = AT_SHAPES + shape * SHAPE;
            int start = BinaryPrimitives.ReadInt32LittleEndian(block.AsSpan(entry + AT_START));
            int length = BinaryPrimitives.ReadInt32LittleEndian(block.AsSpan(entry + AT_LENGTH));
            if (length == 0)
            {
                return Array.Empty<FaceMove>();
            }

            FormatGuard.RequireRange(block.Length, start, (long)length * MOVE, "A shape of a face");
            var moves = new FaceMove[length];
            for (int index = 0; index < length; index++)
            {
                int at = start + index * MOVE;
                int place = BinaryPrimitives.ReadInt32LittleEndian(block.AsSpan(at));
                if (place < 0 || place >= placeCount)
                {
                    throw new InvalidDataException($"A face moves the place {place} of {placeCount}.");
                }

                moves[index] = new FaceMove(place, 0, Floats.Vector(block, at + AT_WAY));
            }

            return moves;
        }

        /// <summary>The whole head turns as one, and has a matrix for each frame.</summary>
        private sealed class HeadTurns : IFaceTurns
        {
            private readonly Transfer[] ofFrames;

            public HeadTurns(Transfer[] ofFrames)
            {
                this.ofFrames = ofFrames;
            }

            public int Count => 1;

            public long Size => (long)ofFrames.Length * Transfer.SIZE;

            // In a frame without a matrix all ways come to nothing.
            public void At(int frame, Span<Transfer> turns) =>
                turns[0] = frame < ofFrames.Length ? ofFrames[frame] : default;
        }
    }
}

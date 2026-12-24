using System;
using System.Linq;
using System.Numerics;

namespace Overdue.Models
{
    /// <summary>
    /// What a model's face can do: shapes that are opened by the channels, each of which moves some of the places.
    /// </summary>
    internal sealed class Face
    {
        private readonly FaceMove[][] shapes;
        private readonly IFaceTurns turns;

        /// <param name="shapes">
        /// What the channel of the same number opens. One that does nothing opens an empty shape.
        /// </param>
        public Face(FaceMove[][] shapes, IFaceTurns turns)
        {
            this.shapes = shapes;
            this.turns = turns;
        }

        /// <summary>In bytes.</summary>
        public long Size => turns.Size + shapes.Sum(shape => (long)shape.Length * FaceMove.SIZE);

        /// <summary>Adds what the open channels move to places that have been posed.</summary>
        /// <param name="pair">The frames of the pose.</param>
        public void Move(in FramePair pair, ReadOnlySpan<float> channels, Span<Vector3> places)
        {
            channels = channels.Slice(0, Math.Min(channels.Length, shapes.Length));
            if (!IsAnyOpen(channels))
            {
                return;
            }

            int count = turns.Count;
            Span<Transfer> now = count <= Transfer.MOST_ON_STACK ? stackalloc Transfer[count] : new Transfer[count];
            turns.At(pair.One, now);
            if (!pair.IsSingle)
            {
                Span<Transfer> next =
                    count <= Transfer.MOST_ON_STACK ? stackalloc Transfer[count] : new Transfer[count];
                turns.At(pair.Other, next);
                Transfer.Mix(pair, now, next);
            }

            for (int channel = 0; channel < channels.Length; channel++)
            {
                float open = channels[channel];
                if (open > 0f)
                {
                    Open(shapes[channel], open, now, places);
                }
            }
        }

        private static bool IsAnyOpen(ReadOnlySpan<float> channels)
        {
            foreach (float open in channels)
            {
                if (open > 0f)
                {
                    return true;
                }
            }

            return false;
        }

        private static void Open(
            FaceMove[] shape, float open, ReadOnlySpan<Transfer> turns, Span<Vector3> places)
        {
            foreach (FaceMove move in shape)
            {
                Vector3 way = turns[move.Turn].Way(move.Way);
                Vector3 place = places[move.Place];
                var moved = new Vector3(place.X + way.X * open, place.Y + way.Y * open, place.Z + way.Z * open);
                // Frames that make no sense can lead too far off. There the face stays as it is.
                places[move.Place] = moved.IsSound() ? moved : place;
            }
        }
    }

    /// <summary>How a shape of a face moves a place when it is fully open.</summary>
    internal readonly struct FaceMove
    {
        /// <summary>The bytes of one.</summary>
        public const int SIZE = sizeof(int) + sizeof(int) + Floats.VECTOR;

        public FaceMove(int place, int turn, Vector3 way)
        {
            Place = place;
            Turn = turn;
            Way = way;
        }

        /// <summary>The number of the place.</summary>
        public int Place { get; }

        /// <summary>Which of the <see cref="IFaceTurns"/> turns the way.</summary>
        public int Turn { get; }

        /// <summary>Where the place is moved, before it is turned as the head is in a frame.</summary>
        public Vector3 Way { get; }
    }

    /// <summary>How the parts of a head are turned from frame to frame.</summary>
    internal interface IFaceTurns
    {
        /// <summary>How many there are.</summary>
        int Count { get; }

        /// <summary>In bytes.</summary>
        long Size { get; }

        /// <summary>All of them in a frame that the model has.</summary>
        void At(int frame, Span<Transfer> turns);
    }
}

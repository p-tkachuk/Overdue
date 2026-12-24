using System;
using System.Numerics;
using System.Runtime.CompilerServices;

namespace Overdue.Models
{
    /// <summary>Takes places out of one space into another: turns them, and then moves them.</summary>
    /// <remarks>Reckons with single numbers: that is quick also where the runtime knows no vectors.</remarks>
    internal readonly struct Transfer
    {
        /// <summary>
        /// How many of them at most are kept on the stack. No real model has more bones; the others make garbage.
        /// </summary>
        public const int MOST_ON_STACK = 128;

        /// <summary>The bytes of one.</summary>
        public const int SIZE = 4 * Floats.VECTOR;

        private readonly Vector3 ofX;
        private readonly Vector3 ofY;
        private readonly Vector3 ofZ;
        private readonly Vector3 move;

        /// <param name="ofX">What a way of 1 along X becomes.</param>
        /// <param name="move">What is added to a place when it is turned.</param>
        public Transfer(Vector3 ofX, Vector3 ofY, Vector3 ofZ, Vector3 move)
        {
            this.ofX = ofX;
            this.ofY = ofY;
            this.ofZ = ofZ;
            this.move = move;
        }

        /// <summary>Leaves everything where it is.</summary>
        public static Transfer Rest => new Transfer(Vector3.UnitX, Vector3.UnitY, Vector3.UnitZ, Vector3.Zero);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Vector3 Place(Vector3 place) => new Vector3(
            ofX.X * place.X + ofY.X * place.Y + ofZ.X * place.Z + move.X,
            ofX.Y * place.X + ofY.Y * place.Y + ofZ.Y * place.Z + move.Y,
            ofX.Z * place.X + ofY.Z * place.Y + ofZ.Z * place.Z + move.Z);

        /// <summary>The same for a way from one place to another, which is turned only.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Vector3 Way(Vector3 way) => new Vector3(
            ofX.X * way.X + ofY.X * way.Y + ofZ.X * way.Z,
            ofX.Y * way.X + ofY.Y * way.Y + ofZ.Y * way.Z,
            ofX.Z * way.X + ofY.Z * way.Y + ofZ.Z * way.Z);

        /// <summary>What does this first and then the next one.</summary>
        public Transfer Then(in Transfer next) =>
            new Transfer(next.Way(ofX), next.Way(ofY), next.Way(ofZ), next.Place(move));

        /// <summary>
        /// Makes of those in the one frame what lies between them and those in the other. What such a one gives is what
        /// lies between that which the two give.
        /// </summary>
        public static void Mix(in FramePair pair, Span<Transfer> ofOne, ReadOnlySpan<Transfer> ofOther)
        {
            for (int index = 0; index < ofOne.Length; index++)
            {
                ref readonly Transfer one = ref ofOne[index];
                ref readonly Transfer other = ref ofOther[index];
                ofOne[index] = new Transfer(
                    pair.Mix(one.ofX, other.ofX), pair.Mix(one.ofY, other.ofY), pair.Mix(one.ofZ, other.ofZ),
                    pair.Mix(one.move, other.move));
            }
        }
    }
}

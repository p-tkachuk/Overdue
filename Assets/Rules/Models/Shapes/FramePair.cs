using System.Numerics;
using System.Runtime.CompilerServices;

namespace Overdue.Models
{
    /// <summary>The two frames that a moment lies between, and how much of each there is.</summary>
    internal readonly struct FramePair
    {
        private FramePair(int one, int other, float share)
        {
            One = one;
            Other = other;
            ShareOfOne = 1f - share;
            ShareOfOther = share;
        }

        public int One { get; }

        public int Other { get; }

        public float ShareOfOne { get; }

        public float ShareOfOther { get; }

        /// <summary>Whether there is nothing of the other one.</summary>
        public bool IsSingle => ShareOfOther == 0f;

        /// <param name="count">How many frames the model has.</param>
        public static FramePair Of(Moment moment, int count)
        {
            int one = Known(moment.Frame, count);
            int other = Known(moment.Next, count);
            return new FramePair(one, other, one == other ? 0f : moment.Share);
        }

        /// <summary>A frame that the model does not have is its first.</summary>
        public static int Known(int frame, int count) => frame >= 0 && frame < count ? frame : 0;

        /// <summary>What lies between that which something is in the one frame, and in the other.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Vector3 Mix(Vector3 inOne, Vector3 inOther) => new Vector3(
            inOne.X * ShareOfOne + inOther.X * ShareOfOther,
            inOne.Y * ShareOfOne + inOther.Y * ShareOfOther,
            inOne.Z * ShareOfOne + inOther.Z * ShareOfOther);
    }
}

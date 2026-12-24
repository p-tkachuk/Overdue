using System;
using System.Numerics;

namespace Overdue.Models
{
    /// <summary>What a frame says about all its places.</summary>
    internal readonly struct FrameHead
    {
        // No frame of a real model is anywhere near it.
        private const float FARTHEST = 1e6f;

        private FrameHead(Vector3 steps, Vector3 corner)
        {
            Steps = steps;
            Corner = corner;
            IsFilled = true;
        }

        /// <summary>What each of a place's numbers is worth.</summary>
        public Vector3 Steps { get; }

        /// <summary>Where a place is whose numbers are all 0.</summary>
        public Vector3 Corner { get; }

        /// <summary>False for a frame that nobody filled in. Its places are all at 0, as is its corner.</summary>
        public bool IsFilled { get; }

        public static FrameHead Read(byte[] file, int at)
        {
            Vector3 steps = Floats.Vector(file, at);
            Vector3 corner = Floats.Vector(file, at + Floats.VECTOR);
            return IsSound(steps) && IsSound(corner) ? new FrameHead(steps, corner) : default;
        }

        // False also for what is not a number.
        private static bool IsSound(Vector3 three) =>
            Math.Abs(three.X) <= FARTHEST && Math.Abs(three.Y) <= FARTHEST && Math.Abs(three.Z) <= FARTHEST;
    }
}

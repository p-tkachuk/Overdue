using System.Numerics;

namespace Overdue.Models
{
    /// <summary>
    /// Two frames and how much of each there is at a moment. A place is the numbers it has in the one, times that one's
    /// steps, and the same of the other, and the corner.
    /// </summary>
    internal readonly struct FrameMix
    {
        public FrameMix(int one, FrameHead headOfOne, int other, FrameHead headOfOther, float share)
        {
            One = one;
            Other = other;
            ShareOfOne = 1f - share;
            ShareOfOther = share;
            StepsOfOne = headOfOne.Steps * ShareOfOne;
            StepsOfOther = headOfOther.Steps * ShareOfOther;
            Corner = headOfOne.Corner * ShareOfOne + headOfOther.Corner * ShareOfOther;
            IsOneFilled = headOfOne.IsFilled;
            IsOtherFilled = headOfOther.IsFilled;
        }

        /// <summary>A single frame, of which there is all.</summary>
        public FrameMix(int one, FrameHead head)
            : this(one, head, one, head, 0f)
        {
        }

        public int One { get; }

        public int Other { get; }

        public float ShareOfOne { get; }

        public float ShareOfOther { get; }

        /// <summary>Already times its share, as the other two are.</summary>
        public Vector3 StepsOfOne { get; }

        public Vector3 StepsOfOther { get; }

        public Vector3 Corner { get; }

        public bool IsOneFilled { get; }

        public bool IsOtherFilled { get; }

        /// <summary>Whether there is nothing of the other one.</summary>
        public bool IsSingle => ShareOfOther == 0f;
    }
}

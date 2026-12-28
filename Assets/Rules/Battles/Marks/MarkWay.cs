using System.Numerics;

namespace Overdue.Battles
{
    /// <summary>
    /// The line from one place towards another. It is level, but as long as the two are apart with their heights: so
    /// it ends beyond the second one when that is higher or lower.
    /// </summary>
    internal readonly struct MarkWay
    {
        public MarkWay(Vector3 from, Vector3 to)
        {
            From = from;
            Vector3 whole = to - from;
            Length = whole.Length();
            var level = new Vector3(whole.X, whole.Y, 0f);
            Ahead = level == Vector3.Zero ? Vector3.UnitX : Vector3.Normalize(level);
            Left = new Vector3(-Ahead.Y, Ahead.X, 0f);
        }

        public Vector3 From { get; }

        public float Length { get; }

        /// <summary>Where it leads, 1 long.</summary>
        public Vector3 Ahead { get; }

        /// <summary>To the left of that, 1 long.</summary>
        public Vector3 Left { get; }
    }
}

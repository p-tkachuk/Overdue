using Overdue.Showing;
using MapVector = System.Numerics.Vector3;

namespace Overdue.Unity.Levels
{
    /// <summary>
    /// Patches that follow each other in the list of a frame with the same paint and the same place that they count as
    /// being at, so that they are drawn at once.
    /// </summary>
    internal readonly struct PatchRun
    {
        /// <param name="first">The index of its first patch.</param>
        /// <param name="at">Null for those that come before the bodies of the map.</param>
        public PatchRun(PatchPaint paint, MapVector? at, int first, int count)
        {
            Paint = paint;
            At = at;
            First = first;
            Count = count;
        }

        public PatchPaint Paint { get; }

        public MapVector? At { get; }

        public int First { get; }

        public int Count { get; }
    }
}

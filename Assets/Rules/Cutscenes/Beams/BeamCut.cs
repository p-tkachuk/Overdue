using System.Numerics;

namespace Overdue.Cutscenes
{
    /// <summary>A cut across a band, where one of its squares begins or ends.</summary>
    internal readonly struct BeamCut
    {
        public BeamCut(Vector3 middle, Vector3 reach, float alpha)
        {
            Middle = middle;
            Reach = reach;
            Alpha = alpha;
        }

        public Vector3 Middle { get; }

        /// <summary>
        /// The way from the middle to one side of the band, where A and B are; the other side is as far the other way.
        /// </summary>
        public Vector3 Reach { get; }

        public float Alpha { get; }

        /// <summary>The same cut of the glow that lies over the band.</summary>
        /// <param name="width">How many times as wide the glow is.</param>
        public BeamCut Glow(float width) => new BeamCut(Middle, Reach * width, Alpha / 2f);
    }
}

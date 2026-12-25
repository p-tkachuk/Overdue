using System.Collections.Generic;
using System.Numerics;

namespace Overdue.Showing
{
    /// <summary>
    /// The pointer while the player walks about: a small model that floats in the level, before what the mouse points
    /// at. Held by Play, written by the part Leader, and drawn by Unity's side, the first frame of the model that the
    /// game has for it, at full light.
    /// </summary>
    public sealed class FloatingPointer
    {
        /// <summary>Whether it is there. If not, the rest means nothing.</summary>
        public bool IsShown { get; set; }

        /// <summary>Where it is, in map space.</summary>
        public Vector3 Place { get; set; }

        /// <summary>Pitch, yaw and roll in degrees, as an entity's.</summary>
        public Vector3 Angles { get; set; }

        /// <summary>How large it is.</summary>
        public float Scale { get; set; } = 1f;

        /// <summary>
        /// The places where it was in the last frames, the newest first and at most <see cref="LONGEST_TRAIL"/>;
        /// empty when it leaves no trail. That is a white band through them, two units high, which what is before it
        /// hides: seen by a fifth at the newest place, and evenly less down to a hundredth at the last.
        /// </summary>
        public List<Vector3> Trail { get; } = new List<Vector3>(LONGEST_TRAIL);

        public const int LONGEST_TRAIL = 20;
    }
}

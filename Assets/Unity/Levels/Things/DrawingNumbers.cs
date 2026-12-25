using System.Runtime.InteropServices;
using UnityEngine;
using MapVector = System.Numerics.Vector3;

namespace Overdue.Unity.Levels
{
    /// <summary>How a pass of a thing is drawn now, as the shader takes it, which has the same fields.</summary>
    [StructLayout(LayoutKind.Sequential)]
    internal struct DrawingNumbers
    {
        /// <summary>For <see cref="Light"/>: white everywhere.</summary>
        public const int WHITE = -1;

        /// <summary>What the light is multiplied by.</summary>
        public MapVector Tint;

        /// <summary>What the alpha is multiplied by. With 0 or less nothing is drawn.</summary>
        public float Alpha;

        /// <summary>How far the picture is moved on, in pictures.</summary>
        public Vector2 Drift;

        /// <summary>The index of the <see cref="StandingNumbers"/>.</summary>
        public int Standing;

        /// <summary>Where the light on the places of the model begins among all vectors.</summary>
        public int Light;
    }
}

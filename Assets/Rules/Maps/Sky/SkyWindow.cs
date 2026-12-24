using System.Linq;
using System.Numerics;

namespace Overdue.Maps
{
    /// <summary>A face of the world through which one looks at the sky.</summary>
    internal sealed class SkyWindow
    {
        private readonly FilePlane plane;

        public SkyWindow(int index, FileFace face, FilePlane plane)
        {
            Index = index;
            Outline = face.Outline.ToArray();
            this.plane = face.LooksBack ? new FilePlane(-plane.Normal, -plane.Distance) : plane;
        }

        /// <summary>Its index among the windows of the map.</summary>
        public int Index { get; }

        public Vector3[] Outline { get; }

        /// <summary>Where its front looks to.</summary>
        public Vector3 Front => plane.Normal;

        public bool IsSeenFromFront(Vector3 eye) =>
            (double)plane.Normal.X * eye.X + (double)plane.Normal.Y * eye.Y + (double)plane.Normal.Z * eye.Z
            > plane.Distance;
    }
}

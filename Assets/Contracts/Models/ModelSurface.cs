using System.Collections.Generic;
using System.Numerics;

namespace Overdue.Models
{
    /// <summary>A part of a model that has one look. It never changes; only the places it goes by are moved.</summary>
    public sealed class ModelSurface
    {
        public ModelSurface(IReadOnlyList<ModelCorner> corners, IReadOnlyList<int> triangles)
        {
            Corners = corners;
            Triangles = triangles;
        }

        /// <summary>Each once, however many triangles it is a corner of.</summary>
        public IReadOnlyList<ModelCorner> Corners { get; }

        /// <summary>Three indices of corners for each triangle. Who sees its front sees them go clockwise.</summary>
        public IReadOnlyList<int> Triangles { get; }
    }

    /// <summary>A corner of a triangle of a model.</summary>
    public readonly struct ModelCorner
    {
        public ModelCorner(int place, Vector2 onPicture)
        {
            Place = place;
            OnPicture = onPicture;
        }

        /// <summary>The number of its place among those of <see cref="IModel.Pose"/>.</summary>
        public int Place { get; }

        /// <summary>
        /// Where it is on the picture: (0, 0) is the top left corner and (1, 1) the bottom right one, whatever the
        /// size.
        /// </summary>
        public Vector2 OnPicture { get; }
    }
}

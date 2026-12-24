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
        /// <param name="color">Null for one that takes the light.</param>
        public ModelCorner(int place, Vector2 onPicture, float alpha = 1f, Vector3? color = null)
        {
            Place = place;
            OnPicture = onPicture;
            Alpha = alpha;
            Color = color;
        }

        /// <summary>The number of its place among those of <see cref="IModel.Pose"/>.</summary>
        public int Place { get; }

        /// <summary>
        /// Where it is on the picture: (0, 0) is the top left corner and (1, 1) the bottom right one, whatever the
        /// size.
        /// </summary>
        public Vector2 OnPicture { get; }

        /// <summary>What the picture's alpha is multiplied by here, from 0 to 1; 1 for most models.</summary>
        public float Alpha { get; }

        /// <summary>
        /// The colour that the picture is multiplied by here in place of the light that a pass takes; null for most.
        /// </summary>
        public Vector3? Color { get; }
    }
}

using System.Collections.Generic;
using System.Numerics;

namespace Overdue.Models
{
    /// <summary>Gathers the triangles of a surface, and gives each corner once.</summary>
    internal sealed class SurfaceTriangles
    {
        private readonly List<ModelCorner> corners = new List<ModelCorner>();
        private readonly List<int> triangles = new List<int>();
        private readonly Dictionary<(int, float, float, float, Vector3?), int> known =
            new Dictionary<(int, float, float, float, Vector3?), int>();

        /// <summary>Adds a triangle, unless it has a place twice, as nobody could see it.</summary>
        public void Add(in ModelCorner one, in ModelCorner two, in ModelCorner three)
        {
            if (one.Place != two.Place && two.Place != three.Place && three.Place != one.Place)
            {
                triangles.Add(NumberOf(one));
                triangles.Add(NumberOf(two));
                triangles.Add(NumberOf(three));
            }
        }

        public ModelSurface ToSurface() => new ModelSurface(corners.ToArray(), triangles.ToArray());

        private int NumberOf(in ModelCorner corner)
        {
            // Adding nothing makes a 0 of a -0, which is the same place on the picture but not the same key.
            Vector2 onPicture = corner.OnPicture + Vector2.Zero;
            var key = (corner.Place, onPicture.X, onPicture.Y, corner.Alpha, corner.Color);
            if (!known.TryGetValue(key, out int number))
            {
                number = corners.Count;
                corners.Add(new ModelCorner(corner.Place, onPicture, corner.Alpha, corner.Color));
                known.Add(key, number);
            }

            return number;
        }
    }
}

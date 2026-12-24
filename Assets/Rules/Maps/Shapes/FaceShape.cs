using System.Collections.Generic;
using System.Numerics;

namespace Overdue.Maps
{
    /// <summary>The corners and triangles of a face, as they are put together.</summary>
    internal sealed class FaceShape
    {
        private readonly Vector4 across;
        private readonly Vector4 down;
        private readonly LightGrid light;
        private readonly List<Corner> corners = new List<Corner>();
        private readonly List<int> triangles = new List<int>();

        /// <param name="light">The samples of its lightmap; null when it has none.</param>
        public FaceShape(FileFinish finish, LightGrid light)
        {
            bool isWater = FinishFlags.Has(finish.Flags, FinishFlags.WATER);
            across = isWater ? FromMiddle(finish.Across) : finish.Across;
            down = isWater ? FromMiddle(finish.Down) : finish.Down;
            this.light = light;
        }

        public IReadOnlyList<Corner> Corners => corners;

        /// <summary>Three indices of corners for each triangle, clockwise as seen from the front.</summary>
        public IReadOnlyList<int> Triangles => triangles;

        /// <summary>The average of corners.</summary>
        public static Vector3 Middle(IReadOnlyList<Vector3> outline)
        {
            Vector3 sum = Vector3.Zero;
            for (int corner = 0; corner < outline.Count; corner++)
            {
                sum += outline[corner];
            }

            return sum / outline.Count;
        }

        /// <summary>Adds a flat piece without any corners but its own.</summary>
        /// <param name="trianglesOfOutline">Three indices of its corners for each.</param>
        public void AddOutline(IReadOnlyList<Vector3> outline, IReadOnlyList<int> trianglesOfOutline)
        {
            int first = corners.Count;
            for (int corner = 0; corner < outline.Count; corner++)
            {
                AddCorner(outline[corner]);
            }

            for (int index = 0; index < trianglesOfOutline.Count; index++)
            {
                triangles.Add(first + trianglesOfOutline[index]);
            }
        }

        /// <summary>
        /// Adds pieces, each as triangles from its middle to its sides. Corners at one place are one, so that waves
        /// move them together.
        /// </summary>
        public void AddPieces(IReadOnlyList<Vector3[]> pieces)
        {
            var known = new Dictionary<Vector3, int>();
            foreach (Vector3[] piece in pieces)
            {
                int middle = AddCorner(Middle(piece));
                int before = Find(piece[piece.Length - 1], known);
                foreach (Vector3 place in piece)
                {
                    int corner = Find(place, known);
                    triangles.Add(middle);
                    triangles.Add(before);
                    triangles.Add(corner);
                    before = corner;
                }
            }
        }

        // Water begins its picture at the middle of the map.
        private static Vector4 FromMiddle(Vector4 axis) => new Vector4(axis.X, axis.Y, axis.Z, 0);

        private int Find(Vector3 place, Dictionary<Vector3, int> known)
        {
            if (!known.TryGetValue(place, out int corner))
            {
                corner = AddCorner(place);
                known.Add(place, corner);
            }

            return corner;
        }

        private int AddCorner(Vector3 place)
        {
            var onPicture = new Vector2(PicturePlace.Along(across, place), PicturePlace.Along(down, place));
            corners.Add(new Corner(place, onPicture, light?.OnLight(place) ?? Vector2.Zero));
            return corners.Count - 1;
        }
    }
}

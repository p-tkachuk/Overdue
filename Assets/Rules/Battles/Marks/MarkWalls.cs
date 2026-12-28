using System.Linq;
using System.Numerics;

namespace Overdue.Battles
{
    /// <summary>
    /// The two marks that stand round somebody or something: a ring, and a cross for what cannot be done.
    /// </summary>
    internal sealed class MarkWalls
    {
        private const int SIDES = 20;
        private const double WHOLE_TURN = 360.0, QUARTER_TURN = 90.0;

        // The first wall of a cross goes there before it is turned.
        private const double DIAGONAL = 45.0;

        // How far the rims are from the middle.
        private const float RISE = 4f;

        // Of the diagonal of the box.
        private const float RADIUS = 0.8f;

        private readonly MarkPieces pieces;

        // From the middle of a ring to its corners, 1 long. The first one is there again at the end.
        private readonly Vector3[] corners =
            Enumerable.Range(0, SIDES + 1).Select(at => MarkAngles.Along(at % SIDES * WHOLE_TURN / SIDES)).ToArray();

        // How far a wall of a cross goes to both sides, for a radius of 1: to the corners of a square.
        private readonly float diagonal = new Vector2(1f, 1f).Length();

        public MarkWalls(MarkPieces pieces)
        {
            this.pieces = pieces;
        }

        /// <summary>Adds a ring. From its inside it is darker.</summary>
        /// <param name="color">With the alpha that it has half way up.</param>
        public void AddRing(MarkBox box, in Vector4 color)
        {
            float radius = RadiusFor(box);
            for (int side = 0; side < SIDES; side++)
            {
                AddWall(color, box.Middle, corners[side + 1] * radius, corners[side] * radius, true);
            }

            for (int side = 0; side < SIDES; side++)
            {
                AddWall(color, box.Middle, corners[side] * radius, corners[side + 1] * radius, false);
            }
        }

        /// <summary>Adds a cross. From one side each of its two walls is darker.</summary>
        /// <param name="yaw">How far it is turned.</param>
        public void AddCross(MarkBox box, in Vector4 color, double yaw)
        {
            float far = RadiusFor(box) * diagonal;
            Vector3 first = MarkAngles.Along(yaw + DIAGONAL) * far;
            Vector3 second = MarkAngles.Along(yaw + DIAGONAL - QUARTER_TURN) * far;
            AddWall(color, box.Middle, -first, first, true);
            AddWall(color, box.Middle, -second, second, true);
            AddWall(color, box.Middle, first, -first, false);
            AddWall(color, box.Middle, second, -second, false);
        }

        private static float RadiusFor(MarkBox box) => RADIUS * box.Size.Length();

        private void AddWall(in Vector4 color, Vector3 middle, Vector3 from, Vector3 to, bool isDarker) =>
            pieces.AddWall(color, middle + from, middle + to, RISE, isDarker);
    }
}

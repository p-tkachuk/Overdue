using System;
using System.Numerics;
using Overdue.Collision;
using Overdue.Levels;
using Overdue.Maps;

namespace Overdue.Leading
{
    /// <summary>Finds the places in a level that he can be seen from, or see from.</summary>
    internal sealed class Vantage
    {
        // Two of the party are looked at in a height of their own.
        private const string LOW_KIND = "character_pal";
        private const float LOW_LIFT = 42f;
        private const string HIGH_KIND = "character_paco";
        private const float HIGH_LIFT = 92f;

        // How high over his place it begins to be looked for the point that is looked at, and how far that point is
        // kept off what is over him.
        private const float FIRST_LIFT = 17f;
        private const float OFF_CEILING = 1.5f;

        private const float EYES = 72f;
        private const float EYES_OFF_CEILING = 4f;

        private const float OFF_WALL = 1f;

        // Half the width of the cube that has to have room around the view.
        private const float HALF_CUBE = 8f;

        // The same around the point that is looked at, on its way to before him.
        private const float HALF_CUBE_AHEAD = 16f;

        private const Matter WALLS = Matter.Solid | Matter.Window | Matter.CharacterFence;

        private static readonly Obstacles OBSTACLES = new Obstacles(WALLS, WALLS);

        private readonly Level level;

        public Vantage(Level level)
        {
            this.level = level;
        }

        /// <summary>The point over him that is looked at.</summary>
        /// <param name="feet">The place where he is drawn.</param>
        /// <param name="lift">How high it is over that, unless he has a height of his own.</param>
        public Vector3 Over(Entity him, Vector3 feet, float lift)
        {
            Vector3 point = Above(feet, OwnLift(him) ?? lift);
            Meeting way = MoveCube(Above(feet, FIRST_LIFT), point, HALF_CUBE);
            return way.IsStopped && !way.BeginsInside ? way.Place + way.Normal * OFF_CEILING : point;
        }

        /// <summary>
        /// The point looked at, moved on level the way the look goes, as far as there is room. In a narrow place, where
        /// there is none to begin with, it stays.
        /// </summary>
        public Vector3 Before(Vector3 point, Gaze look, float distance)
        {
            if (distance == 0f)
            {
                return point;
            }

            Meeting way = MoveCube(point, point + look.Pitched(0f).Ahead * distance, HALF_CUBE_AHEAD);
            return way.BeginsInside ? point : way.Place;
        }

        /// <summary>The place behind him, as far back from the point looked at as there is room.</summary>
        public Vector3 Behind(Vector3 point, Gaze look, float distance) =>
            MoveCube(point, point - look.Ahead * distance, HALF_CUBE).Place;

        /// <summary>Where his eyes are.</summary>
        public Vector3 Eyes(Vector3 feet)
        {
            Vector3 eyes = Above(feet, EYES);
            Meeting way = MovePoint(feet, eyes);
            return way.IsStopped ? way.Place + way.Normal * EYES_OFF_CEILING : eyes;
        }

        /// <summary>
        /// The place itself, or for one in a wall the place before that wall, as seen from the point looked at.
        /// </summary>
        public Vector3 OutOfWall(Vector3 point, Vector3 place)
        {
            if ((level.Space.At(place) & Matter.Solid) == 0)
            {
                return place;
            }

            Meeting way = MovePoint(point, place);
            return way.IsStopped && !way.BeginsInside ? way.Place + way.Normal * OFF_WALL : place;
        }

        private static float? OwnLift(Entity him) =>
            IsKind(him, LOW_KIND) ? LOW_LIFT : IsKind(him, HIGH_KIND) ? HIGH_LIFT : (float?)null;

        private static bool IsKind(Entity him, string name) =>
            string.Equals(him.Kind?.Name, name, StringComparison.OrdinalIgnoreCase);

        private static Vector3 Above(Vector3 place, float height) => place + new Vector3(0f, 0f, height);

        private Meeting MoveCube(Vector3 from, Vector3 to, float half) =>
            level.Space.Move(from, to, new Vector3(-half), new Vector3(half), OBSTACLES);

        private Meeting MovePoint(Vector3 from, Vector3 to) =>
            level.Space.Move(from, to, Vector3.Zero, Vector3.Zero, OBSTACLES);
    }
}

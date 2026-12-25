using System;
using System.Numerics;
using Overdue.Levels;

namespace Overdue.Walks
{
    /// <summary>How a net lies in the map: its box, and the square cells in it, which lie in rows along X.</summary>
    internal readonly struct NetShape
    {
        public const string CLASS = "path_grid_center";

        /// <summary>
        /// The boxes that feel out a net are smaller by a hair than its measures: times this. It matters, as many
        /// stairs are just as high as one can go from cell to cell, and many passages just as wide as a cell.
        /// </summary>
        public const float A_HAIR_LESS = 0.999f;

        private const float DEFAULT_CELL = 32f;

        // No map has a net with nearly as many cells. One with more is broken.
        private const double MOST_CELLS = 1 << 18;

        private NetShape(Vector3 lowest, Vector3 highest, float cell, bool isLowest)
        {
            Lowest = lowest;
            Highest = highest;
            Cell = cell;
            IsLowest = isLowest;
            double columns = Math.Floor((highest.X - lowest.X) / cell);
            double rows = Math.Floor((highest.Y - lowest.Y) / cell);
            bool isSound = columns >= 1 && rows >= 1 && columns * rows <= MOST_CELLS;
            Columns = isSound ? (int)columns : 0;
            Rows = isSound ? (int)rows : 0;
        }

        /// <summary>The corners of its box in the map.</summary>
        public Vector3 Lowest { get; }

        public Vector3 Highest { get; }

        /// <summary>How long and how wide a cell is.</summary>
        public float Cell { get; }

        /// <summary>Whether one goes on the lowest of several floors, and not on the uppermost.</summary>
        public bool IsLowest { get; }

        /// <summary>How many cells there are along X; 0 for a net that is broken.</summary>
        public int Columns { get; }

        public int Rows { get; }

        /// <summary>The net that the map describes with the words of an entity.</summary>
        public static NetShape Of(Entity entity)
        {
            float cell = (float)WalkWords.Number(entity, "gridsize");
            cell = cell > 0f ? cell : DEFAULT_CELL;
            Vector3 origin = WalkWords.Place(entity, "origin");
            Vector3 one = WalkWords.Place(entity, "mins");
            Vector3 other = WalkWords.Place(entity, "maxs");
            var around = new Vector3(cell, cell, 0f);
            Vector3 middle = Moved(origin, cell);
            return new NetShape(
                middle + Moved(Vector3.Min(one, other) - around, cell),
                middle + Moved(Vector3.Max(one, other) + around, cell),
                cell,
                WalkWords.Number(entity, "lowest") != 0);
        }

        /// <summary>
        /// A net around two places that the map does not have. The first of them is the middle of a cell, so that
        /// nobody has to go back who begins there.
        /// </summary>
        /// <param name="around">How far it goes on over the ground on each side of them.</param>
        public static NetShape Around(Vector3 from, Vector3 to, float around)
        {
            const float CELL = DEFAULT_CELL;
            var wider = new Vector3(around, around, 0f);
            Vector3 least = Vector3.Min(from, to) - wider;
            Vector3 most = Vector3.Max(from, to) + wider;
            float Before(float middle, float end) =>
                middle - (MathF.Ceiling((middle - end) / CELL) + 1f / 2f) * CELL;
            float Behind(float middle, float end) =>
                middle + (MathF.Ceiling((end - middle) / CELL) + 1f / 2f) * CELL;
            return new NetShape(
                new Vector3(Before(from.X, least.X), Before(from.Y, least.Y), least.Z),
                new Vector3(Behind(from.X, most.X), Behind(from.Y, most.Y), most.Z),
                CELL,
                false);
        }

        // Over the ground whole numbers only, each moved away from 0 by what is left of it when it is divided by the
        // length of a cell. The game lays its nets like that.
        private static Vector3 Moved(Vector3 place, float cell)
        {
            float Move(float number)
            {
                float whole = MathF.Round(number, MidpointRounding.AwayFromZero);
                return whole + whole % cell;
            }

            return new Vector3(Move(place.X), Move(place.Y), place.Z);
        }
    }
}

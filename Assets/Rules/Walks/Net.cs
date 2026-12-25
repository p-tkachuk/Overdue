using System;
using System.Numerics;
using Overdue.Collision;

namespace Overdue.Walks
{
    /// <summary>
    /// A net over a piece of ground, and what is known of its cells. A cell is looked at when somebody asks for it, and
    /// then never again. Cells go by numbers, and directions too: 0 is along X, and each next one is 45 degrees farther
    /// to the left.
    /// </summary>
    internal sealed class Net
    {
        public const int DIRECTIONS = 8;

        // A place that is so much under the net is in it too.
        private const float STEP = 18f;

        // What is in the way from one cell to the next is felt with a box so high, which is carried so far over the
        // floors. It is half as wide as a cell; both less a hair.
        private const float CARRIED = 9f;
        private const float HEIGHT_CARRIED = 32f;

        // Whether one can go on in a direction: for each of them a bit that says whether it is known, and one that says
        // so.
        private const int KNOWN = DIRECTIONS;

        private static readonly (int X, int Y)[] WAYS =
        {
            (1, 0), (1, 1), (0, 1), (-1, 1), (-1, 0), (-1, -1), (0, -1), (1, -1),
        };

        private readonly NetShape shape;
        private readonly ISpace space;
        private readonly NetFloor floor;
        private Cell[] cells;

        public Net(NetShape shape, ISpace space)
        {
            this.shape = shape;
            this.space = space;
            floor = new NetFloor(shape, space);
        }

        public int Count => shape.Columns * shape.Rows;

        /// <summary>How long and how wide a cell is.</summary>
        public float CellLength => shape.Cell;

        /// <summary>Whether a place lies in its box, or would if it were a step higher.</summary>
        public bool Has(Vector3 place) =>
            place.X >= shape.Lowest.X && place.X <= shape.Highest.X
            && place.Y >= shape.Lowest.Y && place.Y <= shape.Highest.Y
            && (HasHeight(place.Z) || HasHeight(place.Z + STEP));

        /// <summary>The cell over which a place lies; -1 for none.</summary>
        public int CellAt(Vector3 place)
        {
            float column = MathF.Floor((place.X - shape.Lowest.X) / shape.Cell);
            float row = MathF.Floor((place.Y - shape.Lowest.Y) / shape.Cell);
            return column >= 0f && column < shape.Columns && row >= 0f && row < shape.Rows
                ? (int)row * shape.Columns + (int)column
                : -1;
        }

        /// <summary>Where a cell lies in its row, and which row that is.</summary>
        public (int Column, int Row) PlaceOf(int cell) => (cell % shape.Columns, cell / shape.Columns);

        /// <summary>The cell beside another one; -1 for none.</summary>
        public int Beside(int cell, int direction)
        {
            (int column, int row) = PlaceOf(cell);
            column += WAYS[direction].X;
            row += WAYS[direction].Y;
            return column >= 0 && column < shape.Columns && row >= 0 && row < shape.Rows
                ? row * shape.Columns + column
                : -1;
        }

        /// <summary>Whether one can stand in a cell.</summary>
        public bool IsOfUse(int cell) => Look(cell).IsOfUse;

        /// <summary>The middle of a cell, on its floor.</summary>
        public Vector3 MiddleOf(int cell)
        {
            Vector2 middle = Over(cell);
            return new Vector3(middle, Look(cell).Floor);
        }

        /// <summary>Whether one gets straight from a cell to the one beside it.</summary>
        public bool LeadsOn(int cell, int direction)
        {
            int known = 1 << (KNOWN + direction);
            if ((Look(cell).Ways & known) == 0)
            {
                bool isOpen = IsOpen(cell, Beside(cell, direction));
                cells[cell].Ways |= isOpen ? known | (1 << direction) : known;
            }

            return (cells[cell].Ways & (1 << direction)) != 0;
        }

        private bool HasHeight(float height) => height >= shape.Lowest.Z && height <= shape.Highest.Z;

        private bool IsOpen(int from, int to)
        {
            if (to < 0 || !IsOfUse(from) || !IsOfUse(to)
                || !(MathF.Abs(cells[from].Floor - cells[to].Floor) < shape.Cell / 2f))
            {
                return false;
            }

            float half = shape.Cell / 2f / 2f * NetShape.A_HAIR_LESS;
            Vector3 up = Vector3.UnitZ * CARRIED;
            return !space.Move(
                MiddleOf(from) + up, MiddleOf(to) + up, new Vector3(-half, -half, 0f),
                new Vector3(half, half, HEIGHT_CARRIED * NetShape.A_HAIR_LESS), Barriers.FOR_NETS).IsStopped;
        }

        private ref Cell Look(int cell)
        {
            cells ??= new Cell[Count];
            ref Cell known = ref cells[cell];
            if (!known.IsKnown)
            {
                known.IsKnown = true;
                known.IsOfUse = floor.TryFind(Over(cell), out known.Floor);
            }

            return ref known;
        }

        private Vector2 Over(int cell)
        {
            (int column, int row) = PlaceOf(cell);
            return new Vector2(shape.Lowest.X, shape.Lowest.Y)
                + new Vector2(column + 1f / 2f, row + 1f / 2f) * shape.Cell;
        }

        private struct Cell
        {
            public bool IsKnown;
            public bool IsOfUse;
            public float Floor;
            public int Ways;
        }
    }
}

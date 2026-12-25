using System;
using System.Collections.Generic;
using System.Numerics;

namespace Overdue.Walks
{
    /// <summary>
    /// Finds the shortest way through a net from one cell to another. What it goes through are the cells together with
    /// the direction in which one has come to each, as a turn has its price too. It tries first what seems to come out
    /// shortest, so that it looks at few cells.
    /// </summary>
    internal sealed class WaySearch
    {
        // What a step to the next cell costs: straight, and slantwise.
        private const int STRAIGHT = 1000;
        private const int SLANTWISE = 1414;

        // What a turn costs, by how many times 45 degrees it has. One of 45 is dearer when it leads from a straight way
        // to a slantwise one: so of ways with the same length that is the cheapest that goes slantwise first.
        private const int TURN_TO_STRAIGHT = 5;
        private const int TURN_TO_SLANTWISE = 10;
        private const int TURN_BACK = 4000;
        private static readonly int[] TURNS = { 0, 0, 1000, 3000, TURN_BACK };

        private const int DIRECTIONS = Net.DIRECTIONS;

        // For what has no direction before it.
        private const int NONE = -1;

        private readonly Net net;
        private readonly int goal;
        private readonly int goalColumn;
        private readonly int goalRow;
        private readonly Frontier frontier = new Frontier();

        // For each cell and each direction how much it costs to come there like that, as far as known, and the
        // direction before. And the least of each cell.
        private readonly int[] costs;
        private readonly sbyte[] before;
        private readonly int[] least;

        private WaySearch(Net net, int goal)
        {
            this.net = net;
            this.goal = goal;
            (goalColumn, goalRow) = net.PlaceOf(goal);
            costs = new int[net.Count * DIRECTIONS];
            before = new sbyte[net.Count * DIRECTIONS];
            least = new int[net.Count];
            Array.Fill(costs, int.MaxValue);
            Array.Fill(least, int.MaxValue);
        }

        /// <summary>A way over the middles of the cells, with those of both places; null when there is none.</summary>
        public static Way Find(Net net, Vector3 from, Vector3 to)
        {
            int start = net.CellAt(from);
            int goal = net.CellAt(to);
            if (start < 0 || goal < 0 || !net.IsOfUse(goal) || !net.IsOfUse(start))
            {
                return null;
            }

            return start == goal ? new Way(new[] { net.MiddleOf(goal) }) : new WaySearch(net, goal).FindFrom(start);
        }

        private Way FindFrom(int start)
        {
            least[start] = 0;
            for (int direction = 0; direction < DIRECTIONS; direction++)
            {
                Try(start, NONE, direction, 0);
            }

            while (!frontier.IsEmpty)
            {
                (int cost, int what) = frontier.Take();
                int cell = what / DIRECTIONS;
                int direction = what % DIRECTIONS;
                if (cost > costs[what] + LeastFrom(cell))
                {
                    // It has been found cheaper since.
                    continue;
                }

                if (cell == goal)
                {
                    return WayTo(what);
                }

                for (int next = 0; next < DIRECTIONS; next++)
                {
                    Try(cell, direction, next, costs[what]);
                }
            }

            return null;
        }

        // Goes on from a cell to the next, if that is cheaper than what is known.
        private void Try(int cell, int last, int direction, int cost)
        {
            int next = net.Beside(cell, direction);
            if (next < 0)
            {
                return;
            }

            cost += (direction % 2 == 0 ? STRAIGHT : SLANTWISE) + CostOfTurn(last, direction);
            int what = next * DIRECTIONS + direction;

            // The cheapest way to a cell goes on like any other for the price of one turn at most.
            if (cost >= costs[what] || cost - TURN_BACK >= least[next] || !net.LeadsOn(cell, direction))
            {
                return;
            }

            costs[what] = cost;
            before[what] = (sbyte)last;
            least[next] = Math.Min(least[next], cost);
            frontier.Add(cost + LeastFrom(next), what);
        }

        private static int CostOfTurn(int last, int direction)
        {
            if (last == NONE)
            {
                return 0;
            }

            int turn = Math.Abs(last - direction);
            turn = Math.Min(turn, DIRECTIONS - turn);
            return turn == 1 ? direction % 2 == 0 ? TURN_TO_STRAIGHT : TURN_TO_SLANTWISE : TURNS[turn];
        }

        // What it costs from a cell to the goal if nothing is in the way.
        private int LeastFrom(int cell)
        {
            (int column, int row) = net.PlaceOf(cell);
            int one = Math.Abs(column - goalColumn);
            int other = Math.Abs(row - goalRow);
            return Math.Min(one, other) * SLANTWISE + Math.Abs(one - other) * STRAIGHT;
        }

        // Goes back from the goal to where no direction comes before.
        private Way WayTo(int what)
        {
            int cell = what / DIRECTIONS;
            int direction = what % DIRECTIONS;
            var places = new List<Vector3> { net.MiddleOf(cell) };
            while (direction != NONE)
            {
                int last = before[cell * DIRECTIONS + direction];
                cell = net.Beside(cell, (direction + DIRECTIONS / 2) % DIRECTIONS);
                direction = last;
                places.Add(net.MiddleOf(cell));
            }

            places.Reverse();
            return new Way(places);
        }
    }
}

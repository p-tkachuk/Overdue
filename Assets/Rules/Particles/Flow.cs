namespace Overdue.Particles
{
    /// <summary>How many particles stream out of a generator in its cycle. It never changes.</summary>
    internal sealed class Flow
    {
        private const double SECOND = 1000.0;

        private readonly Rows rows;

        // How many have come by the time of each row.
        private readonly double[] sums;

        /// <param name="rows">How many come a second, as their first number. At least one row.</param>
        public Flow(Rows rows)
        {
            this.rows = rows;
            sums = new double[rows.Count];
            sums[0] = rows.ValueOf(0).X * rows.TimeOf(0) / SECOND;
            for (int row = 1; row < sums.Length; row++)
            {
                sums[row] = sums[row - 1]
                    + Even(rows.ValueOf(row - 1).X, rows.ValueOf(row).X, rows.TimeOf(row) - rows.TimeOf(row - 1));
            }
        }

        /// <summary>How many come between two times of a cycle, with what is not yet a whole one.</summary>
        public double Between(int from, int to) => Until(to) - Until(from);

        /// <summary>Begins to go through the cycle, millisecond by millisecond.</summary>
        public Walk WalkFrom(int time) => new Walk(rows, time);

        // How many come from the beginning of the cycle to a time.
        private double Until(int time)
        {
            int next = rows.After(time);
            float now = rows.At(time).X;
            return next == 0
                ? now * time / SECOND
                : sums[next - 1] + Even(rows.ValueOf(next - 1).X, now, time - rows.TimeOf(next - 1));
        }

        // How many come while the flow goes evenly from the one to the other.
        private static double Even(double from, double to, int milliseconds) =>
            (from + to) / 2.0 * milliseconds / SECOND;

        /// <summary>A way through a cycle.</summary>
        public struct Walk
        {
            private readonly Rows rows;
            private int time;

            // When the next row is, how much comes in the next millisecond, and how much more in each one after it.
            private int end;
            private double amount;
            private double growth;

            public Walk(Rows rows, int time)
            {
                this.rows = rows;
                this.time = time;
                end = time;
                amount = 0.0;
                growth = 0.0;
            }

            /// <summary>How many come in the next millisecond.</summary>
            public double Next()
            {
                if (time == end)
                {
                    FindRows();
                }

                double now = amount;
                amount += growth;
                time++;
                return now;
            }

            // Between two rows it goes evenly, so what comes in a millisecond is as much as in the middle of it.
            private void FindRows()
            {
                int next = rows.After(time);
                bool isBetween = next > 0 && next < rows.Count;
                end = next < rows.Count ? rows.TimeOf(next) : int.MaxValue;
                growth = isBetween
                    ? (rows.ValueOf(next).X - rows.ValueOf(next - 1).X) / SECOND / (end - rows.TimeOf(next - 1)) : 0.0;
                amount = rows.At(time).X / SECOND + growth / 2.0;
            }
        }
    }
}

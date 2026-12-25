using System.Collections.Generic;
using System.Numerics;

namespace Overdue.Particles
{
    /// <summary>
    /// How something changes with time: the rows of one word of a script, in the order of their times. A row has up to
    /// four numbers; those it does not need are 0. It never changes.
    /// </summary>
    internal sealed class Rows
    {
        private const float HALF = 0.5f;

        // One for each row, from its time on, and before them one for what is before the first.
        private readonly Stretch[] stretches;

        /// <param name="times">In milliseconds.</param>
        /// <param name="values">One for each time.</param>
        public Rows(List<int> times, List<Vector4> values)
        {
            Count = times.Count;
            stretches = new Stretch[Count + 1];
            for (int row = 0; row < Count; row++)
            {
                bool changes = row + 1 < Count && times[row + 1] > times[row];
                Vector4 change = changes
                    ? (values[row + 1] - values[row]) / (times[row + 1] - times[row]) : Vector4.Zero;
                stretches[row + 1] = new Stretch(times[row], values[row], change);
            }

            stretches[0] = Count > 0 ? new Stretch(times[0], values[0], Vector4.Zero) : default;
        }

        /// <summary>One that is the same at all times, and as long as nothing.</summary>
        public Rows(Vector4 always)
            : this(new List<int> { 0 }, new List<Vector4> { always })
        {
        }

        public int Count { get; }

        /// <summary>When the last row is; 0 without any.</summary>
        public int End => stretches[Count].Time;

        public int TimeOf(int row) => stretches[row + 1].Time;

        public Vector4 ValueOf(int row) => stretches[row + 1].Value;

        /// <summary>What it is at a time, going evenly from row to row.</summary>
        public Vector4 At(float time)
        {
            int mark = 0;
            ref readonly Stretch stretch = ref Find(time, ref mark);
            return stretch.Value + stretch.Change * (time - stretch.Time);
        }

        /// <summary>The first number alone, for who asks for many times.</summary>
        /// <param name="mark">Kept for the next call, which is quick when its time is near to this one.</param>
        public float FirstAt(float time, ref int mark)
        {
            ref readonly Stretch stretch = ref Find(time, ref mark);
            return stretch.Value.X + stretch.Change.X * (time - stretch.Time);
        }

        /// <summary>The first number as a whole one: what falls stays 1 behind, but is never above its row.</summary>
        public float WholeFirstAt(float time, ref int mark)
        {
            // What is cut off behind the point goes toward 0. So one that rises is rounded, and one that falls is one
            // less far than that.
            ref readonly Stretch stretch = ref Find(time, ref mark);
            return stretch.Value.X + (int)(stretch.Change.X * (time - stretch.Time) + HALF);
        }

        /// <summary>The first three numbers as such whole ones.</summary>
        public Vector3 WholeThreeAt(float time, ref int mark)
        {
            ref readonly Stretch stretch = ref Find(time, ref mark);
            var value = new Vector3(stretch.Value.X, stretch.Value.Y, stretch.Value.Z);
            if (!stretch.Changes)
            {
                return value;
            }

            float passed = time - stretch.Time;
            return value + new Vector3(
                (int)(stretch.Change.X * passed + HALF), (int)(stretch.Change.Y * passed + HALF),
                (int)(stretch.Change.Z * passed + HALF));
        }

        /// <summary>What it is at a time when each row holds until the next.</summary>
        public Vector4 HeldAt(float time, ref int mark) => Find(time, ref mark).Value;

        /// <summary>The first row that is later than a time; the count when there is none.</summary>
        public int After(float time)
        {
            int mark = 0;
            Find(time, ref mark);
            return mark;
        }

        // The stretch that a time is in: the one with the number of the first row that is later.
        private ref readonly Stretch Find(float time, ref int mark)
        {
            Stretch[] all = stretches;
            int found = mark;
            while (found + 1 < all.Length && all[found + 1].Time <= time)
            {
                found++;
            }

            while (found > 0 && all[found].Time > time)
            {
                found--;
            }

            mark = found;
            return ref all[found];
        }

        // From a row to the next.
        private readonly struct Stretch
        {
            public readonly int Time;
            public readonly Vector4 Value;

            /// <summary>In each millisecond.</summary>
            public readonly Vector4 Change;

            public readonly bool Changes;

            public Stretch(int time, Vector4 value, Vector4 change)
            {
                Time = time;
                Value = value;
                Change = change;
                Changes = change != Vector4.Zero;
            }
        }
    }
}

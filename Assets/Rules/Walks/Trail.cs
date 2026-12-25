using System;
using System.Collections.Generic;
using System.Numerics;

namespace Overdue.Walks
{
    /// <summary>
    /// Where somebody has come by since a wall was in his way, to notice that he only goes to and fro. It has a mark
    /// for each piece of his way.
    /// </summary>
    internal sealed class Trail
    {
        // How far each mark is from the one before.
        private const float APART = 32f;

        // Who comes nearer than this to an old mark, and goes in about the same direction as then, comes by it again.
        // The second number is the cosine of 45 degrees. The very last mark does not count: he comes from there.
        private const float NEAR = 40f;
        private const float ALIKE = 0.7f;
        private const int LEAST_AGO = 2;

        // By so many in a row he has to come again at least, so that it is no accident.
        private const int LEAST_AGAIN = 3;

        // Who has walked so far since his last mark, and is still nearer to it than the next one would be, turns on the
        // spot.
        private const float ON_THE_SPOT = 200f;

        // The way of anybody who goes round in circles has fewer.
        private const int MOST = 1000;

        private readonly List<Mark> marks = new List<Mark>();

        // How many of the last marks are where he had been before.
        private int again;

        // Where he was the last time, and how far he has walked since the last mark.
        private Vector3 last;
        private float walked;

        public bool IsEmpty => marks.Count == 0;

        public void Forget()
        {
            marks.Clear();
            again = 0;
            walked = 0f;
        }

        /// <summary>Takes in where he is now.</summary>
        /// <returns>
        /// Whether he is on the same round for the second time, and has gone a half of it once more, or turns on the
        /// spot.
        /// </returns>
        public bool Follow(Vector3 place)
        {
            if (IsEmpty)
            {
                marks.Add(new Mark(place, Vector3.Zero));
                last = place;
                return false;
            }

            walked += Vector3.Distance(last, place);
            last = place;
            Vector3 way = place - marks[marks.Count - 1].Place;
            float length = way.Length();
            if (!(length >= APART))
            {
                return walked >= ON_THE_SPOT;
            }

            walked = 0f;
            var mark = new Mark(place, way / length);
            int ago = FindAgo(mark);
            again = ago > 0 ? again + 1 : 0;
            if (marks.Count == MOST)
            {
                marks.RemoveRange(0, MOST / 2);
            }

            marks.Add(mark);
            return again >= Math.Max(ago / 2, LEAST_AGAIN);
        }

        // How many marks ago he came by there last; 0 for never.
        private int FindAgo(in Mark mark)
        {
            for (int ago = LEAST_AGO; ago <= marks.Count; ago++)
            {
                Mark old = marks[marks.Count - ago];
                if (Vector3.Distance(old.Place, mark.Place) < NEAR && Vector3.Dot(old.Way, mark.Way) > ALIKE)
                {
                    return ago;
                }
            }

            return 0;
        }

        private readonly struct Mark
        {
            public Mark(Vector3 place, Vector3 way)
            {
                Place = place;
                Way = way;
            }

            public Vector3 Place { get; }

            /// <summary>The direction from the mark before, of length 1; nothing for the first one.</summary>
            public Vector3 Way { get; }
        }
    }
}

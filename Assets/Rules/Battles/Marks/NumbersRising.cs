using System;
using System.Collections.Generic;
using System.Numerics;
using Overdue.Levels;
using Overdue.Painting;
using Overdue.Showing;

namespace Overdue.Battles
{
    /// <summary>The numbers and words that rise from somebody, by the time that really passes.</summary>
    internal sealed class NumbersRising
    {
        private const string FONT = "_message";

        // For how many seconds one is there.
        private const float LASTS = 3.5f;

        private const double HALF_TURN = 180.0;

        // Between these one begins, and then it rises so far in a second.
        private const int HIGHEST = 50, LOWEST = 470;
        private const float SPEED = 20f;

        private static readonly IReadOnlyDictionary<RisingKind, Vector3> COLORS = new Dictionary<RisingKind, Vector3>
        {
            [RisingKind.Harm] = new Vector3(1f, 1f, 1f),
            [RisingKind.Help] = new Vector3(0f, 1f, 1f),
            [RisingKind.NrgGiven] = new Vector3(0f, 1f, 0f),
            [RisingKind.NrgTaken] = new Vector3(1f, 0f, 0f),
            [RisingKind.Nothing] = new Vector3(0.6f, 0.6f, 0.6f),
        };

        private readonly IPainter painter;

        // What is seen since the last frame, the oldest first.
        private readonly List<Seen> all = new List<Seen>();

        public NumbersRising(IPainter painter)
        {
            this.painter = painter;
        }

        /// <summary>One frame: they get older, and the oldest go.</summary>
        public void Follow(Battle battle, Eye eye, float seconds)
        {
            all.Clear();
            var view = new NumberView(eye);
            IList<Rising> rising = battle.Rising;
            for (int at = 0; at < rising.Count;)
            {
                Rising one = rising[at];
                one.Age += seconds;
                if (one.Age >= LASTS)
                {
                    rising.RemoveAt(at);
                    continue;
                }

                at++;
                Entity body = one.Over.Body;
                if (body != null && battle.Level.Find(body.Number) == body
                    && view.TryFind(PlaceOver(body), out int x, out int y))
                {
                    int top = Math.Clamp(y, HIGHEST, LOWEST) - (int)(SPEED * one.Age);
                    double alpha = MarkAngles.Sine(HALF_TURN * (LASTS - one.Age) / LASTS);
                    all.Add(new Seen(one.Text, x, top, new Vector4(COLORS[one.Kind], (float)alpha)));
                }
            }
        }

        public void Paint(List<Cutout> to)
        {
            IFont font = painter.Font(FONT);
            if (font == null)
            {
                return;
            }

            int first = to.Count;
            foreach (Seen one in all)
            {
                font.Line(to, one.Text, one.X, one.Y, one.Color);
            }

            Cutout.Free(to, first);
        }

        private static Vector3 PlaceOver(Entity body) =>
            body.Place + new Vector3(0f, 0f, (body.Highest.Z - body.Lowest.Z) / 2f);

        private readonly struct Seen
        {
            public Seen(string text, int x, int y, Vector4 color)
            {
                Text = text;
                X = x;
                Y = y;
                Color = color;
            }

            public string Text { get; }

            public int X { get; }

            public int Y { get; }

            public Vector4 Color { get; }
        }
    }
}

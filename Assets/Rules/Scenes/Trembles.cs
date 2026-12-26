using System.Collections.Generic;
using System.Numerics;
using Overdue.Chance;
using Overdue.Levels;

namespace Overdue.Scenes
{
    /// <summary>Those who shake where they stand: they are drawn a little beside it, each frame elsewhere.</summary>
    internal sealed class Trembles
    {
        private readonly List<Tremble> all = new List<Tremble>();
        private readonly Level level;
        private readonly Dice dice;

        public Trembles(Level level, Dice dice)
        {
            this.level = level;
            this.dice = dice;
        }

        /// <param name="reach">How far he is off at most, along each axis. With nothing he stands still again.</param>
        public void Set(Entity whose, Vector3 reach)
        {
            Tremble tremble = all.Find(one => one.Whose == whose);
            if (reach == Vector3.Zero)
            {
                tremble?.End();
                all.Remove(tremble);
                return;
            }

            if (tremble == null)
            {
                tremble = new Tremble(whose);
                all.Add(tremble);
            }

            tremble.Reach = reach;
        }

        /// <summary>One frame in which the time goes on.</summary>
        public void Show()
        {
            for (int at = all.Count - 1; at >= 0; at--)
            {
                if (level.Has(all[at].Whose))
                {
                    all[at].Go(new Vector3(OneWayOrTheOther(), OneWayOrTheOther(), OneWayOrTheOther()));
                }
                else
                {
                    all.RemoveAt(at);
                }
            }
        }

        // From -1 to 1.
        private float OneWayOrTheOther() => dice.Share() * 2f - 1f;

        private sealed class Tremble
        {
            // Where he is drawn without it, and where he was drawn last.
            private Vector3 still;
            private Vector3 written;

            public Tremble(Entity whose)
            {
                Whose = whose;
                still = written = whose.Look.Offset;
            }

            public Entity Whose { get; }

            public Vector3 Reach { get; set; }

            public void Go(Vector3 share)
            {
                NoteOthers();
                written = still + Reach * share;
                Whose.Look.Offset = written;
            }

            public void End()
            {
                NoteOthers();
                Whose.Look.Offset = still;
            }

            // Somebody else may have moved him meanwhile. Then he shakes there.
            private void NoteOthers()
            {
                if (Whose.Look.Offset != written)
                {
                    still = written = Whose.Look.Offset;
                }
            }
        }
    }
}

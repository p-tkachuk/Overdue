using System;
using System.Numerics;
using Overdue.Showing;

namespace Overdue.Particles
{
    /// <summary>A spray while it runs, and until the last of what flies is gone.</summary>
    internal sealed class Spray
    {
        /// <summary>In how many parts it divides a second.</summary>
        public const double PARTS = 60.0;

        private const int FEW = 16;

        // A part of a second that lacks less than this is full: the lengths of frames are rounded.
        private const double NEARLY = 0.0001;

        private const int SECOND = 1000;

        // As often as that goes, so much is taken off the pause of one that was asked for.
        private const int LONGEST_PAUSE = 256;

        // How far one is pulled up or down in its first second.
        private const float PULL = 60f;

        private readonly DropLauncher launcher;
        private readonly SprayRoom room;
        private readonly int partsToNext;
        private readonly float pull;
        private Drop[] drops = Array.Empty<Drop>();

        // In seconds, since the end of its first frame; less than 0 before that.
        private double now = -1.0;
        private long parts;
        private long nextBatch;

        // By which it is held back.
        private int counted;
        private float bottom = float.NegativeInfinity;

        /// <param name="name">By which it can be ended; null for one that the map has.</param>
        /// <param name="paint">What it is drawn with; null when it is not seen.</param>
        /// <param name="room">That of all sprays of the level.</param>
        public Spray(
            string name, SprayRow row, SpraySource source, PatchPaint paint, DropLauncher launcher, SprayRoom room)
        {
            Name = name;
            Row = row;
            Source = source;
            Paint = paint;
            this.launcher = launcher;
            this.room = room;
            int pause = IsAskedFor ? row.Pause % LONGEST_PAUSE : row.Pause;
            partsToNext = Math.Max(1, (int)Math.Ceiling(pause * PARTS / SECOND));
            nextBatch = IsAskedFor && pause > 0 ? partsToNext : 0;
            pull = row.Has(SprayBits.Sinks) ? -PULL : row.Has(SprayBits.Rises) ? PULL : 0f;
        }

        public string Name { get; }

        public SprayRow Row { get; }

        public SpraySource Source { get; }

        public PatchPaint Paint { get; }

        public bool IsAskedFor => Source.Kind == SprayKind.AskedFor;

        /// <summary>Whether nothing more comes out.</summary>
        public bool HasFinished { get; private set; }

        /// <summary>How many fly.</summary>
        public int Count { get; private set; }

        /// <summary>For how many seconds it has run.</summary>
        public float Age => (float)now;

        public ref readonly Drop this[int index] => ref drops[index];

        public void Finish() => HasFinished = true;

        /// <summary>One frame that has some time.</summary>
        /// <param name="share">How far the time is from the last tick to the next.</param>
        public void Pass(float seconds, float share)
        {
            if (!HasFinished && Row.EndsBelow && Source.Kind == SprayKind.Weather)
            {
                bottom = Source.Bottom;
            }

            if (now < 0.0)
            {
                now = 0.0;
                LetBatch(share);
            }
            else
            {
                now += seconds;
                var full = (long)(now * PARTS + NEARLY);
                while (parts < full)
                {
                    parts++;
                    LetBatch(share);
                }
            }

            LetGo(now);
        }

        /// <summary>How old one is, in seconds.</summary>
        public float AgeOf(in Drop drop) => AgeOf(drop, now);

        /// <summary>How many full sixtieths of a second old one is.</summary>
        public long PartsOf(in Drop drop) => parts - drop.Born;

        public Vector3 PlaceOf(in Drop drop, float age)
        {
            float more = Row.Has(SprayBits.GoesEvenly) ? age : age * age;
            Vector3 place = drop.Start + drop.Aim * more + drop.Push * age;
            place.Z += pull * more * age;
            return place;
        }

        public float AlphaOf(in Drop drop, float age) => MathF.Min(1f, Row.Alpha - drop.Loss * age);

        private static float AgeOf(in Drop drop, double time) => (float)Math.Max(0.0, time - drop.Born / PARTS);

        // Lets the next batch out, if it is time for it and nothing holds it back.
        private void LetBatch(float share)
        {
            if (HasFinished || parts < nextBatch)
            {
                return;
            }

            nextBatch += partsToNext;
            if (Source.Entity.Look.IsHidden)
            {
                return;
            }

            LetGo(parts / PARTS);
            int number = CountBatch();
            for (int index = 0; index < number && room.TryTake(); index++)
            {
                Add(launcher.Launch(Row, Source, index, share));
            }
        }

        // How many come out now.
        private int CountBatch()
        {
            if (Row.IsBurst)
            {
                HasFinished = true;
                return Row.Number * Row.Most;
            }

            // The map's hold back only the last of a batch, and that one sooner.
            int most = IsAskedFor ? Row.Most : Row.Most - 1;
            bool isHeldBack = counted >= most;
            if (!isHeldBack)
            {
                counted++;
            }

            // Nothing takes from the count of one that scatters.
            HasFinished = IsAskedFor && Row.Has(SprayBits.Scatters) && counted >= most;
            return !isHeldBack ? Row.Number : IsAskedFor ? 0 : Row.Number - 1;
        }

        private void Add(Drop drop)
        {
            if (Count == drops.Length)
            {
                Array.Resize(ref drops, Math.Max(FEW, 2 * Count));
            }

            drop.Born = parts;
            drops[Count] = drop;
            Count++;
        }

        // Lets go of all whose end has come by a time.
        private void LetGo(double time)
        {
            int kept = 0;
            for (int index = 0; index < Count; index++)
            {
                if (IsOver(drops[index], AgeOf(drops[index], time)))
                {
                    room.GiveBack();
                    counted = Row.Has(SprayBits.Scatters) ? counted : Math.Max(0, counted - 1);
                    continue;
                }

                if (kept != index)
                {
                    drops[kept] = drops[index];
                }

                kept++;
            }

            Count = kept;
        }

        private bool IsOver(in Drop drop, float age) => (drop.Loss > 0f && AlphaOf(drop, age) <= 0f)
            || (Row.EndsBelow && PlaceOf(drop, age).Z <= bottom);
    }
}

using System;
using System.Collections.Generic;
using Overdue.Chance;
using Overdue.Levels;
using Overdue.Showing;

namespace Overdue.Particles
{
    /// <summary>All sprays of a level.</summary>
    internal sealed class Sprays
    {
        private const string CLASS_KEY = "classname";
        private const string DIGITS_KEY = "message";
        private const string SPEW = "spew";
        private const string WEATHER = "func_particle";

        // So many on one entity can be asked for.
        private const int MOST_ON_ONE = 15;

        private readonly SprayPictures pictures;
        private readonly Paints paints;
        private readonly DropLauncher launcher;
        private readonly Action<string> log;
        private readonly SprayPainter painter = new SprayPainter();
        private readonly List<Spray> running = new List<Spray>();
        private SprayRoom room = new SprayRoom();

        public Sprays(SprayPictures pictures, Paints paints, Dice dice, Action<string> log)
        {
            this.pictures = pictures;
            this.paints = paints;
            this.log = log;
            launcher = new DropLauncher(dice);
        }

        /// <summary>What the map writes of a spray of an entity.</summary>
        /// <returns>Null when it does not spray.</returns>
        public static SprayRow RowOf(Entity entity, out SprayKind kind)
        {
            kind = SprayKind.AskedFor;
            if (entity.Words == null || !entity.Words.TryGetValue(CLASS_KEY, out string name))
            {
                return null;
            }

            bool isSpew = string.Equals(name, SPEW, StringComparison.OrdinalIgnoreCase);
            if (!isSpew && !string.Equals(name, WEATHER, StringComparison.OrdinalIgnoreCase))
            {
                return null;
            }

            kind = isSpew ? SprayKind.Spew : SprayKind.Weather;
            return entity.Words.TryGetValue(DIGITS_KEY, out string digits) ? SprayRow.Read(digits) : null;
        }

        /// <summary>Lets run what the map writes about an entity.</summary>
        public void TakeUp(Entity entity)
        {
            SprayRow row = RowOf(entity, out SprayKind kind);
            if (row != null)
            {
                Run(null, row, new SpraySource(entity, kind));
            }
        }

        /// <summary>An entity sprays because somebody asks for it.</summary>
        public void Start(Entity entity, string name, string digits)
        {
            SprayRow row = SprayRow.Read(digits);
            if (row == null)
            {
                return;
            }

            int count = 0;
            foreach (Spray spray in running)
            {
                count += IsAskedOf(spray, entity) ? 1 : 0;
            }

            if (count >= MOST_ON_ONE)
            {
                log($"Entity {entity.Number} has {count} sprays, and gets no more. One was \"{name}\".");
                return;
            }

            Run(name, row, new SpraySource(entity, SprayKind.AskedFor));
        }

        /// <summary>Ends the first of a name that was asked for, or without a name all.</summary>
        public void End(Entity entity, string name)
        {
            foreach (Spray spray in running)
            {
                if (IsAskedOf(spray, entity)
                    && (name == null || string.Equals(spray.Name, name, StringComparison.OrdinalIgnoreCase)))
                {
                    spray.Finish();
                    if (name != null)
                    {
                        return;
                    }
                }
            }
        }

        /// <summary>One frame that has some time.</summary>
        /// <param name="share">How far the time is from the last tick to the next.</param>
        public void Pass(Level level, float seconds, float share)
        {
            int kept = 0;
            for (int index = 0; index < running.Count; index++)
            {
                Spray spray = running[index];
                Entity entity = spray.Source.Entity;
                if (!spray.HasFinished && level.Find(entity.Number) != entity)
                {
                    spray.Finish();
                }

                spray.Pass(seconds, share);
                if (!spray.HasFinished || spray.Count > 0)
                {
                    running[kept] = spray;
                    kept++;
                }
            }

            running.RemoveRange(kept, running.Count - kept);
        }

        /// <param name="axes">The ways of the one who looks.</param>
        public void Show(in Eye eye, in Axes axes, ICollection<Patch> patches)
        {
            foreach (Spray spray in running)
            {
                painter.Show(spray, eye, axes, patches);
            }
        }

        public void Clear()
        {
            running.Clear();
            room = new SprayRoom();
        }

        private static bool IsAskedOf(Spray spray, Entity entity) =>
            spray.Source.Entity == entity && spray.IsAskedFor && !spray.HasFinished;

        private void Run(string name, SprayRow row, SpraySource source)
        {
            PatchBlend blend = row.Has(SprayBits.Adds) ? PatchBlend.Adds : PatchBlend.Mixes;
            PatchPaint paint = paints.Of(pictures.NameOf(row.Picture), blend, PatchDepth.Before, true);
            running.Add(new Spray(name, row, source, paint, launcher, room));
        }
    }
}

using System.Collections.Generic;
using System.Numerics;
using Overdue.Showing;

namespace Overdue.Particles
{
    /// <summary>Says what is to be seen of the particles of a script.</summary>
    internal static class PlumePainter
    {
        private const float SECOND = 1000f;

        // What a colour or an alpha is in a script when it is all of it.
        private const float FULL = 255f;

        /// <param name="eye">The ways of the one who looks.</param>
        /// <param name="patches">Gets them.</param>
        public static void Show(ScriptRun run, Emitter emitter, in Axes eye, ICollection<Patch> patches)
        {
            for (int index = 0; index < run.Count; index++)
            {
                GeneratorRun generator = run[index];
                if (generator.Paint != null
                    && generator.Generator.Facing.TryStand(emitter.Direction, eye, out Sides sides))
                {
                    Show(generator, emitter, sides, patches);
                }
            }
        }

        // From the youngest to the oldest, and then those that have begun in this frame, from the oldest on.
        private static void Show(GeneratorRun run, Emitter emitter, in Sides sides, ICollection<Patch> patches)
        {
            Swarm swarm = run.Swarm;
            var marks = new Marks();
            for (int index = swarm.FirstNew - 1; index >= 0; index--)
            {
                Show(run, swarm[index], emitter, sides, ref marks, patches);
            }

            for (int index = swarm.FirstNew; index < swarm.Count; index++)
            {
                Show(run, swarm[index], emitter, sides, ref marks, patches);
            }
        }

        private static void Show(
            GeneratorRun run, in Particle particle, Emitter emitter, in Sides sides, ref Marks marks,
            ICollection<Patch> patches)
        {
            if (particle.IsHidden)
            {
                return;
            }

            Generator generator = run.Generator;
            int age = run.Swarm.AgeOf(particle);
            float life = age * particle.Haste;
            float alpha = generator.Alpha.WholeFirstAt(life, ref marks.Alpha);
            if (alpha <= 0f)
            {
                return;
            }

            var color = new Vector4(generator.Color.WholeThreeAt(life, ref marks.Color), alpha);
            float seconds = age / SECOND;
            Vector3 place = particle.Start + generator.Flight.Way(particle.Velocity, seconds);
            if (generator.Follows)
            {
                place += emitter.Place;
            }

            Sides turned = generator.Turns
                ? sides.TurnedWithTheClock(particle.Turn + particle.TurnSpeed * seconds) : sides;
            patches.Add(Square.Make(
                run.Paint, color / FULL, place, turned, generator.Radius.FirstAt(life, ref marks.Radius),
                generator.Part.HeldAt(life, ref marks.Part), emitter.ModelPlace));
        }

        // Which rows the last particle was at. The next one is about as old.
        private struct Marks
        {
            public int Alpha;
            public int Color;
            public int Radius;
            public int Part;
        }
    }
}

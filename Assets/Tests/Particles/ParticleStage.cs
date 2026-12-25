using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using NUnit.Framework;
using Overdue.Chance;
using Overdue.Levels;
using Overdue.Particles;
using Overdue.Showing;
using Overdue.Timing;

namespace Overdue.Tests
{
    /// <summary>
    /// A level in which something smokes and sprays, for the tests: it lets the time pass as the program does, and
    /// tells what is seen. One looks at it from far away along the map's X, with Y on the left and Z above.
    /// </summary>
    internal sealed class ParticleStage
    {
        /// <summary>What a place or a length may be beside what it should be.</summary>
        public const float NEARLY = 0.02f;

        /// <summary>A frame of the screen.</summary>
        public const float SIXTIETH = 1f / 60f;

        private const float SHORT = 0.00001f;

        private readonly int seed;
        private IParticles particles;
        private bool isEntered;

        public ParticleStage(int seed = 1)
        {
            this.seed = seed;
            Level = NewLevel();
            Eye = new Eye(new Vector3(-1000f, 0f, 0f), Vector3.Zero, 90f);
        }

        public Clock Clock { get; } = new Clock();

        public ParticleFiles Files { get; } = new ParticleFiles();

        public ParticlePictures Pictures { get; } = new ParticlePictures();

        public SpottedModels Models { get; } = new SpottedModels();

        public List<string> Log { get; } = new List<string>();

        public Level Level { get; private set; }

        public Eye Eye { get; set; }

        /// <summary>What was seen in the last frame.</summary>
        public List<Patch> Seen { get; } = new List<Patch>();

        /// <summary>The part, whether it has the level or not.</summary>
        public IParticles Part => particles ??= ParticlesUnderTest.Create(
            Files, Pictures, Models, Models, Pictures, Clock, new Dice(seed), Log.Add);

        /// <summary>The part, which has the level.</summary>
        public IParticles Particles
        {
            get
            {
                if (!isEntered)
                {
                    isEntered = true;
                    Part.Enter(Level);
                }

                return Part;
            }
        }

        /// <summary>The only patch that is seen.</summary>
        public Patch Only
        {
            get
            {
                Assert.That(Seen.Count, Is.EqualTo(1), "patches");
                return Seen[0];
            }
        }

        /// <summary>Something in the level.</summary>
        /// <param name="words">Its keys and values in turn.</param>
        public Entity Add(string name, Vector3 place, params string[] words) => Add(name, null, place, words);

        public Entity Add(string name, EntityKind kind, Vector3 place, params string[] words)
        {
            var all = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase) { ["classname"] = name };
            for (int index = 0; index < words.Length; index += 2)
            {
                all[words[index]] = words[index + 1];
            }

            Entity entity = Level.Add(all, kind);
            entity.PutAt(place, Vector3.Zero);
            return entity;
        }

        /// <summary>Something at the middle of the map that a script streams out of.</summary>
        /// <param name="lines">The script's, behind the first.</param>
        public Entity Stream(params string[] lines)
        {
            Files.AddScript("smoke", lines);
            Entity entity = Add("prop_chimney", Vector3.Zero);
            Particles.Start(entity, new Plume("smoke", null, 1));
            return entity;
        }

        /// <summary>Something at the middle of the map that sprays because somebody asked for it.</summary>
        public Entity Spray(SprayDigits digits)
        {
            Entity entity = Add("prop_pipe", Vector3.Zero);
            Particles.Spray(entity, "valve", digits.ToString());
            return entity;
        }

        /// <summary>The next level, still empty. It is entered when it is first needed.</summary>
        public void BeginLevel()
        {
            Level = NewLevel();
            isEntered = false;
        }

        /// <summary>One frame, and what is seen in it.</summary>
        public List<Patch> Frame(float seconds = 0f)
        {
            IParticles part = Particles;
            Clock.Advance(seconds, false, false);
            if (Clock.IsTick)
            {
                Level.Ticks++;
            }

            Seen.Clear();
            part.Frame(Eye, Seen);
            return Seen;
        }

        /// <summary>Lets time pass in frames of the same length, and maybe one shorter one at the end.</summary>
        /// <param name="look">Asked after each frame.</param>
        public List<Patch> Pass(float seconds, float frame = 0.01f, Action look = null)
        {
            for (double left = seconds; left > SHORT; left -= frame)
            {
                Frame((float)Math.Min(left, frame));
                look?.Invoke();
            }

            return Seen;
        }

        /// <summary>Lets frames of a screen pass.</summary>
        public List<Patch> Sixtieths(int count, Action look = null)
        {
            for (int index = 0; index < count; index++)
            {
                Frame(SIXTIETH);
                look?.Invoke();
            }

            return Seen;
        }

        /// <summary>The middle of a patch.</summary>
        public static Vector3 MiddleOf(in Patch patch) => (patch.First.Place + patch.Third.Place) / 2f;

        /// <summary>Half the width of a square patch.</summary>
        public static float SizeOf(in Patch patch) => Vector3.Distance(patch.First.Place, patch.Second.Place) / 2f;

        /// <summary>The way to the right in the picture, 1 long.</summary>
        public static Vector3 RightOf(in Patch patch) =>
            Vector3.Normalize(patch.Second.Place - patch.First.Place);

        /// <summary>The way up in the picture, 1 long.</summary>
        public static Vector3 UpOf(in Patch patch) => Vector3.Normalize(patch.First.Place - patch.Fourth.Place);

        /// <summary>The parts of the picture at the corners, such as "0 0, 1 0, 1 1, 0 1".</summary>
        public static string PartsOf(in Patch patch) => string.Join(
            ", ", new[] { patch.First, patch.Second, patch.Third, patch.Fourth }
                .Select(corner => FormattableString.Invariant($"{corner.Part.X:0.###} {corner.Part.Y:0.###}")));

        public static void AssertNear(Vector3 actual, Vector3 expected, float nearly = NEARLY) =>
            Assert.That(Vector3.Distance(actual, expected), Is.LessThan(nearly), $"{actual} is not {expected}");

        private static Level NewLevel()
        {
            var level = new Level(null);
            level.Add(new Dictionary<string, string> { ["classname"] = "worldspawn" });
            return level;
        }
    }
}

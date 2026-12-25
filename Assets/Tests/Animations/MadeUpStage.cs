using System;
using System.Collections.Generic;
using System.Numerics;
using NUnit.Framework;
using Overdue.Animations;
using Overdue.Levels;
using Overdue.Models;
using Overdue.Settings;
using Overdue.Timing;

namespace Overdue.Tests
{
    /// <summary>
    /// A level with some people in it, for the tests of animations: it lets the time pass as the program does, and
    /// tells what somebody shows. Its people stand on the ground at a height of 0.
    /// </summary>
    internal sealed class MadeUpStage
    {
        /// <summary>The gait of a <see cref="Clerk"/>, in units a second.</summary>
        public const float WALK = 60f;
        public const float RUN = 200f;

        /// <summary>How long it may take to go over from one thing to another when somebody moves.</summary>
        public const float CHANGE = 0.1f;

        public const string CLERK = "models/clerk.mda";

        private const float SHORT = 0.0001f;

        private readonly Clock clock = new Clock();
        private readonly List<(Entity Who, Vector3 Speed, float Turning)> movers = new List<(Entity, Vector3, float)>();
        private IAnimationsRun run;

        /// <summary>How many frames are drawn in a second.</summary>
        public int Rate { get; set; } = 50;

        public Level Level { get; } = new Level(null);

        public MadeUpFloor Floor { get; } = new MadeUpFloor();

        public MadeUpModels Models { get; } = new MadeUpModels();

        public Choices Choices { get; } = new Choices();

        /// <summary>What the clerks can do.</summary>
        public MadeUpSequences ClerksModel { get; } = new MadeUpSequences(
            ("amb_a", 6), ("amb_b", 9), ("walk_a", 12), ("walk_b", 10), ("walk_c", 8), ("run_a", 7), ("turn_l", 5),
            ("turn_r", 5), ("talk_a", 7), ("talk_b", 4), ("wave_a", 1), ("sleep_a", 3));

        public MadeUpStage()
        {
            Level.Space = Floor;
            Models.Add(CLERK, ClerksModel);
        }

        /// <summary>The part and its run, made and asked to enter the level when first needed.</summary>
        public IAnimationsRun Run => run ??= Part.Enter(Level);

        public IAnimations Part => AnimationsUnderTest.Create(Models, Models, new MadeUpNumbers(), clock, Choices);

        public static EntityKind Kind(
            Nature nature, float walkSpeed = WALK, float runSpeed = RUN, string description = "") =>
            new EntityKind(
                "somebody", nature, CLERK, null, new Vector3(-16f, -16f, 0f), new Vector3(16f, 16f, 64f), true, false,
                walkSpeed, runSpeed, 0f, null, description);

        /// <summary>Somebody who can walk and stands on the ground, looking along X.</summary>
        public Entity Clerk(params string[] words) => Add(Kind(Nature.Character), CLERK, words);

        /// <param name="words">What the map writes about him: a key, its word, and so on.</param>
        public Entity Add(EntityKind kind, string model, params string[] words)
        {
            var written = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            for (int index = 0; index < words.Length; index += 2)
            {
                written.Add(words[index], words[index + 1]);
            }

            Entity entity = Level.Add(written, kind);
            entity.Look.Model = model;
            entity.Lowest = kind.Lowest;
            entity.Highest = kind.Highest;
            entity.Stops = Stops.Box;
            return entity;
        }

        /// <summary>A model that somebody else has, and one who has it.</summary>
        public (Entity Who, MadeUpSequences Model) With(EntityKind kind, params (string Name, int Count)[] sequences)
        {
            var model = new MadeUpSequences(sequences);
            string path = $"models/other{Level.Entities.Count}.mda";
            Models.Add(path, model);
            return (Add(kind, path), model);
        }

        /// <summary>Has somebody go at this speed from now on, and turn by so many degrees a second.</summary>
        public void Move(Entity who, Vector3 speed, float turning = 0f)
        {
            movers.RemoveAll(mover => mover.Who == who);
            movers.Add((who, speed, turning));
        }

        /// <summary>Lets time pass.</summary>
        /// <param name="look">Asked after each frame.</param>
        public void Pass(float seconds, Action look = null)
        {
            _ = Run;
            for (double left = seconds; left > SHORT; left -= 1.0 / Rate)
            {
                Frame(1f / Rate);
                look?.Invoke();
            }
        }

        /// <summary>A single frame, of the time given.</summary>
        public void Frame(float seconds, bool isStill = false)
        {
            clock.Advance(seconds, isStill, false);
            if (clock.IsTick)
            {
                Level.Ticks++;
                foreach ((Entity who, Vector3 speed, float turning) in movers)
                {
                    who.MoveTo(
                        who.Place + speed * Clock.TICK, who.Angles + new Vector3(0f, turning * Clock.TICK, 0f));
                }
            }

            Run.Frame();
        }

        /// <summary>The sequence that somebody shows, who shows only one.</summary>
        public string NameOf(Entity who)
        {
            (string name, string next) = NamesOf(who);
            Assert.That(next, Is.EqualTo(name), "what he shows and what comes next");
            return name;
        }

        public (string Name, string Next) NamesOf(Entity who)
        {
            MadeUpSequences model = ModelOf(who);
            return (model.NameAt(who.Look.Moment.Frame), model.NameAt(who.Look.Moment.Next));
        }

        /// <summary>
        /// How far he is in the sequence that he shows, in frames: 0 for its first, 2.5 between the third and the
        /// fourth, and more than the last one's number while that goes over into the first.
        /// </summary>
        public float PlaceIn(Entity who)
        {
            Sequence sequence = ModelOf(who)[NameOf(who)];
            Moment moment = who.Look.Moment;
            int steps = (moment.Next - moment.Frame + sequence.Count) % sequence.Count;
            Assert.That(steps, Is.LessThanOrEqualTo(1), "from one frame to the next");
            return (moment.Frame - sequence.First + steps * moment.Share) % sequence.Count;
        }

        /// <summary>Whether he shows this one frame of his model, and nothing of another one.</summary>
        public bool ShowsJust(Entity who, int frame)
        {
            const float NEAR = 0.01f;
            Moment moment = who.Look.Moment;
            return (moment.Frame == frame || moment.Share >= 1f - NEAR)
                && (moment.Next == frame || moment.Share <= NEAR);
        }

        private MadeUpSequences ModelOf(Entity who) => (MadeUpSequences)Models.Get(Models.Name(who.Look.Model).Path);
    }
}

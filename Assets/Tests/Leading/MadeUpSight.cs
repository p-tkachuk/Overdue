using System;
using System.Collections.Generic;
using System.Numerics;
using NUnit.Framework;
using Overdue.Holding;
using Overdue.Leading;
using Overdue.Levels;
using Overdue.Maps;
using Overdue.Showing;
using Overdue.Timing;

namespace Overdue.Tests
{
    /// <summary>
    /// A leader in the middle of a level of a few solids, seen from 60 units behind him and as high, along X. He is
    /// number 0, and what a test puts there is counted on from him. Such things are 20 units wide and stand on the
    /// ground.
    /// </summary>
    internal sealed class MadeUpSight
    {
        /// <summary>How far the view is behind him.</summary>
        public const float BEHIND = 60f;

        private readonly MapToPointIn map;

        public MadeUpSight(params Solid[] solids)
        {
            map = new MapToPointIn(solids);
            Level = new Level(map);
            Level.Leader = Add(Vector3.Zero, "character_somebody", Nature.Member);
            Level.Leader.Take(Driver.Keys);
            Movers.Said = Requests.Said;
            Look(new Vector3(-BEHIND, 0f, 60f), Vector3.Zero);
        }

        public Level Level { get; }

        public Entity Leader => Level.Leader;

        public Clock Clock { get; } = new Clock();

        public Holds Holds { get; } = new Holds();

        public Views Views { get; } = new Views();

        /// <summary>It lies in the middle of the picture at first.</summary>
        public Pointer Pointer { get; } = new Pointer { Place = new Vector2(320f, 240f) };

        public FloatingPointer Floating { get; } = new FloatingPointer();

        public KeysWithAClick Keys { get; } = new KeysWithAClick();

        public VariablesForPointing Settings { get; } = new VariablesForPointing();

        public LinesForPointing Console { get; } = new LinesForPointing();

        public NotedRequests Requests { get; } = new NotedRequests();

        public NotedUses Movers { get; } = new NotedUses();

        /// <summary>Whether all that the mouse does turns the view.</summary>
        public bool IsTurning { get; set; }

        /// <summary>Whether the time stands still.</summary>
        public bool IsStill { get; set; }

        /// <summary>Null before the level is entered.</summary>
        public ILeaderAheadRun Run { get; private set; }

        /// <summary>All that was asked of others, in its order.</summary>
        public List<string> Said => Requests.Said;

        /// <param name="words">Keys and what the map writes for them.</param>
        public Entity Add(Vector3 place, string kind, Nature nature, params string[] words)
        {
            var written = new Dictionary<string, string>();
            for (int word = 0; word < words.Length; word += 2)
            {
                written.Add(words[word], words[word + 1]);
            }

            Entity entity = Level.Add(written, new EntityKind(kind, nature));
            entity.PutAt(place, Vector3.Zero);
            entity.Lowest = new Vector3(-10f, -10f, 0f);
            entity.Highest = new Vector3(10f, 10f, 70f);
            entity.Stops = Stops.Box;
            return entity;
        }

        /// <summary>Somebody who has something to say, so far before the leader.</summary>
        public Entity AddSpeaker(float ahead, string entry = "100:1") =>
            Add(new Vector3(ahead, 0f, 0f), "character_other", Nature.Character, "sequence", entry);

        public Entity AddBody(Vector3 place, Solid solid, params string[] words)
        {
            Entity entity = Add(place, "door", Nature.Thing, words);
            entity.Kind = null;
            entity.Look.Body = map.Add(solid);
            entity.Lowest = SolidsToPointAt.LowestOf(solid) - Vector3.One;
            entity.Highest = SolidsToPointAt.HighestOf(solid) + Vector3.One;
            entity.Stops = Stops.Body;
            return entity;
        }

        /// <summary>He is seen from here.</summary>
        public void Look(Vector3 place, Vector3 angles, float fieldOfView = 90f) =>
            Views[Holder.Walking] = new Eye(place, angles, fieldOfView);

        /// <summary>Enters the level. Without it the first frame does.</summary>
        public MadeUpSight Enter()
        {
            if (Run == null)
            {
                Level.Space = AheadUnderTest.Space().Enter(Level);
                Run = AheadUnderTest.Create(
                    Clock, Holds, Views, Pointer, Floating, Keys, Settings, Console, Requests).Enter(Level, Movers);
                Clock.Advance(1f / 60f, isStill: false, isBattleStill: false);
            }

            return this;
        }

        public MadeUpSight Frame()
        {
            Enter();
            Clock.Advance(1f / 60f, IsStill, isBattleStill: false);
            Run.Frame(IsTurning);
            Keys.IsClicked = false;
            return this;
        }

        public MadeUpSight Go(int frames)
        {
            for (int frame = 0; frame < frames; frame++)
            {
                Frame();
            }

            return this;
        }

        /// <summary>One frame in which the mouse is clicked.</summary>
        public MadeUpSight Click()
        {
            Keys.IsClicked = true;
            return Frame();
        }

        /// <summary>One frame in which the pointer goes so far to the right, or to the left.</summary>
        public MadeUpSight Slide(float right)
        {
            Pointer.Place += new Vector2(right, 0f);
            return Frame();
        }

        /// <summary>The line that the key for choosing runs.</summary>
        public MadeUpSight ChooseAhead()
        {
            Assert.That(Enter().Console.Run("selectforward"), "The line is there.");
            return this;
        }
    }
}

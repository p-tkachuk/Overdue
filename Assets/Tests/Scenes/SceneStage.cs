using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using NUnit.Framework;
using Overdue.Holding;
using Overdue.Levels;
using Overdue.Maps;
using Overdue.Scenes;
using Overdue.Settings;
using Overdue.Showing;
using Overdue.Timing;

namespace Overdue.Tests
{
    /// <summary>
    /// A level with a floor at height 0 and the leader in it, in which scripts play. A frame is a tick long unless a
    /// test says otherwise, and does what Play does in one: first a tick, if one is due, and then the frame.
    /// </summary>
    internal sealed class SceneStage
    {
        public const string LEADER = "character_first";

        /// <summary>How high over a floor somebody stands on it, at most.</summary>
        public const float OVER = 0.1f;

        public const float FIELD = 90f;

        public static readonly Vector3 LOWEST = new Vector3(-16f, -16f, 0f);
        public static readonly Vector3 HIGHEST = new Vector3(16f, 16f, 64f);

        /// <summary>Where the player looks from before anything plays, and after <c>Zip</c>.</summary>
        public static readonly Eye ATFIRST = new Eye(new Vector3(-100f, 20f, 72f), new Vector3(10f, 30f, 0f), FIELD);
        public static readonly Eye BEHIND = new Eye(new Vector3(-300f, 0f, 80f), new Vector3(0f, 0f, 0f), FIELD);

        private readonly SceneMap map = new SceneMap();

        /// <param name="ambient">Ambient scripts that play already as the level is entered.</param>
        public SceneStage(params string[] ambient)
        {
            map.Build(MadeUpSolids.Floor(0f));
            Level = NewLevel();
            ambient.ToList().ForEach(Level.AmbientScenes.Add);
            Leader = Add(null, LEADER, new Vector3(500f, 0f, 0f), 90f);
            Level.Leader = Leader;
            Console = new SceneTable(Said);
            Requests = new SceneRequests(Said);
            Movers = new SceneMovers(Said);
            View = new SceneView(Said, Views);
            Views[Holder.Walking] = ATFIRST;
            var makers = new SceneMakers();
            Scenes = ScenesUnderTest.Create(
                Files, makers, makers, Clock, Holds, Views, Lens, Requests, Console, Dialogs, Kit.Parts, Log.Add,
                Choices);
        }

        public Level Level { get; private set; }

        public Entity Leader { get; private set; }

        public Choices Choices { get; } = new Choices();

        public SceneFiles Files { get; } = new SceneFiles();

        public Clock Clock { get; } = new Clock();

        public Holds Holds { get; } = new Holds();

        public Views Views { get; } = new Views();

        public SceneLens Lens { get; } = new SceneLens();

        /// <summary>All that was asked of other parts, in its order.</summary>
        public List<string> Said { get; } = new List<string>();

        public List<string> Log { get; } = new List<string>();

        public SceneTable Console { get; }

        public SceneTable Dialogs { get; } = new SceneTable(new List<string>());

        public SceneRequests Requests { get; }

        public SceneMovers Movers { get; }

        public SceneView View { get; }

        /// <summary>The parts that one hears with, and what else is made up for what is seen for a moment.</summary>
        public EffectKit Kit { get; } = new EffectKit();

        /// <summary>What the last frame showed.</summary>
        public Shown Shown { get; } = new Shown();

        public IScenes Scenes { get; }

        /// <summary>What a scene shows now.</summary>
        public Eye Eye => Views[Holder.Scene];

        public Things Held => new[] { Things.Keys, Things.Pointer, Things.Leader, Things.View, Things.Time }
            .Where(thing => Holds.Of(thing) == Holder.Scene).Aggregate(Things.None, (all, thing) => all | thing);

        /// <summary>Takes up the level. The scripts of a test are there by then.</summary>
        public SceneStage Enter()
        {
            Scenes.Enter(Level, Movers, View);
            return this;
        }

        public SceneStage Write(string name, ScriptText script)
        {
            Files.All[$"scripts/{name}.s"] = script.ToBytes();
            return this;
        }

        /// <summary>Somebody of a class, by whose <paramref name="entry"/> a script finds him.</summary>
        public Entity Add(string entry, string name, Vector3 place, float yaw = 0f)
        {
            var words = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase) { ["classname"] = name };
            if (entry != null)
            {
                words["sequence"] = entry;
            }

            return Add(words, place, yaw);
        }

        /// <summary>Somebody with all the words that the map has for him.</summary>
        public Entity Add(Dictionary<string, string> words, Vector3 place, float yaw = 0f)
        {
            string name = words["classname"];
            Entity entity = Level.Add(words, new EntityKind(name, Nature.Character, $"models/{name}.mda"));
            entity.PutAt(place, new Vector3(0f, yaw, 0f));
            entity.Lowest = LOWEST;
            entity.Highest = HIGHEST;
            entity.Stops = Stops.Box;
            entity.Look.Model = entity.Kind.Model;
            return entity;
        }

        /// <summary>A block of the map that is an entity, such as a door.</summary>
        public Entity AddBody(string name, Vector3 lowest, Vector3 highest, params (string Key, string Value)[] words)
        {
            var all = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase) { ["classname"] = name };
            words.ToList().ForEach(word => all[word.Key] = word.Value);
            Entity entity = Level.Add(all);
            entity.Look.Body = map.Add(MadeUpSolids.Block(lowest, highest));
            entity.Lowest = lowest;
            entity.Highest = highest;
            entity.Stops = Stops.Body;
            Level.Space = ScenesUnderTest.Space().Enter(Level);
            return entity;
        }

        public void Build(Vector3 lowest, Vector3 highest, Matter matter = Matter.Solid)
        {
            map.Build(MadeUpSolids.Block(lowest, highest, matter));
            Level.Space = ScenesUnderTest.Space().Enter(Level);
        }

        /// <summary>Begins a scene without a way back at its end.</summary>
        public IScene Play(string name, Action then = null) => Scenes.Play(new SceneOrder(name) { Then = then });

        public IScene PlayBeside(string name) => Scenes.Play(new SceneOrder(name) { IsAmbient = true });

        public void Tick(int count = 1)
        {
            for (int tick = 0; tick < count; tick++)
            {
                Frame(Clock.TICK);
            }
        }

        public void Frame(float seconds)
        {
            Clock.Advance(seconds, false, false);
            if (Clock.IsTick)
            {
                Level.Ticks++;
                Scenes.Tick();
            }

            Scenes.Frame();
            Shown.Eye = Views[Holds.Of(Things.View)];
            Shown.Patches.Clear();
            Scenes.Show(Shown);
        }

        /// <summary>What was said, and none of it any more.</summary>
        public string Hear()
        {
            string said = string.Join("; ", Said);
            Said.Clear();
            return said;
        }

        /// <summary>Another level, with the same map and leader, as after a change of the level.</summary>
        public void Change()
        {
            Scenes.Leave();
            Holds.Clear();
            Level = NewLevel();
            Leader = Add(null, LEADER, new Vector3(500f, 0f, 0f), 90f);
            Level.Leader = Leader;
            Enter();
        }

        public static void AreNear(Vector3 actual, Vector3 expected, float most = 0.1f) =>
            Assert.That(Vector3.Distance(actual, expected), Is.LessThan(most), $"{actual} is not near {expected}");

        public static void AreNear(Eye actual, Eye expected)
        {
            AreNear(actual.Place, expected.Place);
            AreNear(actual.Angles, expected.Angles, 0.5f);
            Assert.That(actual.FieldOfView, Is.EqualTo(expected.FieldOfView).Within(0.1f));
        }

        private Level NewLevel()
        {
            var level = new Level(map);
            level.Space = ScenesUnderTest.Space().Enter(level);
            return level;
        }
    }
}

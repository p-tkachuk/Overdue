using System;
using System.Collections.Generic;
using System.Numerics;
using Overdue.Dialogs;
using Overdue.Holding;
using Overdue.Levels;
using Overdue.Talks;

namespace Overdue.Tests
{
    /// <summary>
    /// A level with the world, number 0, and the leader, number 1, who stands at the middle and faces along X. Nobody
    /// in it walks: the tests write into the records what somebody has to do.
    /// </summary>
    internal sealed class TalkStage
    {
        /// <summary>So much yaw more or less is the same.</summary>
        public const float DEGREE = 1f;

        /// <summary>3 seconds.</summary>
        public const long WATCH = 30;

        /// <summary>Enough for any turn.</summary>
        public const int TURN = 9;

        private const string TALK_STOP = "AI_TalkStop ";

        private readonly ITalks talks;
        private ITalksRun run;

        public TalkStage()
        {
            talks = TalksUnderTest.Create(Holds, Dialogs);
            Level = MakeLevel();
            Enter();
        }

        public Holds Holds { get; } = new Holds();

        public TalkTable Dialogs { get; } = new TalkTable();

        public TalkChoice Choice { get; } = new TalkChoice();

        public Level Level { get; private set; }

        public Entity Hero => Level.Leader;

        /// <summary>Whether a talk has the leader.</summary>
        public bool IsHeroHeld => Holds.Of(Things.Leader) == Holder.Talk;

        public static Level MakeLevel()
        {
            var level = new Level(null) { Ticks = 100 };
            level.Add(0, new Dictionary<string, string> { ["classname"] = "worldspawn", ["sequence"] = "1:1" });
            level.Leader = level.Add(
                1, new Dictionary<string, string> { ["classname"] = "character_hero", ["sequence"] = "7:1" },
                new EntityKind("character_hero", Nature.Member));
            level.Leader.PutAt(Vector3.Zero, Vector3.Zero);
            level.Leader.Take(Driver.Keys);
            return level;
        }

        public void Enter() => run = talks.Enter(Level, new TalkWalks(), Choice);

        public void Enter(Level level)
        {
            Level = level;
            Enter();
        }

        public void Leave() => talks.Leave();

        /// <summary>A character whose "targetname" is his name, 100 units from the leader along Y.</summary>
        /// <param name="more">Further words, each key before its value.</param>
        public Entity Add(string name, float yaw = 0f, params string[] more) =>
            Add(name, new Vector3(0f, 100f, 0f), yaw, Nature.Character, more);

        public Entity Add(string name, Vector3 place, float yaw, Nature nature, params string[] more)
        {
            var words = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                ["classname"] = "npc", ["targetname"] = name,
            };
            for (int index = 0; index < more.Length; index += 2)
            {
                words[more[index]] = more[index + 1];
            }

            Entity made = Level.Add(words, new EntityKind(words["classname"], nature));
            made.PutAt(place, new Vector3(0f, yaw, 0f));
            return made;
        }

        /// <summary>A window opens in which both are to turn, if nothing else is said.</summary>
        public void Begin(
            string speaker, string listener, bool speakerTurns = true, bool listenerTurns = true, string plays = "",
            string listenerPlays = "") =>
            talks.Begin(120100, new WindowTalk
            {
                Speaker = speaker, Listener = listener, SpeakerTurns = speakerTurns, ListenerTurns = listenerTurns,
                SpeakerAnimation = plays, ListenerAnimation = listenerPlays,
            });

        public void End(string speaker, string listener) =>
            talks.End(120100, new WindowTalk { Speaker = speaker, Listener = listener });

        /// <summary>The window asks for a view and gives it back.</summary>
        public void Look()
        {
            var view = new WindowView { From = "guard", Yaw = 30 };
            talks.Look(120100, null, view);
            talks.LookBack(120100, view);
        }

        /// <summary>Runs AI_TalkStop with a name.</summary>
        public void Stop(string name) => Dialogs.Run(new TalkCall(TALK_STOP + name));

        public void Tick(int count = 1)
        {
            for (int tick = 0; tick < count; tick++)
            {
                Level.Ticks++;
                run.Tick();
            }
        }
    }
}

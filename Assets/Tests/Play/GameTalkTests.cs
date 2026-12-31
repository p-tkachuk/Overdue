using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Numerics;
using System.Threading;
using NUnit.Framework;
using Overdue.Collision;
using Overdue.Holding;
using Overdue.Levels;
using Overdue.Play;
using Overdue.Showing;
using Overdue.Stories;

namespace Overdue.Tests
{
    /// <summary>
    /// Talks in the whole game: the player chooses somebody, a window opens between the two, they turn to each other,
    /// and when it is closed the leader is free and the other one looks after him.
    /// </summary>
    public sealed class GameTalkTests
    {
        private const float FRAME = 0.05f;
        private const int SHEET = 256;

        private static readonly Vector2 INSIDE = new Vector2(320f, 80f);

        private Parts parts;
        private Game game;
        private Entity clerk;

        [SetUp]
        public void MakeGame()
        {
            var files = new MadeUpFiles();
            files.All["gameflow/room.ape"] = new DialogFile()
                .Window(
                    "1:5", Record.Talk(string.Empty, string.Empty, "_click_", "PlayerChar0", 1, 1),
                    Record.View(string.Empty, string.Empty, string.Empty))
                .Switch("1:1", Command.Set("begun", 1))
                .Switch("1:2", Command.Goto("1:5"))
                .Bytes();
            files.All["graphics/fonts/prochars.pcx"] =
                MadeUpPictures.Pcx(SHEET, SHEET, new byte[SHEET * SHEET], new byte[768]);
            parts = MadeUpParts.Of(files, _ => { });
            parts.Keys.Bind("MOUSE1", "+lmb");
            game = new Game(parts, null);
            game.Begin(new Story());
            Enter();
            Pass(0.3f);
        }

        [TearDown]
        public void LetGo() => parts.Dispose();

        [Test]
        public void TheTwoTurnToEachOtherWhileTheWindowIsOpenAndAreFreeAfterwards()
        {
            Click(clerk.Place + new Vector3(0f, 0f, 50f));
            Pass(1.5f);

            Assert.That(clerk.Talk.IsTalking);
            Assert.That(clerk.Talk.With, Is.SameAs(game.Level.Leader));
            Assert.That(clerk.Driver, Is.EqualTo(Driver.Talk));
            Assert.That(clerk.Angles.Y, Is.EqualTo(YawFrom(clerk, game.Level.Leader)).Within(1f));
            Assert.That(game.Level.Leader.Angles.Y, Is.EqualTo(YawFrom(game.Level.Leader, clerk)).Within(1f));
            Assert.That(game.Holds.Of(Things.Leader), Is.EqualTo(Holder.Talk));

            game.Frame(new FrameInput(FRAME, pointerPlace: INSIDE, mouseButtons: 1));
            game.Frame(new FrameInput(FRAME, pointerPlace: INSIDE));

            Assert.That(game.Holds.Of(Things.Leader), Is.EqualTo(Holder.Walking));
            Assert.That(game.Level.Leader.Talk, Is.Null);
            Assert.That(clerk.Talk.IsTalking, Is.False);
            Assert.That(clerk.Talk.WatchesUntil, Is.Positive);

            Pass(6f);
            Assert.That(clerk.Talk, Is.Null);
            Assert.That(clerk.Angles.Y, Is.EqualTo(clerk.HomeYaw).Within(1f));
        }

        [Test]
        public void TheTalkIsSeenFromBehindTheOneWhoListensUntilTheLeaderWalksOn()
        {
            Eye before = game.Shown.Eye;
            Click(clerk.Place + new Vector3(0f, 0f, 50f));
            Pass(0.2f);
            Assert.That(game.Holds.Of(Things.View), Is.EqualTo(Holder.Talk));
            Assert.That(Vector3.Distance(game.Shown.Eye.Place, before.Place), Is.LessThan(60f), "It glides there.");

            Pass(8f);
            Eye there = game.Shown.Eye;
            Vector3 way = clerk.Place - there.Place;
            Assert.That(Vector3.Distance(there.Place, before.Place), Is.GreaterThan(20f));
            Assert.That(MathF.Atan2(way.Y, way.X) * 180f / MathF.PI, Is.EqualTo(there.Angles.Y).Within(2f));

            game.Frame(new FrameInput(FRAME, pointerPlace: INSIDE, mouseButtons: 1));
            game.Frame(new FrameInput(FRAME, pointerPlace: INSIDE));
            Pass(1f);
            Assert.That(game.Holds.Of(Things.View), Is.EqualTo(Holder.Talk), "The window has not asked to give it back.");

            parts.Keys.Bind("w", "+forward");
            game.Frame(new FrameInput(FRAME, new[] { new KeyChange("w", true) }));
            Pass(1f);
            Assert.That(game.Holds.Of(Things.View), Is.EqualTo(Holder.Walking));
        }

        [TestCase("+back", 1)]
        [TestCase("+moveleft", 1)]
        [TestCase("+moveright", 1)]
        [TestCase("+back", 2)]
        [TestCase("+moveleft", 2)]
        [TestCase("+moveright", 2)]
        public void AfterTalksWhicheverKeyIsHeldLeadsHimAway(string button, int talks)
        {
            for (int talk = 0; talk < talks; talk++)
            {
                Click(clerk.Place + new Vector3(0f, 0f, 50f));
                Pass(0.5f);
                Assert.That(game.Holds.Of(Things.Leader), Is.EqualTo(Holder.Talk));
                game.Frame(new FrameInput(FRAME, pointerPlace: INSIDE, mouseButtons: 1));
                game.Frame(new FrameInput(FRAME, pointerPlace: INSIDE));
                Assert.That(game.Holds.Of(Things.Leader), Is.EqualTo(Holder.Walking));
            }

            const int FRAMES_A_SECOND = 144;
            const string KEY = "x";
            Entity leader = game.Level.Leader;
            Vector3 from = leader.Place;
            parts.Keys.Bind(KEY, button);
            game.Frame(new FrameInput(1f / FRAMES_A_SECOND, new[] { new KeyChange(KEY, true) }));
            for (int frame = 0; frame < FRAMES_A_SECOND; frame++)
            {
                game.Frame(new FrameInput(1f / FRAMES_A_SECOND));
            }

            Assert.That(Vector3.Distance(leader.Place, from), Is.GreaterThan(150f));
            Assert.That(game.Holds.Of(Things.View), Is.EqualTo(Holder.Walking));
        }

        [Test]
        public void WhoLeavesTheLevelInATalkIsFreeInTheNextOne()
        {
            Click(clerk.Place + new Vector3(0f, 0f, 50f));
            Pass(0.5f);
            Assert.That(clerk.Talk.IsTalking);

            Enter();
            Pass(0.5f);

            Assert.That(game.Holds.Of(Things.Leader), Is.EqualTo(Holder.Walking));
            Assert.That(game.Holds.Of(Things.View), Is.EqualTo(Holder.Walking));
            Assert.That(clerk.Talk, Is.Null);
        }

        private static float YawFrom(Entity who, Entity to)
        {
            Vector3 way = to.Place - who.Place;
            float yaw = MathF.Atan2(way.Y, way.X) * 180f / MathF.PI;
            return yaw < 0f ? yaw + 360f : yaw;
        }

        // Points at a place in the level, and presses the button for a frame.
        private void Click(Vector3 at)
        {
            Vector2 place = SeenPlace.Of(game.Shown.Eye, at);
            game.Frame(new FrameInput(FRAME, pointerPlace: place));
            game.Frame(new FrameInput(FRAME, new[] { new KeyChange("MOUSE1", true) }, place));
            game.Frame(new FrameInput(FRAME, new[] { new KeyChange("MOUSE1", false) }, place));
        }

        private void Pass(float seconds)
        {
            for (float passed = 0f; passed < seconds - FRAME / 2f; passed += FRAME)
            {
                game.Frame(new FrameInput(FRAME));
            }
        }

        private void Enter()
        {
            game.Enter(() =>
            {
                var level = new Level(new EmptyMap("room", MadeUpSolids.Floor(0f)));
                level.Add(0, new Dictionary<string, string> { ["classname"] = "worldspawn", ["sequence"] = "1:1" });
                level.Leader = Add(level, "hero", Nature.Member, Vector3.Zero);
                clerk = Add(level, "clerk", Nature.Character, new Vector3(100f, 60f, 0f), "sequence", "1:2");
                level.Space = new Spaces().Enter(level);
                return level;
            });
            Stopwatch waited = Stopwatch.StartNew();
            while (game.IsLoading)
            {
                Assert.That(waited.Elapsed, Is.LessThan(TimeSpan.FromSeconds(10)));
                game.Frame(new FrameInput(0f));
                Thread.Sleep(1);
            }
        }

        private static Entity Add(Level level, string name, Nature nature, Vector3 place, params string[] word)
        {
            var words = new Dictionary<string, string> { ["classname"] = name };
            if (word.Length == 2)
            {
                words[word[0]] = word[1];
            }

            var lowest = new Vector3(-16f, -16f, 0f);
            var highest = new Vector3(16f, 16f, 72f);
            Entity one = level.Add(
                words, new EntityKind(name, nature, lowest: lowest, highest: highest, isSolid: true, speed: 8f));
            one.PutAt(place + new Vector3(0f, 0f, 1f / 32f), Vector3.Zero);
            one.Lowest = lowest;
            one.Highest = highest;
            one.Stops = Stops.Box;
            return one;
        }
    }
}

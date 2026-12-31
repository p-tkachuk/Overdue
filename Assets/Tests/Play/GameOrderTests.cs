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
using Overdue.Stories;

namespace Overdue.Tests
{
    /// <summary>
    /// The orders of the dialogs in the whole game: somebody does what he is told, and the dialog goes on.
    /// </summary>
    public sealed class GameOrderTests
    {
        private const float FRAME = 0.05f;
        private static readonly Vector3 GATE = new Vector3(300f, 100f, 0f);

        private Parts parts;
        private Game game;
        private Entity clerk;
        private Entity boat;

        private Variables Variables => game.Story.Variables;

        [SetUp]
        public void MakeGame()
        {
            var files = new MadeUpFiles();
            files.All["gameflow/room.ape"] = new DialogFile()
                .Switch(
                    "1:1", Command.Line("AI_GrabEntity PlayerChar0 hero"), Command.Line("AI_GrabEntity clerk clerk"),
                    Command.Line("AI_SetCompletionCallback clerk 1:2"), Command.Line("AI_SeekAndFace clerk gate"))
                .Switch(
                    "1:2", Command.Set("arrived", 1), Command.Line("AI_ReleaseEntity hero"),
                    Command.Line("AI_ReleaseEntity clerk"))
                .Window("1:3", Record.First("1:4"))
                .Switch(
                    "1:4", Command.Line("AI_GrabEntity PlayerChar0 hero"),
                    Command.Line("AI_SetCompletionCallback hero 1:5"),
                    Command.Line("AI_WaitAndFace hero -1 gate"))
                .Switch("1:5", Command.Set("waited", 1))
                .Switch("1:6", Command.Close("1:3"))
                .Window("1:7", Record.First("0:0"))
                .Bytes();
            parts = MadeUpParts.Of(files, _ => { });
            game = new Game(parts, null);
            game.Begin(new Story());
        }

        [TearDown]
        public void LetGo() => parts.Dispose();

        [Test]
        public void SomebodyGoesWhereADialogSendsHimAndItGoesOnWhenHeIsThere()
        {
            Enter();
            Pass(0.5f);
            Assert.That(clerk.Driver, Is.EqualTo(Driver.Walk));
            Assert.That(clerk.Place.X, Is.GreaterThan(10f).And.LessThan(290f));
            Assert.That(game.Holds.Of(Things.Leader), Is.EqualTo(Holder.Talk));
            Assert.That(Variables.Number("arrived"), Is.Zero);

            Pass(10f);
            Assert.That(Variables.Number("arrived"), Is.EqualTo(1));
            Assert.That(new Vector2(clerk.Place.X, clerk.Place.Y), Is.EqualTo(new Vector2(GATE.X, GATE.Y)));
            Assert.That(clerk.Angles.Y, Is.EqualTo(90f));
            Assert.That(game.Holds.Of(Things.Leader), Is.EqualTo(Holder.Walking));
        }

        [Test]
        public void AGrabAfterTheWindowDoesNotTakeALeaderWhomItHasLeftKept()
        {
            Enter();
            Pass(12f);
            parts.Console.Add("invoke 1:3");
            Pass(1f);
            parts.Console.Add("invoke 1:6");
            Pass(0.5f);
            parts.Console.Add("invoke 1:4");
            Pass(0.5f);
            Assert.That(game.Level.Leader.Walk.IsKept, Is.True);
            Assert.That(game.Holds.Of(Things.Leader), Is.EqualTo(Holder.Walking));
        }

        [Test]
        public void ALeaderWhomAWindowLeavesWaitingWalksAsSoonAsItIsClosed()
        {
            Enter();
            Pass(12f);
            parts.Keys.Bind("w", "+forward");
            parts.Console.Add("invoke 1:3");
            Pass(1f);
            Entity leader = game.Level.Leader;
            Vector3 stood = leader.Place;
            game.Frame(new FrameInput(FRAME, new[] { new KeyChange("w", true) }));
            Pass(0.5f);
            Assert.That(leader.Place, Is.EqualTo(stood), "The window has him.");

            parts.Console.Add("invoke 1:6");
            Pass(0.5f);
            Assert.That(Vector3.Distance(leader.Place, stood), Is.GreaterThan(50f));
            Assert.That(Variables.Number("waited"), Is.Zero);
            Pass(6f);
            Assert.That(Variables.Number("waited"), Is.Zero, "The player has him, so his wait rests.");

            parts.Console.Add("invoke 1:7");
            Pass(0.5f);
            Assert.That(Variables.Number("waited"), Is.EqualTo(1), "The next window has him, and the wait is over.");
        }

        /// <summary>
        /// As a boat that the player steers. The last place before a tick is the one that counts, and with 144 frames a
        /// second 14 or 15 of them lie between two ticks. So its speed differs by that one frame from tick to tick, and
        /// by no more.
        /// </summary>
        [TestCase(60, 0.002f)]
        [TestCase(144, 1f / 14f)]
        public void WhatADialogMovesInEveryFrameIsDrawnGoingEvenly(int rate, float uneven)
        {
            const float SPEED = 250f;
            const float TURNING = 200f;
            const float SECONDS = 3f;
            const float CIRCLE = 360f;
            float step = SPEED / rate;
            float turn = TURNING / rate;
            Enter();

            Vector3 drawn = default;
            float drawnYaw = 0f;
            int ticks = 0;
            for (int frame = 0; frame < SECONDS * rate; frame++)
            {
                game.Frame(new FrameInput(1f / rate));
                ticks += game.Clock.IsTick ? 1 : 0;
                Run(FormattableString.Invariant($"AI_SetXYZ {boat.Number} {frame * step} 0 0"));
                Run(FormattableString.Invariant($"AI_SetYaw {boat.Number} {frame * turn}"));

                Vector3 before = drawn;
                float yawBefore = drawnYaw;
                drawn = Vector3.Lerp(boat.PlaceBefore, boat.PlaceNext, game.Clock.Share);
                drawnYaw = boat.AnglesBefore.Y
                    + MathF.IEEERemainder(boat.AnglesNext.Y - boat.AnglesBefore.Y, CIRCLE) * game.Clock.Share;

                // It has set out by then.
                if (ticks > 2)
                {
                    float turned = MathF.IEEERemainder(drawnYaw - yawBefore, CIRCLE);
                    float gone = (drawn.X - before.X) / step;
                    Assert.That(gone, Is.EqualTo(1f).Within(uneven), $"way in frame {frame}");
                    Assert.That(turned / turn, Is.EqualTo(1f).Within(uneven), $"turn in frame {frame}");
                    float behind = (boat.Place.X - drawn.X) / SPEED;
                    Assert.That(behind, Is.InRange(0.099f, 0.2f), $"seconds behind in frame {frame}");
                }
            }

            Assert.That(ticks, Is.GreaterThan(SECONDS * 9f));
        }

        private void Run(string line) => parts.DialogCommands.Run(
            new OrderCall(line, new Dictionary<string, double>(), new Dictionary<string, string>()));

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
                level.Leader = level.Add(new Dictionary<string, string>());
                var lowest = new Vector3(-16f, -16f, 0f);
                var highest = new Vector3(16f, 16f, 64f);
                clerk = level.Add(
                    new Dictionary<string, string> { ["classname"] = "clerk", ["targetname"] = "clerk" },
                    new EntityKind("clerk", Nature.Character, lowest: lowest, highest: highest, isSolid: true, speed: 8f));
                clerk.PutAt(new Vector3(0f, 0f, 1f / 32f), Vector3.Zero);
                clerk.Lowest = lowest;
                clerk.Highest = highest;
                clerk.Stops = Stops.Box;
                level.Add(new Dictionary<string, string> { ["classname"] = "path_corner", ["targetname"] = "gate" })
                    .PutAt(GATE, new Vector3(0f, 90f, 0f));
                boat = level.Add(new Dictionary<string, string>(), new EntityKind("boat", Nature.Character));
                boat.PutAt(Vector3.Zero, Vector3.Zero);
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
    }
}

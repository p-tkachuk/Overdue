using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Numerics;
using System.Text;
using NUnit.Framework;
using Overdue.Cutscenes;

namespace Overdue.Tests
{
    /// <summary>
    /// What spec.md says, tried from outside through <see cref="ICutscenes"/>. The scripts are made up. The numbers are
    /// worked out by hand from the spec. <see cref="CutscenesUnderTest"/> gives the system to try.
    /// </summary>
    public sealed class CutsceneTests
    {
        private const float PLACE = 0.1f;
        private const float ANGLE = 0.5f;

        /// <summary>The seconds of a drawn frame.</summary>
        private const float FRAME = 1f / 60f;

        private static readonly ICutscenes CUTSCENES = CutscenesUnderTest.Create();

        // ---- The file

        [Test]
        public void TheHeadingIsRead()
        {
            ICutscene script = CUTSCENES.Read(
                Bytes("# comment\r\n\r\ncineid:12\r\n\tinterrupt\r\nscript:My scene:17:1\r\n"));

            Assert.That((script.Id, script.Title, script.Version), Is.EqualTo((12, "My scene", 17)));
            Assert.That(script.HasInterrupt, Is.True);
            Assert.That(script.Warnings, Is.Empty);
        }

        [Test]
        public void ANumberPastTheLastIsZeroWithAWarning()
        {
            ICutscene script = CUTSCENES.Read(Bytes("cineid:999\nscript:Test:18:1\n"));

            Assert.That(script.Id, Is.EqualTo(0));
            Assert.That(script.HasInterrupt, Is.False);
            Assert.That(script.Warnings.Count, Is.EqualTo(1));
        }

        [Test]
        public void AnEmptyFieldIsNotThereAtAll()
        {
            Assert.That(CUTSCENES.Read(Bytes("cineid::12\nscript::Test:18:1\n")).Id, Is.EqualTo(12));
        }

        [TestCase("script:Test:18:1\npath:0:P:2:0:0:0:0:0\n")]
        [TestCase("script:Test:18:1\nblock:Main:0\nnode:2:0:0:0 0 0:0 0 0:0:#\n")]
        [TestCase("script:Test:18:1\nblock:Main:0\npath:353:P:2:0:0:0:0:0\n")]
        [TestCase("script:Test:18:1\nblock:Main:0\npath:0:P:3:0:0:0:0:0\n")]
        [TestCase("script:Test:18:1\nblock:Main:0\npath:0:P:2:0:0:0:0:1\nnode:9:0:0:1:#\n")]
        public void ABadFileIsRefused(string text)
        {
            Assert.Throws<InvalidDataException>(() => CUTSCENES.Read(Bytes(text)));
        }

        [Test]
        public void AFileWithoutABlockPlaysNothing()
        {
            IPlayback playback = CUTSCENES.Read(Bytes("script:Test:18:1\n")).Play();
            playback.StartBesideTheGame();

            Assert.That(playback.Step(CutsceneLimits.TICK), Is.False);
            Assert.That(playback.IsUsed(0), Is.False);
            Assert.That(playback.TakeCommands(null), Is.Empty);
        }

        [Test]
        public void BeforeVersion18AnActorHasFourPaths()
        {
            IPlayback playback = Beside(Path(4, 2, 0, At(0, "10 0 0")), 17);

            Assert.That(playback.IsUsed(0), Is.False);
            Assert.That(playback.IsUsed(1), Is.True);
            Near(playback.PlaceOf(1), new Vector3(10f, 0f, 0f));
        }

        [TestCase(16, 90f)]
        [TestCase(18, -90f)]
        public void BeforeVersion17FiftyIsNobody(int version, float yaw)
        {
            // It moves along +Y from (0, 100, 0); actor 50 stands at the origin, behind it.
            IPlayback playback = Beside(
                Path(0, 2, 0, At(0, "0 100 0", "0 10 0") + At(1, "0 110 0", "0 10 0"))
                + Path(2, 6, 0, LookAt(0, 50)), version);
            Steps(playback, 5);

            Assert.That(playback.AnglesOf(0).Y, Is.EqualTo(yaw).Within(ANGLE));
        }

        [Test]
        public void Flag4MakesAPathTheScenesWhateverItsNumber()
        {
            IPlayback playback = Beside(Path(3, 4, 0, Order(0, "flash=1,2"), 4));

            ICutsceneCommand command = playback.TakeCommands(null).Single();
            Assert.That((command.Actor, command.Name), Is.EqualTo((CutsceneLimits.SCENE, "flash")));
            Assert.That(playback.IsUsed(0), Is.False);
        }

        [Test]
        public void BeforeVersion18TheScenesPathsCarryTheFlagToo()
        {
            IPlayback playback = Beside(Path(280, 4, 0, Order(0, "flash=1,2"), 4), 17);

            ICutsceneCommand command = playback.TakeCommands(null).Single();
            Assert.That((command.Actor, command.Name), Is.EqualTo((CutsceneLimits.SCENE, "flash")));
        }

        // ---- How a path runs

        [Test]
        public void BetweenTwoRestsThePlaceFollowsTheCubicCurve()
        {
            IPlayback playback = Beside(Path(0, 2, 0, At(0, "0 0 0") + At(2, "100 0 0")));

            // Of the way at the share s: 3s² − 2s³.
            Assert.That(Steps(playback, 5), Is.True);
            Near(playback.PlaceOf(0), new Vector3(15.625f, 0f, 0f));
            Steps(playback, 5);
            Near(playback.PlaceOf(0), new Vector3(50f, 0f, 0f));
            Assert.That(Steps(playback, 9), Is.True);
            Assert.That(Steps(playback, 1), Is.False);
            Near(playback.PlaceOf(0), new Vector3(100f, 0f, 0f));
            Assert.That(playback.Time, Is.EqualTo(2f).Within(0.001f));
        }

        [Test]
        public void ARateAtANodeBendsTheCurve()
        {
            // Halfway: half of 100, less an eighth of the two seconds at 100 a second.
            IPlayback playback = Beside(Path(0, 2, 0, At(0, "0 0 0") + At(2, "100 0 0", "100 0 0")));
            Steps(playback, 10);

            Near(playback.PlaceOf(0), new Vector3(25f, 0f, 0f));
        }

        [Test]
        public void EachTimeIsRoundedToTicksForItself()
        {
            // 1.04 is 10 ticks and 1.06 is 11.
            IPlayback playback = Beside(Path(3, 4, 0, Order("1.04", "floor=1") + Order("1.06", "floor=0")));

            Assert.That(TicksOfCommands(playback, 40), Is.EqualTo(new[] { 10, 21 }));
        }

        [Test]
        public void NodesAtTimeZeroAreTakenAtTheStartDespiteTheOffset()
        {
            IPlayback playback = Beside(Path(0, 2, 1, At(0, "10 0 0") + At(1, "20 0 0")));
            Near(playback.PlaceOf(0), new Vector3(10f, 0f, 0f));

            Steps(playback, 10);
            Near(playback.PlaceOf(0), new Vector3(10f, 0f, 0f));
            Steps(playback, 5);
            Near(playback.PlaceOf(0), new Vector3(15f, 0f, 0f));
            Steps(playback, 5);
            Near(playback.PlaceOf(0), new Vector3(20f, 0f, 0f));
        }

        [Test]
        public void APathWaitsForItsOffsetAndRunsFromItsStartValue()
        {
            IPlayback playback = Beside(Path(0, 2, 1, At(1, "100 0 0")));

            Steps(playback, 10);
            Near(playback.PlaceOf(0), Vector3.Zero);
            Steps(playback, 5);
            Near(playback.PlaceOf(0), new Vector3(50f, 0f, 0f));
        }

        [Test]
        public void ANodeAfterNoTimeIsAJump()
        {
            IPlayback playback = Beside(
                Path(0, 2, 0, At(0, "0 0 0") + At(1, "100 0 0") + At(0, "500 0 0") + At(1, "600 0 0")));

            Steps(playback, 10);
            Near(playback.PlaceOf(0), new Vector3(500f, 0f, 0f));
            Steps(playback, 5);
            Near(playback.PlaceOf(0), new Vector3(550f, 0f, 0f));
        }

        [Test]
        public void AfterItsLastNodeAPathKeepsPlaceAndRate()
        {
            IPlayback playback = Beside(
                Path(0, 2, 0, At(0, "0 0 0") + At(1, "0 50 0", "0 30 0")) + Path(3, 4, 0, Order(3, "floor=1")));
            Assert.That(Steps(playback, 20), Is.True, "another path has a node to come");

            Near(playback.PlaceOf(0), new Vector3(0f, 50f, 0f));
            Near(playback.CameraRate, new Vector3(0f, 30f, 0f));
            Assert.That(playback.AnglesOf(0).Y, Is.EqualTo(90f).Within(ANGLE));
        }

        // ---- Starting

        [Test]
        public void AScriptWithTheCameraStartsFromTheView()
        {
            IPlayback playback = Play(Path(0, 2, 0, At(2, "100 0 0")));
            playback.Start(new Vector3(500f, 0f, 0f), Vector3.Zero, 0f);

            Near(playback.PlaceOf(5), new Vector3(500f, 0f, 0f));
            Assert.That(playback.FieldOfView, Is.EqualTo(90f));
            Steps(playback, 10);
            Near(playback.PlaceOf(0), new Vector3(300f, 0f, 0f));
        }

        [Test]
        public void WhatTheCameraLooksAtStartsAheadOfTheView()
        {
            IPlayback playback = Play(
                Path(0, 2, 0, At(0, "0 0 0")) + Path(2, 6, 0, LookAt(0, 1)) + Path(5, 2, 0, At(2, "0 300 0")));
            playback.Start(Vector3.Zero, new Vector3(0f, 90f, 0f), 90f);

            Near(playback.PlaceOf(1), new Vector3(0f, 100f, 0f));
            Steps(playback, 10);
            Near(playback.PlaceOf(1), new Vector3(0f, 200f, 0f));
        }

        [Test]
        public void TheAngleOfViewRunsFromTheViews()
        {
            IPlayback playback = Play(Path(351, 7, 0, Value(7, 1, 50), 4));
            playback.Start(Vector3.Zero, Vector3.Zero, 70f);

            Assert.That(playback.FieldOfView, Is.EqualTo(70f).Within(0.01f));
            Steps(playback, 5);
            Assert.That(playback.FieldOfView, Is.EqualTo(60f).Within(0.01f));
            Steps(playback, 5);
            Assert.That(playback.FieldOfView, Is.EqualTo(50f).Within(0.01f));
        }

        [Test]
        public void AScriptThatGoesRoundStartsWhereItsPathsAre()
        {
            IPlayback playback = Beside(
                Path(0, 2, 0, At(1, "100 0 0") + At(1, "200 0 0")) + Path(3, 4, 0, Order(0, "floor=1")));
            Assert.That(playback.TakeCommands(null).Count, Is.EqualTo(1));
            Assert.That(Steps(playback, 20), Is.False);

            playback.StartAgain();

            Assert.That(playback.Time, Is.EqualTo(0f));
            Near(playback.PlaceOf(0), new Vector3(200f, 0f, 0f));
            Assert.That(playback.TakeCommands(null).Count, Is.EqualTo(1));
            Steps(playback, 5);
            Near(playback.PlaceOf(0), new Vector3(150f, 0f, 0f));
        }

        [Test]
        public void AnActorKeepsFacingAsItDidOnlyWhenItsOwnScriptGoesRound()
        {
            string paths = Path(0, 2, 0, At(0, "0 0 0") + At(1, "0 100 0"));
            IPlayback playback = Beside(paths);
            Steps(playback, 12);

            playback.StartAgain();
            IPlayback next = Play(paths);
            next.StartAfter(playback);

            Near(playback.AnglesOf(0), new Vector3(0f, 90f, 0f), ANGLE);
            Near(next.AnglesOf(0), Vector3.Zero, ANGLE);
        }

        [Test]
        public void AScriptAfterAnotherGoesOnFromIt()
        {
            IPlayback first = Beside(Path(0, 2, 0, At(0, "100 0 0")) + Path(351, 7, 0, Value(7, 0, 50), 4));
            first.Step(CutsceneLimits.TICK);
            IPlayback second = Play(Path(0, 2, 0, At(1, "300 0 0")));

            second.StartAfter(first);

            Near(second.PlaceOf(0), new Vector3(100f, 0f, 0f));
            Assert.That(second.FieldOfView, Is.EqualTo(50f).Within(0.01f));
            Steps(second, 5);
            Near(second.PlaceOf(0), new Vector3(200f, 0f, 0f));
        }

        // ---- What each step gives

        [TestCase("0 100 100", -45f, 90f)]
        [TestCase("-100 0 0", 0f, 180f)]
        [TestCase("0 0 -50", 90f, 0f)]
        [TestCase("0 0 50", -90f, 0f)]
        [TestCase("0 0 0", 90f, 0f)]
        public void AnActorFacesWhomItLooksAt(string place, float pitch, float yaw)
        {
            IPlayback playback = Beside(
                Path(0, 2, 0, At(0, "0 0 0", "50 0 0")) + Path(2, 6, 0, LookAt(0, 1)) + Path(5, 2, 0, At(0, place)));
            playback.Step(CutsceneLimits.TICK);

            Vector3 angles = playback.AnglesOf(0);
            Assert.That(angles.X, Is.EqualTo(pitch).Within(ANGLE));
            Assert.That(Turned(angles.Y, yaw), Is.LessThan(ANGLE));
            Assert.That(angles.Z, Is.EqualTo(0f));
        }

        [Test]
        public void AnActorFacesItsWayAndKeepsFacingItWhenItStops()
        {
            IPlayback playback = Beside(
                Path(0, 2, 0, At(0, "0 0 0") + At(1, "0 100 0")) + Path(3, 4, 0, Order(3, "floor=1")));
            Steps(playback, 5);
            Assert.That(playback.AnglesOf(0).Y, Is.EqualTo(90f).Within(ANGLE));

            Steps(playback, 10);
            Assert.That(playback.AnglesOf(0).Y, Is.EqualTo(90f).Within(ANGLE));
        }

        [Test]
        public void RollAndSizeHaveTheirOwnPaths()
        {
            IPlayback playback = Beside(Path(1, 3, 0, Value(3, 0, 30)) + Path(9, 8, 0, "node:8:0:0:2 3 4:0 0 0:#\n"));

            Assert.That(playback.AnglesOf(0).Z, Is.EqualTo(30f).Within(0.01f));
            Near(playback.ScaleOf(0), Vector3.One);
            Near(playback.ScaleOf(1), new Vector3(2f, 3f, 4f));
            Assert.That((playback.IsScaled(0), playback.IsScaled(1)), Is.EqualTo((false, true)));
            Assert.That((playback.IsUsed(0), playback.IsUsed(1), playback.IsUsed(2)), Is.EqualTo((true, true, false)));
        }

        [Test]
        public void TheDirectorNamesTheCameraAndWhatItLooksAtGivesTheLookRate()
        {
            IPlayback playback = Beside(
                Path(352, 6, 0, LookAt(0, 3) + LookAt(1, 80), 4)
                + Path(15, 2, 0, At(0, "0 0 0", "5 0 0")) + Path(17, 6, 0, LookAt(0, 4))
                + Path(20, 2, 0, At(0, "9 9 9", "0 7 0")));
            playback.Step(CutsceneLimits.TICK);

            Assert.That(playback.Camera, Is.EqualTo(3));
            Near(playback.CameraRate, new Vector3(5f, 0f, 0f));
            Near(playback.LookRate, new Vector3(0f, 7f, 0f));
            Steps(playback, 9);
            Assert.That(playback.Camera, Is.EqualTo(0));
        }

        [Test]
        public void ALongStepGivesEveryCommandActorByActorAndTheScenesLast()
        {
            IPlayback playback = Beside(
                Path(350, 4, 0, Order("0.2", "flash=1,2"), 4)
                + Path(13, 4, 0, Order("0.1", "floor=1") + Order("0.1", "# nothing") + Order("0.1", "floor=0"))
                + Path(8, 4, 0, Order("0.5", "hidden=1;unlink")));

            Assert.That(playback.Step(5f), Is.False);

            Assert.That(
                playback.TakeCommands(null).Select(command => $"{command.Actor} {command.Name} {command.Text(0)}"),
                Is.EqualTo(new[] { "1 hidden 1", "1 unlink ", "2 floor 1", "2 floor 0", "-1 flash 1" }));
            Assert.That(playback.TakeCommands(null), Is.Empty);
        }

        [Test]
        public void AfterALongStepAnActorFacesAsTheEndOfTheStepSays()
        {
            // It moved along +Y on the way, and rests when the step ends.
            IPlayback playback = Beside(
                Path(0, 2, 0, At(0, "0 0 0") + At(1, "0 100 0")) + Path(8, 4, 0, Order("5", "floor=1")));

            playback.Step(3f);

            Near(playback.PlaceOf(0), new Vector3(0f, 100f, 0f));
            Near(playback.AnglesOf(0), Vector3.Zero, ANGLE);
        }

        [Test]
        public void AnAnchorBendsThePathToTheFirstPlace()
        {
            IPlayback playback = Beside(Path(0, 2, 0, At(2, "100 0 0")));
            playback.Anchor(0, new Vector3(50f, 0f, 0f), false);

            Near(playback.PlaceOf(0), new Vector3(50f, 0f, 0f));
            Steps(playback, 10);
            Near(playback.PlaceOf(0), new Vector3(75f, 0f, 0f));
        }

        [Test]
        public void AnAnchorPastTheFirstPlaceIsOnlyForAlways()
        {
            IPlayback playback = Beside(Path(0, 2, 0, At(0, "0 0 0") + At(2, "100 0 0")));
            playback.Anchor(0, new Vector3(50f, 0f, 0f), false);
            Near(playback.PlaceOf(0), Vector3.Zero);

            Steps(playback, 10);
            playback.Anchor(0, new Vector3(-100f, 0f, 0f), true);
            Near(playback.PlaceOf(0), new Vector3(-100f, 0f, 0f));

            // 1.1 of the 2 seconds from −100 to 100: 0.57475 of the way.
            Steps(playback, 1);
            Near(playback.PlaceOf(0), new Vector3(14.95f, 0f, 0f));
        }

        [Test]
        public void AnActorWithNoNodeAheadIsPutForOneStepOnly()
        {
            IPlayback playback = Beside(Path(0, 2, 0, At(2, "100 0 0")));
            playback.Put(4, new Vector3(9f, 9f, 9f));
            playback.Put(70, Vector3.One);
            playback.Put(-1, Vector3.One);

            Near(playback.PlaceOf(4), new Vector3(9f, 9f, 9f));
            playback.Step(CutsceneLimits.TICK);
            Near(playback.PlaceOf(4), Vector3.Zero);
        }

        // ---- Places relative to two bodies

        [TestCase(1, 5f, 25f)]
        [TestCase(2, 95f, 25f)]
        [TestCase(3, 95f, 25f)]
        [TestCase(4, 105f, 25f)]
        [TestCase(5, 10f, 10f)]
        [TestCase(6, 90f, 10f)]
        [TestCase(7, 95f, 10f)]
        public void APlaceRelativeToTwoBodiesIsWorkedOutForThem(int side, float x, float z)
        {
            // Boxes of 6 by 8 and 50 high have a radius of 5. They stand 100 apart along +X.
            ICutscene script = Script(Path(0, 2, 0, At(0, "1 0 0.5", "0 0 0", side)));
            IPlayback playback = script.Between(Standing(0f, 0f, 0f), Standing(100f, 0f, 0f), false).Play();
            playback.StartBesideTheGame();
            Near(playback.PlaceOf(0), new Vector3(x, 0f, z));

            IPlayback alone = script.Play();
            alone.StartBesideTheGame();
            Near(alone.PlaceOf(0), Vector3.Zero);
        }

        [TestCase(5, -45f, -45f)]
        [TestCase(6, -45f, 135f)]
        [TestCase(5, 70f, 70f)]
        [TestCase(6, 70f, -110f)]
        public void TheSourceAndTheTargetFaceEachOther(int side, float towards, float facing)
        {
            Vector3 target = CUTSCENES.DirectionOf(new Vector3(0f, towards, 0f)) * 100f;
            ICutscene script = Script(Path(0, 2, 0, At(0, "10 0 0", side: side)));

            IPlayback playback = script.Between(
                Standing(0f, 0f, 0f), Standing(target.X, target.Y, 0f), false).Play();
            playback.StartBesideTheGame();

            Vector3 centre = side == 6 ? target : Vector3.Zero;
            Near(playback.PlaceOf(0), centre + CUTSCENES.DirectionOf(new Vector3(0f, facing, 0f)) * 100f);
        }

        [Test]
        public void ARelativeAngleTurnsAndARateHasNoCentre()
        {
            ICutscene script = Script(Path(0, 2, 0, At(0, "1 1.5708 0", "1 0 0.1", 2)));
            IPlayback playback = script.Between(Standing(0f, 0f, 0f), Standing(100f, 0f, 0f), false).Play();
            playback.StartBesideTheGame();

            // The target faces back along −X, and a quarter turn from there is −Y.
            Near(playback.PlaceOf(0), new Vector3(100f, -5f, 0f));
            Near(playback.CameraRate, new Vector3(-5f, 0f, 5f));
        }

        [Test]
        public void ABodyAndItselfHasItsTargetAhead()
        {
            Body body = Standing(0f, 0f, 90f);
            ICutscene script = Script(Path(0, 2, 0, At(0, "1 0 0", "0 0 0", 2)));
            IPlayback playback = script.Between(body, body, true).Play();
            playback.StartBesideTheGame();

            // 5 + 5 + 10 ahead, and from there its radius back.
            Near(playback.PlaceOf(0), new Vector3(0f, 15f, 0f), 0.2f);
        }

        [Test]
        public void ABodyWithoutASizeCountsAsOneOfTwenty()
        {
            var body = new Body(Vector3.Zero, Vector3.Zero, Vector3.Zero, 90f);
            ICutscene script = Script(Path(0, 2, 0, At(0, "0 0 0", "0 0 0", 2)));
            IPlayback playback = script.Between(body, body, true).Play();
            playback.StartBesideTheGame();

            // 20 + 20 + 10 ahead.
            Near(playback.PlaceOf(0), new Vector3(0f, 50f, 0f), 0.2f);
        }

        [Test]
        public void NothingIsWorkedOutForOneBodyAboveTheOther()
        {
            ICutscene script = Script(Path(0, 2, 0, At(0, "1 0 0.5", "0 0 0", 1)));
            IPlayback playback = script.Between(
                Standing(0f, 0f, 0f), new Body(new Vector3(0f, 0f, 100f), -Vector3.One, Vector3.One, 0f), false).Play();
            playback.StartBesideTheGame();

            Near(playback.PlaceOf(0), Vector3.Zero);
        }

        // ---- Commands

        [Test]
        public void ATextSplitsIntoItsCommands()
        {
            var warnings = new List<string>();
            IReadOnlyList<ICutsceneCommand> commands = CUTSCENES.Split(
                3, "AnimLoop=5,b,0;;particles a,,b;bogus=1;flash=1,2;animonce=5", warnings);

            Assert.That(commands.Select(command => command.Name), Is.EqualTo(new[] { "animloop", "particles" }));
            Assert.That(commands.All(command => command.Actor == 3), Is.True);
            Assert.That(commands[1].Arguments, Is.EqualTo(new[] { "a", "b" }));
            Assert.That(warnings.Count, Is.EqualTo(3), "unknown, for the scene, too few arguments");
        }

        [Test]
        public void SomeCommandsTakeTheRestAsOneArgument()
        {
            var warnings = new List<string>();
            IReadOnlyList<ICutsceneCommand> commands = CUTSCENES.Split(
                CutsceneLimits.SCENE, "target one, two=three;target=;hidden=1", warnings);

            Assert.That(commands.Single().Arguments, Is.EqualTo(new[] { "one, two=three" }));
            Assert.That(warnings.Count, Is.EqualTo(2), "nothing after it, and for an actor");
        }

        [Test]
        public void ArgumentsAreReadAsNumbers()
        {
            ICutsceneCommand command = CUTSCENES.Split(0, "np=0x10,010,12abc,-3.5e1x,0.8", null).Single();

            Assert.That((command.Code(0), command.Code(1), command.Code(2)), Is.EqualTo((16L, 8L, 12L)));
            Assert.That((command.Whole(2), command.Whole(3), command.Whole(4)), Is.EqualTo((12, -3, 0)));
            Assert.That(command.Real(3), Is.EqualTo(-35f));
            Assert.That(command.Real(4), Is.EqualTo(0.8f).Within(0.0001f));
            Assert.That(
                (command.Text(9), command.Whole(9), command.Real(9), command.Code(9)), Is.EqualTo(("", 0, 0f, 0L)));
        }

        [TestCase("animonce=48,cd,1", AnimationKind.Once, 48, 'c', 0, true)]
        [TestCase("animloop=5,b,0", AnimationKind.Loop, 5, 'b', 0, false)]
        [TestCase("animhold=30,d,1", AnimationKind.Hold, 30, 'd', 0, true)]
        [TestCase("animframe=2,e,7", AnimationKind.Frame, 2, 'e', 7, true)]
        [TestCase("animframe=2,e,7,0", AnimationKind.Frame, 2, 'e', 7, false)]
        [TestCase("animclear", AnimationKind.Clear, 0, '\0', 0, true)]
        public void ACommandAsksForAnAnimation(
            string text, AnimationKind kind, int group, char letter, int frame, bool isAtOnce)
        {
            ICutsceneCommand command = CUTSCENES.Split(0, text, null).Single();
            Assert.That(CUTSCENES.TryGetAnimation(command, out AnimationRequest asked), Is.True);

            Assert.That((asked.Kind, asked.Group, asked.Letter, asked.Frame, asked.IsAtOnce),
                Is.EqualTo((kind, group, letter, frame, isAtOnce)));
        }

        [Test]
        public void OtherCommandsAskForNoAnimation()
        {
            Assert.That(CUTSCENES.TryGetAnimation(CUTSCENES.Split(0, "floor=1", null).Single(), out _), Is.False);
        }

        // ---- Directions

        [Test]
        public void DirectionsAndAnglesAreEachOthersOpposite()
        {
            Near(CUTSCENES.AnglesOf(new Vector3(0f, 3f, 0f)), new Vector3(0f, 90f, 0f));
            Near(CUTSCENES.AnglesOf(new Vector3(1f, 0f, 1f)), new Vector3(-45f, 0f, 0f));
            Near(CUTSCENES.DirectionOf(new Vector3(0f, 90f, 0f)), Vector3.UnitY, 0.001f);
            Near(CUTSCENES.DirectionOf(new Vector3(90f, 0f, 0f)), -Vector3.UnitZ, 0.001f);
        }

        // ---- The glide

        [Test]
        public void TheGlideLeavesAtTheScenesRateAndEndsOnThePlayersCamera()
        {
            var to = new View(new Vector3(100f, 0f, 100f), new Vector3(0f, 1000f, 0f));
            IGlide glide = CUTSCENES.Glide(
                new View(Vector3.Zero, Vector3.Zero), to, new Vector3(250f, 0f, 0f), Vector3.Zero);

            Assert.That(Glide(glide, 0.6f), Is.False);
            // Halfway. X left at 250 a second, so 300 for the whole: half of 100, and an eighth of 300 more.
            Near(glide.Now.Place, new Vector3(87.5f, 0f, 50f));
            Near(glide.Now.Look, new Vector3(0f, 500f, 0f));

            Assert.That(Glide(glide, 0.7f), Is.True);
            Near(glide.Now.Place, to.Place);
            Near(glide.Now.Look, to.Look);
        }

        [TestCase(20)]
        [TestCase(60)]
        [TestCase(144)]
        public void TheGlideTakesAsLongAtAnyFrameRate(int framesASecond)
        {
            IGlide glide = CUTSCENES.Glide(
                new View(Vector3.Zero, Vector3.Zero), new View(Vector3.One, Vector3.One), Vector3.Zero, Vector3.Zero);
            int frames = 1;
            while (!glide.Step(1f / framesASecond))
            {
                frames++;
            }

            Assert.That(frames / (float)framesASecond, Is.EqualTo(1.2f).Within(1.5f / framesASecond));
        }

        // ---- The quake

        [Test]
        public void AQuakeThrowsTheViewAboutUntilAStartWithZeroes()
        {
            IQuake quake = CUTSCENES.Quake();
            quake.Start(new Vector3(0f, 2f, 0f), new Vector3(0f, 10f, 0f), Vector3.Zero);
            Assert.That(quake.IsShaking, Is.True);

            quake.Step(FRAME, () => 1f);
            Near(quake.Turn, new Vector3(0f, 2f, 0f), 0.001f);
            // The camera's right is −Y.
            Near(quake.Shift, new Vector3(0f, -10f, 0f), 0.001f);
            quake.Step(FRAME, () => 0.25f);
            Near(quake.Turn, new Vector3(0f, -1f, 0f), 0.001f);
            Near(quake.Shift, new Vector3(0f, 5f, 0f), 0.001f);

            quake.Start(Vector3.Zero, Vector3.Zero, Vector3.Zero);
            Assert.That(quake.IsShaking, Is.False);
            Near(quake.Turn, Vector3.Zero, 0.001f);
            Near(quake.Shift, Vector3.Zero, 0.001f);
        }

        [TestCase("30 90 0", "8 0 0")]
        [TestCase("0 0 90", "0 8 0")]
        [TestCase("-50 200 20", "0 0 8")]
        public void AQuakeShiftsTheViewAlongTheCamerasOwnDirections(string angles, string along)
        {
            Vector3 camera = Three(angles);
            Vector3 forward = CUTSCENES.DirectionOf(camera);
            IQuake quake = CUTSCENES.Quake();
            quake.Start(Vector3.Zero, Three(along), camera);

            quake.Step(FRAME, () => 1f);

            Assert.That(quake.Shift.Length(), Is.EqualTo(8f).Within(0.01f));
            float ahead = Vector3.Dot(quake.Shift, forward);
            Assert.That(ahead, Is.EqualTo(Three(along).X).Within(0.01f), "only the first number is along forward");
        }

        [Test]
        public void TheWaterStaysRaisedUntilAStartWithZeroesCalmsItInFiveSeconds()
        {
            IQuake quake = CUTSCENES.Quake();
            quake.Start(Vector3.One, Vector3.Zero, Vector3.Zero);
            Assert.That(quake.Swell, Is.EqualTo(0f));
            quake.Step(FRAME, () => 0.5f);
            quake.Stop();
            Assert.That(quake.IsShaking, Is.False);
            Seconds(quake, 20f);
            Assert.That(quake.Swell, Is.EqualTo(10f).Within(0.001f));

            quake.Start(Vector3.Zero, Vector3.Zero, Vector3.Zero);
            float before = quake.Swell;
            for (int second = 0; second < 4; second++)
            {
                Seconds(quake, 1f);
                Assert.That(quake.Swell, Is.LessThan(before).And.GreaterThan(0f));
                before = quake.Swell;
            }

            Seconds(quake, 1.1f);
            Assert.That(quake.Swell, Is.EqualTo(0f));
            Assert.That(quake.IsShaking, Is.False);
        }

        [Test]
        public void StopLetsCalmingWaterGoOnCalming()
        {
            IQuake quake = CUTSCENES.Quake();
            quake.Start(Vector3.One, Vector3.Zero, Vector3.Zero);
            quake.Step(FRAME, () => 0.5f);
            quake.Start(Vector3.Zero, Vector3.Zero, Vector3.Zero);
            Seconds(quake, 1f);
            quake.Stop();

            Seconds(quake, 4.2f);
            Assert.That(quake.Swell, Is.EqualTo(0f));
        }

        [Test]
        public void TheWaterCalmsFastAtFirstAndThenMoreSlowly()
        {
            IQuake quake = CUTSCENES.Quake();
            quake.Start(Vector3.One, Vector3.Zero, Vector3.Zero);
            quake.Step(FRAME, () => 0.5f);
            quake.Start(Vector3.Zero, Vector3.Zero, Vector3.Zero);

            Seconds(quake, 1.25f);
            Assert.That(quake.Swell, Is.EqualTo(4.7f).Within(0.5f));
            Seconds(quake, 1.25f);
            Assert.That(quake.Swell, Is.EqualTo(2.2f).Within(0.5f));
        }

        [Test]
        public void ANewQuakeStirsTheWaterUpAgain()
        {
            IQuake quake = CUTSCENES.Quake();
            quake.Start(Vector3.One, Vector3.Zero, Vector3.Zero);
            quake.Step(FRAME, () => 0.5f);
            quake.Start(Vector3.Zero, Vector3.Zero, Vector3.Zero);
            Seconds(quake, 2f);

            quake.Start(Vector3.One, Vector3.Zero, Vector3.Zero);
            quake.Step(FRAME, () => 0.5f);
            Assert.That(quake.Swell, Is.EqualTo(10f).Within(0.001f));

            quake.StillWater();
            Assert.That(quake.Swell, Is.EqualTo(0f));
        }

        // ---- Beams

        [Test]
        public void AStraightBeamIsOneSquareAcrossTheView()
        {
            BeamSquare square = Squares(Beam(radius: 2, radius2: 2)).Single();

            Near(AtSource(square), Vector3.Zero);
            Near(AtTarget(square), new Vector3(100f, 0f, 0f));
            Near(Vector3.Abs(square.A.Place - square.D.Place), new Vector3(0f, 0f, 4f));
            Near(square.B.Place - square.C.Place, square.A.Place - square.D.Place);
            Near(square.Color, new Vector3(1f, 0f, 0f), 0.001f);
            Assert.That(square.A.Alpha, Is.EqualTo(0.8f).Within(0.001f));
            Assert.That(square.HasPicture, Is.False);
        }

        [Test]
        public void GlowIsASecondSquareTwiceAsWideAtHalfTheAlpha()
        {
            IReadOnlyList<BeamSquare> squares = Squares(Beam(flags: "0x20", radius: 2, radius2: 2));

            Assert.That(squares.Count, Is.EqualTo(2));
            Near(AtSource(squares[1]), Vector3.Zero);
            Assert.That(WidthAtTarget(squares[1]), Is.EqualTo(8f).Within(0.01f));
            Assert.That(squares[1].C.Alpha, Is.EqualTo(0.4f).Within(0.001f));
        }

        [Test]
        public void ABeamFadesChangesColourAndGoes()
        {
            IBeam beam = Beam(flags: "2");
            Assert.That(beam.Step(0.5f), Is.True);

            BeamSquare square = Squares(beam).Single();
            Assert.That(square.A.Alpha, Is.EqualTo(0.4f).Within(0.001f));
            Near(square.Color, new Vector3(0.5f, 0f, 0.5f), 0.001f);
            Assert.That(beam.Step(0.5f), Is.False);
        }

        [TestCase(1000, 10)]
        [TestCase(2500, 25)]
        [TestCase(3000, 30)]
        [TestCase(6000, 60)]
        public void ABeamGoesAtTheStepThatUsesUpItsTime(int milliseconds, int steps)
        {
            IBeam beam = CUTSCENES.Beam($"fx_3,9,0,1,0,0,1,0,0,1,{milliseconds},2,2,0,0,0,0".Split(','));
            for (int step = 1; step < steps; step++)
            {
                Assert.That(beam.Step(0.1f), Is.True, $"step {step}");
            }

            Assert.That(beam.Step(0.1f), Is.False);
        }

        [Test]
        public void ColoursAndAlphaAboveOneCountAsOne()
        {
            IReadOnlyList<BeamSquare> squares = Squares(DialogBeam("a 0 b 0 0 255 0 128 0 255 0 500 1 1 0 0 0 32"));

            Assert.That(squares.Select(square => square.A.Alpha), Is.EqualTo(new[] { 1f, 0.5f }).Within(0.001f));
            Near(squares[0].Color, Vector3.UnitY, 0.001f);
            Near(squares[1].Color, Vector3.UnitY, 0.001f);
        }

        [TestCase("0x40", 4, 4, 2f, 2f)]
        [TestCase("1", 8, 8, 4f, 4f)]
        [TestCase("1", 8, 6, 4f, 6f)]
        [TestCase("0", 2, 6, 2f, 6f)]
        public void ABeamGrowsAndShrinksButItsSecondRadiusDoesNot(
            string flags, int radius, int radius2, float atSource, float atTarget)
        {
            IBeam beam = Beam(flags: flags, radius: radius, radius2: radius2);
            beam.Step(0.5f);

            BeamSquare square = Squares(beam).Single();
            Assert.That(WidthAtSource(square) / 2f, Is.EqualTo(atSource).Within(0.01f));
            Assert.That(WidthAtTarget(square) / 2f, Is.EqualTo(atTarget).Within(0.01f));
        }

        [TestCase("0x800", 0.8f, 0f)]
        [TestCase("0x1000", 0f, 0.8f)]
        public void OneEndOfABeamCanBeClear(string flags, float atSource, float atTarget)
        {
            BeamSquare square = Squares(Beam(flags: flags)).Single();

            Assert.That((square.A.Alpha + square.D.Alpha) / 2f, Is.EqualTo(atSource).Within(0.001f));
            Assert.That((square.B.Alpha + square.C.Alpha) / 2f, Is.EqualTo(atTarget).Within(0.001f));
        }

        [Test]
        public void AnEndlessBeamStaysUntilItIsKilled()
        {
            IBeam beam = Beam(flags: "0x2000");
            Assert.That(beam.Step(1000f), Is.True);
            Assert.That(Squares(beam).Count, Is.EqualTo(1));

            beam.Kill();

            Assert.That(Squares(beam), Is.Empty);
            Assert.That(beam.Step(FRAME), Is.False);
        }

        [Test]
        public void ABeamKnowsItsEnds()
        {
            IBeam toActor = Beam(target: "9");
            Assert.That(
                (toActor.SourceSpot, toActor.TargetSpot, toActor.TargetActor),
                Is.EqualTo(("fx_3", (string)null, (int?)8)));
            IBeam toName = Beam(target: "lamp");
            Assert.That((toName.Target, toName.TargetActor), Is.EqualTo(("lamp", (int?)null)));
        }

        [TestCase(16, false)]
        [TestCase(17, true)]
        [TestCase(18, true)]
        public void ABeamHasAtLeastSeventeenArguments(int count, bool isBeam)
        {
            Assert.That(CUTSCENES.Beam(Enumerable.Repeat("1", count).ToArray()) != null, Is.EqualTo(isBeam));
        }

        [Test]
        public void ADialogsBeamHasBothEndsAndWholeNumbers()
        {
            IBeam beam = DialogBeam("a tag_1 b NULL 1 0 0 1 1 0 0 1000 1 1.9 3 0 0 0");

            Assert.That((beam.SourceSpot, beam.TargetSpot, beam.Target), Is.EqualTo(("tag_1", (string)null, "")));
            Assert.That(beam.Picture, Is.EqualTo(3));
            Assert.That(WidthAtTarget(Squares(beam).Single()), Is.EqualTo(2f).Within(0.01f));
            Assert.That(DialogBeam("a 0 b 0 1 0 0 1"), Is.Null);
        }

        [Test]
        public void APictureRepeatsAlongTheBeamAndSlides()
        {
            // Two pictures long.
            IBeam beam = DialogBeam("a 0 b 0 1 1 1 1 1 1 1 1000 4 4 1 3 5 0");
            Assert.That(beam.Picture, Is.EqualTo(1));
            var target = new Vector3(128f, 0f, 0f);
            BeamSquare square = beam.Squares(Vector3.Zero, target, Pictured(64, 32, 0f)).Single();

            Assert.That(square.HasPicture, Is.True);
            Assert.That(square.B.InPicture.X - square.A.InPicture.X, Is.EqualTo(2f).Within(0.01f));
            Assert.That(square.C.InPicture.X - square.D.InPicture.X, Is.EqualTo(2f).Within(0.01f));
            Assert.That(Math.Abs(square.C.InPicture.Y - square.B.InPicture.Y), Is.EqualTo(1f).Within(0.01f));

            // 3 and 5 pictures a second for 2.25 seconds are 6.75 and 11.25.
            BeamSquare later = beam.Squares(Vector3.Zero, target, Pictured(64, 32, 2.25f)).Single();
            Assert.That(Part(later.A.InPicture.X - square.A.InPicture.X), Is.EqualTo(0.75f).Within(0.01f));
            Assert.That(Part(later.A.InPicture.Y - square.A.InPicture.Y), Is.EqualTo(0.25f).Within(0.01f)
                .Or.EqualTo(0.75f).Within(0.01f));
        }

        [Test]
        public void LightningIsOneBandFromTheSourceToTheTarget()
        {
            Vector3 target = new Vector3(100f, 0f, 0f);
            for (int frame = 0; frame < 50; frame++)
            {
                IReadOnlyList<BeamSquare> squares = Squares(Beam(flags: "0x200", radius: 2, radius2: 10, points: "5"));

                Assert.That(squares.Count, Is.EqualTo(4));
                Assert.That(Vector3.Distance(AtSource(squares[0]), Vector3.Zero), Is.LessThanOrEqualTo(2f));
                Assert.That(Vector3.Distance(AtTarget(squares[3]), target), Is.LessThanOrEqualTo(2f));
                for (int stretch = 1; stretch < squares.Count; stretch++)
                {
                    Near(squares[stretch].A.Place, squares[stretch - 1].B.Place, 0.01f);
                    Near(squares[stretch].D.Place, squares[stretch - 1].C.Place, 0.01f);
                }

                foreach (BeamSquare square in squares)
                {
                    Assert.That(WidthAtSource(square), Is.EqualTo(2f).Within(0.01f));
                    Assert.That(square.A.Alpha, Is.EqualTo(0.8f).Within(0.001f));
                }
            }
        }

        [Test]
        public void TheGlowOfLightningIsThreeTimesAsWideAtHalfTheAlpha()
        {
            IReadOnlyList<BeamSquare> squares = Squares(Beam(flags: "0x220", radius: 2, radius2: 10, points: "4"));

            Assert.That(squares.Count, Is.EqualTo(6));
            for (int stretch = 0; stretch < 3; stretch++)
            {
                BeamSquare glow = squares[stretch + 3];
                Assert.That(WidthAtTarget(glow), Is.EqualTo(6f).Within(0.01f));
                Assert.That(glow.C.Alpha, Is.EqualTo(0.4f).Within(0.001f));
                Assert.That(
                    Vector3.Distance(AtTarget(glow), AtTarget(squares[stretch])), Is.LessThanOrEqualTo(2.01f),
                    "it runs along the same points");
            }
        }

        [TestCase(null, 11)]
        [TestCase("0", 11)]
        [TestCase("3", 2)]
        [TestCase("5", 4)]
        [TestCase("12", 11)]
        [TestCase("13", 11)]
        public void LightningHasAsManyPointsAsItSaysUpToTwelve(string points, int squares)
        {
            Assert.That(Squares(Beam(flags: "0x200", points: points)).Count, Is.EqualTo(squares));
        }

        [TestCase(10, 9f)]
        [TestCase(2, 1f)]
        [TestCase(1, 0f)]
        [TestCase(0, 34f)]
        public void LightningStraysAnewEachFrameByUpToOneLessThanTheSecondRadius(int radius2, float most)
        {
            // The middle point of three. The band is one unit wide, so its middle is that near to the point.
            IBeam beam = Beam(flags: "0x200", radius: 1, radius2: radius2, points: "3");
            BeamSurroundings surroundings = Surroundings();
            var places = new List<Vector3>();
            for (int frame = 0; frame < 4000; frame++)
            {
                places.Add(AtTarget(beam.Squares(Vector3.Zero, new Vector3(90f, 0f, 0f), surroundings)[0]));
            }

            foreach (Func<Vector3, float> axis in new Func<Vector3, float>[] { place => place.X, place => place.Y, place => place.Z })
            {
                Assert.That(places.Max(axis) - places.Min(axis), Is.InRange(1.9f * most - 1f, 2f * most + 1.01f));
            }

            Assert.That(places.Average(place => place.X), Is.EqualTo(45f).Within(1.5f + most / 20f), "halfway");
            Assert.That(places.Average(place => place.Y), Is.EqualTo(0f).Within(1f + most / 20f));
        }

        [TestCase("0x200")]
        [TestCase("0x220")]
        public void SteepStretchesOfLightningAreAsWideAsTheOthers(string flags)
        {
            // Five stretches of 120 units, whose ends stray by up to 34. One end of each is cut straight across it.
            IBeam beam = Beam(flags: flags, radius: 1, radius2: 0, points: "6");
            BeamSurroundings surroundings = Surroundings();
            for (int frame = 0; frame < 100; frame++)
            {
                foreach (BeamSquare square in beam.Squares(Vector3.Zero, new Vector3(600f, 0f, 0f), surroundings))
                {
                    Vector3 along = Vector3.Normalize(
                        square.B.Place + square.C.Place - square.A.Place - square.D.Place);
                    float atStart = Math.Abs(Vector3.Dot(along, Vector3.Normalize(square.D.Place - square.A.Place)));
                    float atEnd = Math.Abs(Vector3.Dot(along, Vector3.Normalize(square.C.Place - square.B.Place)));
                    Assert.That(Math.Min(atStart, atEnd), Is.LessThan(0.1f));
                }
            }
        }

        [Test]
        public void EachStretchOfLightningShowsTheWholeBeamsPictures()
        {
            // The beam is 100 long and the picture 50 wide: two on each of the three stretches.
            IBeam beam = Beam(flags: "0x220", radius: 2, radius2: 1, points: "4", picture: 1);

            IReadOnlyList<BeamSquare> squares = beam.Squares(
                Vector3.Zero, new Vector3(100f, 0f, 0f), Pictured(50, 50, 0f));

            foreach (int first in new[] { 0, 3 })
            {
                Assert.That(squares[first].HasPicture, Is.True);
                Assert.That(
                    squares[first + 2].B.InPicture.X - squares[first].A.InPicture.X, Is.EqualTo(6f).Within(0.01f));
                Assert.That(
                    Math.Abs(squares[first].A.InPicture.Y - squares[first].D.InPicture.Y), Is.EqualTo(1f).Within(0.01f));
            }
        }

        // ---- Helpers

        private static byte[] Bytes(string text) => Encoding.ASCII.GetBytes(text);

        private static ICutscene Script(string paths, int version = 18) =>
            CUTSCENES.Read(Bytes($"cineid:7\nscript:Test:{version}:1\nblock:Main:00000000\n{paths}"));

        private static IPlayback Play(string paths, int version = 18) => Script(paths, version).Play();

        private static IPlayback Beside(string paths, int version = 18)
        {
            IPlayback playback = Play(paths, version);
            playback.StartBesideTheGame();
            return playback;
        }

        private static string Path(int number, int type, float offset, string nodes, int flags = 0) =>
            FormattableString.Invariant($"  path:{number}:P:{type}:{flags:x8}:{offset}:0:ff808080:1\n{nodes}");

        private static string At(float time, string place, string rate = "0 0 0", int side = 0) =>
            FormattableString.Invariant($"    node:2:00000000:{time}:{place}:{rate}:{side}:#\n");

        private static string Value(int type, float time, float value) =>
            FormattableString.Invariant($"    node:{type}:00000000:{time}:{value}:0:#\n");

        private static string LookAt(float time, int actor) =>
            FormattableString.Invariant($"    node:6:00000000:{time}:{actor}:#\n");

        private static string Order(float time, string commands) =>
            Order(time.ToString(CultureInfo.InvariantCulture), commands);

        private static string Order(string time, string commands) => $"    node:4:00000000:{time}:{commands}\n";

        /// <summary>Makes steps of a tick each, and gives what the last returned.</summary>
        private static bool Steps(IPlayback playback, int count)
        {
            bool isGoing = false;
            for (int step = 0; step < count; step++)
            {
                isGoing = playback.Step(CutsceneLimits.TICK);
            }

            return isGoing;
        }

        private static int[] TicksOfCommands(IPlayback playback, int steps)
        {
            var ticks = new List<int>();
            for (int step = 1; step <= steps; step++)
            {
                playback.Step(CutsceneLimits.TICK);
                ticks.AddRange(playback.TakeCommands(null).Select(command => step));
            }

            return ticks.ToArray();
        }

        private static Body Standing(float x, float y, float yaw) =>
            new Body(new Vector3(x, y, 0f), new Vector3(-3f, -4f, 0f), new Vector3(3f, 4f, 50f), yaw);

        // Red to blue, alpha 0.8, one second.
        private static IBeam Beam(
            string flags = "0", int radius = 2, int radius2 = 2, string points = null, string target = "9",
            int picture = 0)
        {
            string text = $"fx_3,{target},0,1,0,0,.8,0,0,1,1000,{radius},{radius2},{picture},0,0,{flags}";
            return CUTSCENES.Beam((points == null ? text : text + "," + points).Split(','));
        }

        private static IBeam DialogBeam(string words) => CUTSCENES.DialogBeam(words.Split(' '));

        // From the eye before its middle, a beam along +X is wide along Z.
        private static IReadOnlyList<BeamSquare> Squares(IBeam beam) =>
            beam.Squares(Vector3.Zero, new Vector3(100f, 0f, 0f), Surroundings());

        private static BeamSurroundings Surroundings()
        {
            var random = new Random(1);
            return new BeamSurroundings
            {
                Eye = new Vector3(50f, -100f, 0f),
                Random = () => (float)random.NextDouble(),
            };
        }

        private static BeamSurroundings Pictured(int width, int height, float seconds)
        {
            BeamSurroundings surroundings = Surroundings();
            surroundings.Seconds = seconds;
            surroundings.PictureWidth = width;
            surroundings.PictureHeight = height;
            return surroundings;
        }

        private static Vector3 AtSource(BeamSquare square) => (square.A.Place + square.D.Place) / 2f;

        private static Vector3 AtTarget(BeamSquare square) => (square.B.Place + square.C.Place) / 2f;

        private static float WidthAtSource(BeamSquare square) => Vector3.Distance(square.A.Place, square.D.Place);

        private static float WidthAtTarget(BeamSquare square) => Vector3.Distance(square.B.Place, square.C.Place);

        /// <summary>Steps a glide by frames for a time, and gives what the last step returned.</summary>
        private static bool Glide(IGlide glide, float seconds)
        {
            bool isOver = false;
            for (int frame = 0; frame < (int)Math.Round(seconds / FRAME); frame++)
            {
                isOver = glide.Step(FRAME);
            }

            return isOver;
        }

        private static void Seconds(IQuake quake, float seconds)
        {
            for (int frame = 0; frame < (int)Math.Round(seconds / FRAME); frame++)
            {
                quake.Step(FRAME, () => 0.5f);
            }
        }

        private static Vector3 Three(string numbers)
        {
            float[] all = numbers.Split(' ').Select(number => float.Parse(number, CultureInfo.InvariantCulture)).ToArray();
            return new Vector3(all[0], all[1], all[2]);
        }

        private static float Part(float value) => value - (float)Math.Floor(value);

        private static float Turned(float from, float to)
        {
            float turned = Math.Abs(from - to) % 360f;
            return Math.Min(turned, 360f - turned);
        }

        private static void Near(Vector3 actual, Vector3 expected, float within = PLACE) =>
            Assert.That(
                Vector3.Distance(actual, expected), Is.LessThanOrEqualTo(within), $"{actual} is not {expected}");
    }
}

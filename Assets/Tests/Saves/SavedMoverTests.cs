using System.Collections.Generic;
using System.Numerics;
using NUnit.Framework;
using Overdue.Levels;

namespace Overdue.Tests
{
    /// <summary>What moves by itself or is switched, but for trains. The level is at its tick 500.</summary>
    internal sealed class SavedMoverTests : SaveTestBase
    {
        private const int WHERE = 1988, FLAGS = 200;

        [TestCase(0, Stage.Away)]
        [TestCase(1, Stage.Home)]
        [TestCase(2, Stage.Leaving)]
        [TestCase(3, Stage.Returning)]
        [TestCase(9, Stage.Home)]
        public void ADoorIsWhereItWas(int written, Stage stage)
        {
            foreach (string name in new[] { "func_door", "func_door_rotating", "func_button", "func_plat" })
            {
                Motion motion = Mover(new WrittenEntity(2, name).Whole(WHERE, written).Next(52.31f));

                Assert.That(motion.Stage, Is.EqualTo(stage), name);
                Assert.That(motion.Due, Is.EqualTo(stage == Stage.Away ? 523 : 0), name);
            }
        }

        [TestCase(0f, 0)]
        [TestCase(0.01f, 1)]
        [TestCase(49.96f, 500)]
        [TestCase(float.NaN, 0)]
        public void WhatIsToHappenHasItsTick(float seconds, long tick) =>
            Assert.That(Mover(new WrittenEntity(2, "func_door").Whole(WHERE, 0).Next(seconds)).Due, Is.EqualTo(tick));

        [Test]
        public void ATurningDoorKnowsToWhichSideItWent()
        {
            var side = new Vector3(0f, -90f, 0f);
            Assert.That(Mover(new WrittenEntity(2, "func_door_rotating").Three(1932, side)).AwayAngles, Is.EqualTo(side));
            Assert.That(Mover(new WrittenEntity(2, "func_door").Three(1932, side)).AwayAngles, Is.EqualTo(Vector3.Zero));
        }

        [TestCase(2, 6.5f)]
        [TestCase(3, 6.5f)]
        [TestCase(1, 0f)]
        public void ALiftGoesOnAsFastAsItWent(int written, float step) => Assert.That(
            Mover(new WrittenEntity(2, "func_plat").Whole(WHERE, written).Float(2004, 6.5f)).Step, Is.EqualTo(step));

        [Test]
        public void AWheelTurnsWhenItTurned()
        {
            Assert.That(Mover(new WrittenEntity(2, "func_rotating")).IsOn, Is.False);
            Assert.That(Mover(new WrittenEntity(2, "func_rotating").Three(1872, new Vector3(0f, 0f, -40f))).IsOn, Is.True);
        }

        [Test]
        public void AZoneRests()
        {
            Assert.That(Mover(new WrittenEntity(2, "trigger_multiple").Next(51f)).Due, Is.EqualTo(510));
            Motion line = Mover(new WrittenEntity(2, "trigger_console").Next(51f));
            Assert.That(line.Due, Is.EqualTo(510));
            Assert.That(line.HasFired, Is.True);
            Assert.That(Mover(new WrittenEntity(2, "trigger_console")).HasFired, Is.False);
        }

        [Test]
        public void AZoneForOnceThatHasGoneOffFeelsNobody()
        {
            Assert.That(OnlyMade(new WrittenEntity(2, "trigger_once").Whole(272, 1).Next(50.1f)).Stops,
                Is.EqualTo(Stops.Nothing));
            Assert.That(OnlyMade(new WrittenEntity(2, "trigger_once").Whole(272, 1)).Stops, Is.EqualTo(Stops.Zone));
        }

        [TestCase("32", 0, true)]
        [TestCase("32", 1, false)]
        [TestCase("40", 2, true)]
        [TestCase("5", 0, null)]
        public void ALampIsLitAsItWas(string style, int flags, bool? isOn)
        {
            Entity lamp = Only(
                new WrittenEntity(2, "light").Whole(FLAGS, flags),
                "classname", "light", "targetname", "lamp", "style", style, "spawnflags", "1");
            Assert.That(lamp.Mover?.IsOn, Is.EqualTo(isOn));
        }

        [TestCase(0, null)]
        [TestCase(1, true)]
        [TestCase(2, false)]
        [TestCase(4, null)]
        [TestCase(5, true)]
        public void ASpeakerIsOnAsItWas(int flags, bool? isOn) =>
            Assert.That(Mover(new WrittenEntity(2, "target_speaker").Whole(FLAGS, flags))?.IsOn, Is.EqualTo(isOn));

        [Test]
        public void AUseThatWaitsComesInTime()
        {
            Entity use = OnlyMade(new WrittenEntity(2, "DelayedUse").Target("gate").Text(758, "It opens.").Next(58.2f));

            Assert.That(use.Mover.Due, Is.EqualTo(582));
            Assert.That(use.Mover.IsOn, Is.True);
            Assert.That(Word(use, "target"), Is.EqualTo("gate"));
            Assert.That(Word(use, "message"), Is.EqualTo("It opens."));
        }

        [Test]
        public void ForAllOthersAnotherPartSaysWhatIsNeeded()
        {
            foreach (string name in new[]
            {
                "crate", "path_corner", "func_wall", "trigger_once", "trigger_changelevel", "trigger_relay", "spew",
                "func_areaportal", "info_player_start",
            })
            {
                Assert.That(Mover(new WrittenEntity(2, name).Next(51f)), Is.Null, name);
            }
        }

        [Test]
        public void PassagesAreOpenWhereADoorIsNotAtHome()
        {
            var map = new SavedMap();
            var entities = new List<WrittenEntity>();
            void Add(WrittenEntity entity, params string[] words)
            {
                map.With(words);
                entities.Add(entity);
            }

            for (int written = 0; written < 4; written++)
            {
                string body = $"*{written % 3 + 1}";
                Add(new WrittenEntity(2 + 2 * written, "func_door").Model(body).Target($"Way{written}").Whole(WHERE, written),
                    "classname", "func_door", "model", body, "target", $"Way{written}");
                Add(new WrittenEntity(3 + 2 * written, "func_areaportal").Named($"way{written}"),
                    "classname", "func_areaportal", "targetname", $"way{written}", "style", $"{written + 10}");
            }

            // One that belongs to no door, and a button, which opens none.
            Add(new WrittenEntity(10, "func_areaportal").Named("shut"),
                "classname", "func_areaportal", "targetname", "shut", "style", "20");
            Add(new WrittenEntity(11, "func_button").Target("shut").Whole(WHERE, 0),
                "classname", "func_button", "target", "shut");

            // One that says no number has 0.
            Add(new WrittenEntity(12, "func_door").Model("*1").Target("plain").Whole(WHERE, 0),
                "classname", "func_door", "model", "*1", "target", "plain");
            Add(new WrittenEntity(13, "func_areaportal").Named("plain"), "classname", "func_areaportal", "targetname", "plain");

            Assert.That(LevelOf(map, entities.ToArray()).OpenPassages, Is.EquivalentTo(new[] { 0, 10, 12, 13 }));
        }

        [Test]
        public void ADoorWithoutATargetOpensNoPassage()
        {
            SavedMap map = new SavedMap().With("classname", "func_door", "model", "*1")
                .With("classname", "func_areaportal", "style", "7");

            Level level = LevelOf(
                map, new WrittenEntity(2, "func_door").Model("*1").Whole(WHERE, 0), new WrittenEntity(3, "func_areaportal"));

            Assert.That(level.OpenPassages, Is.Empty);
        }

        private Motion Mover(WrittenEntity entity) => OnlyMade(entity).Mover;
    }
}

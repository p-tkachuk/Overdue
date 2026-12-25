using System;
using System.Numerics;
using NUnit.Framework;
using Overdue.Levels;

namespace Overdue.Tests
{
    /// <summary>Doors, buttons and lifts, and whatever else is on or off or waits for a time.</summary>
    internal sealed class WrittenMoverTests : WriteTestBase
    {
        private const int WHERE = 1988, NEXT = 1696, TIME = 1772, AT_END = 2024;
        private const float LATER = 50.1f;

        private static readonly Vector3 HOME = new Vector3(10f, 0f, 0f), AWAY = new Vector3(10f, 0f, 40f);

        [TestCase("func_door", Stage.Leaving, 2, 30, 15)]
        [TestCase("func_door", Stage.Returning, 3, 30, 14)]
        [TestCase("func_button", Stage.Leaving, 2, 30, 6)]
        [TestCase("func_button", Stage.Returning, 3, 30, 5)]
        [TestCase("func_plat", Stage.Leaving, 2, 29, 44)]
        [TestCase("func_plat", Stage.Returning, 3, 29, 43)]
        public void WhatIsOnItsWayGoesOnInTheNextTick(string name, Stage stage, int where, int next, int atEnd)
        {
            UnpackedSave.SavedNumbers door = Moved(name, one => one.Mover.Stage = stage);

            Assert.That((door.Whole(WHERE), door.Float(TIME), door.Whole(NEXT), door.Whole(AT_END)),
                Is.EqualTo((where, LATER, next, atEnd)));
        }

        [TestCase("func_door", 16)]
        [TestCase("func_door_rotating", 16)]
        [TestCase("func_button", 7)]
        [TestCase("func_plat", 41)]
        public void WhatIsAwayComesBackInItsTime(string name, int next)
        {
            UnpackedSave.SavedNumbers door = Moved(name, one =>
            {
                one.Mover.Stage = Stage.Away;
                one.Mover.Due = 533;
            });

            Assert.That((door.Whole(WHERE), door.Float(TIME), door.Whole(NEXT)), Is.EqualTo((0, (float)(533 * 0.1), next)));
        }

        [TestCase(Stage.Away, 0)]
        [TestCase(Stage.Home, 1)]
        public void WhatStaysWaitsForNoTime(Stage stage, int where)
        {
            UnpackedSave.SavedNumbers door = Moved("func_door", one => one.Mover.Stage = stage,
                one => one.Whole(WHERE, 2).Next(LATER).Whole(NEXT, 30).Three(1860, Vector3.One).Three(1872, Vector3.One));

            Assert.That((door.Whole(WHERE), door.Float(TIME), door.Whole(NEXT)), Is.EqualTo((where, 0f, 30)));
            Assert.That((door.Three(1860), door.Three(1872)), Is.EqualTo((Vector3.Zero, Vector3.Zero)));
        }

        [TestCase("func_door", Stage.Leaving, 1f, 30f)]
        [TestCase("func_door", Stage.Returning, -1f, 10f)]
        [TestCase("func_button", Stage.Leaving, 1f, 30f)]
        [TestCase("func_plat", Stage.Leaving, -1f, 10f)]
        [TestCase("func_plat", Stage.Returning, 1f, 30f)]
        public void OnItsWayItHasTheRestOfIt(string name, Stage stage, float up, float left)
        {
            UnpackedSave.SavedNumbers door = Moved(name, one =>
            {
                one.Mover.Stage = stage;
                one.PutAt(new Vector3(10f, 0f, 10f), Vector3.Zero);
            });

            Assert.That((door.Three(1992), door.Float(2016)), Is.EqualTo((new Vector3(0f, 0f, up), left)));
        }

        [Test]
        public void WhatIsAtItsEndAlreadyHasNoDirection()
        {
            UnpackedSave.SavedNumbers door = Moved("func_door", one =>
            {
                one.Mover.Stage = Stage.Leaving;
                one.PutAt(AWAY, Vector3.Zero);
            }, one => one.Three(1992, Vector3.One));

            Assert.That((door.Three(1992), door.Float(2016)), Is.EqualTo((Vector3.Zero, 0f)));
        }

        [Test]
        public void ADoorThatHasGoneOnIsWrittenThoughItsStageIsTheSame()
        {
            UnpackedSave.SavedNumbers door = Moved("func_door", one => one.PutAt(new Vector3(10f, 0f, 20f), Vector3.Zero),
                one => one.Whole(WHERE, 2).Next(44f).Whole(NEXT, 31).Three(1860, AWAY));

            Assert.That((door.Whole(WHERE), door.Float(TIME), door.Whole(NEXT), door.Three(1860), door.Float(2016)),
                Is.EqualTo((2, LATER, 30, Vector3.Zero, 20f)));
        }

        [Test]
        public void ADoorOnItsWayThatHasNotMovedStaysAsItIs() =>
            Assert.That(Moved("func_door", one => one.Hum = "a.wav", one => one.Whole(WHERE, 2).Next(44f).Three(1860, AWAY)).Bytes,
                Is.EqualTo(Old));

        [Test]
        public void ALiftGoesOnAsFastAsItWent()
        {
            UnpackedSave.SavedNumbers lift = Moved("func_plat", one =>
            {
                one.Mover.Stage = Stage.Returning;
                one.Mover.Step = 6f;
            }, one => one.Float(1972, 20f).Float(1976, 5f).Float(2012, 3f));

            Assert.That((lift.Float(2004), lift.Float(2008), lift.Float(2012)), Is.EqualTo((6f, 20f, 0f)));
            Assert.That((lift.Three(1860), lift.Float(2020)), Is.EqualTo((new Vector3(0f, 0f, 60f), 50f)));
        }

        [Test]
        public void OnItsWayItIsHeardByTheSoundThatItsBlockNames()
        {
            UnpackedSave.SavedNumbers door = Moved("func_door", one =>
            {
                one.Mover.Stage = Stage.Leaving;
                one.Hum = "whatever.wav";
            }, one => one.Whole(1948, 9).Whole(72, 7).Float(76, 1f).Float(1740, 1f).Float(1744, 5f));

            Assert.That((door.Whole(72), door.Float(76), door.Whole(80), door.Float(84)),
                Is.EqualTo((0, 0f, 9 + 0x6400 + (255 << 16), 5f)));
        }

        [TestCase(Stage.Leaving)]
        [TestCase(Stage.Home)]
        public void WithoutAHumOrAtRestItIsNotHeard(Stage stage)
        {
            UnpackedSave.SavedNumbers door = Moved("func_door", one =>
            {
                one.Mover.Stage = stage;
                one.Hum = stage == Stage.Home ? "a.wav" : null;
            }, one => one.Whole(WHERE, 0).Whole(1948, 9).Whole(72, 7).Float(76, 1f).Whole(80, 7).Float(84, 1f));

            Assert.That((door.Whole(72), door.Float(76), door.Whole(80), door.Float(84)), Is.EqualTo((0, 0f, 0, 0f)));
        }

        [TestCase(true)]
        [TestCase(false)]
        public void ATurningBodyTurnsOrStands(bool isOn)
        {
            UnpackedSave.SavedNumbers body = Moved("func_rotating", one => one.Mover.IsOn = isOn,
                one => one.Three(1884, new Vector3(0f, -1f, 0f)).Float(1724, 40f).Three(1872, isOn ? Vector3.Zero : AWAY));

            Assert.That(body.Three(1872), Is.EqualTo(isOn ? new Vector3(0f, -40f, 0f) : Vector3.Zero));
        }

        [TestCase(520, 52f, 34)]
        [TestCase(499, 0f, 9)]
        [TestCase(0, 0f, 9)]
        public void AZoneThatRestsHasATime(int due, float time, int next)
        {
            UnpackedSave.SavedNumbers zone = Moved("trigger_multiple", one => one.Mover.Due = due, one => one.Next(51f).Whole(NEXT, 9));

            Assert.That((zone.Float(TIME), zone.Whole(NEXT)), Is.EqualTo((time, next)));
        }

        [Test]
        public void AZoneWithALineRemembersTheLeaderWhileItRests()
        {
            UnpackedSave.SavedNumbers zone = Moved("trigger_console", one => one.Mover.Due = 520, one =>
                one.Whole(1648, WrittenEntity.NOBODY));

            Assert.That((zone.Float(TIME), zone.Whole(NEXT), zone.Whole(1648)), Is.EqualTo((52f, 67, 1)));
        }

        [Test]
        public void AZoneWithALineIsReadyAgainWhenItRestsNoMore()
        {
            UnpackedSave.SavedNumbers zone = Moved("trigger_console", one => one.Mover.Due = 0,
                one => one.Next(51f).Whole(NEXT, 67).Whole(1648, 1));

            Assert.That((zone.Float(TIME), zone.Whole(NEXT), zone.Whole(1648)), Is.EqualTo((0f, 0, WrittenEntity.NOBODY)));
        }

        [TestCase(true, 7, 6)]
        [TestCase(false, 6, 7)]
        public void ALampThatIsSwitchedKeepsItsOtherFlags(bool isOn, int before, int after) =>
            Assert.That(Moved("light", one => one.Mover.IsOn = isOn, one => one.Whole(200, before), "style", "40").Whole(200),
                Is.EqualTo(after));

        [TestCase(true, 0x12, 0x11)]
        [TestCase(false, 0x11, 0x12)]
        public void ASoundThatIsSwitchedHasOneOfTwoFlags(bool isOn, int before, int after)
        {
            UnpackedSave.SavedNumbers speaker = Moved("target_speaker", one => one.Mover.IsOn = isOn, one => one.Whole(200, before));

            Assert.That((speaker.Whole(200), speaker.Float(TIME)), Is.EqualTo((after, 0f)));
        }

        [TestCase(true, LATER, 53)]
        [TestCase(false, 0f, 9)]
        public void ASoundWithPausesIsHeardByItself(bool isOn, float time, int next)
        {
            UnpackedSave.SavedNumbers speaker = Moved("target_speaker", one => one.Mover.IsOn = isOn,
                one => one.Whole(200, isOn ? 2 : 1).Next(51f).Whole(NEXT, 9).Float(1760, 3f), "wait", "3");

            Assert.That((speaker.Float(TIME), speaker.Whole(NEXT)), Is.EqualTo((time, next)));
        }

        [Test]
        public void AUseThatWaitsHasItsTime()
        {
            var map = new SavedMap();
            WrittenSave save = new WrittenSave(map).With(new WrittenEntity(2, "DelayedUse").Next(51f).Whole(NEXT, 9));

            UnpackedSave.SavedNumbers waits = Written(map, save, level => level.Find(2).Mover.Due = 555).Entity(2);

            Assert.That((waits.Float(TIME), waits.Whole(NEXT), waits.Text(1398)), Is.EqualTo((55.5f, 9, "DelayedUse")));
        }

        [Test]
        public void ATimeIsATenthOfTheTickAsExactAsItCanBe()
        {
            const int DUE = 7013;

            Assert.That(Moved("trigger_multiple", one => one.Mover.Due = DUE).Float(TIME), Is.EqualTo((float)(DUE * 0.1)));
        }

        // Something at home whose way goes up by 40.
        private UnpackedSave.SavedNumbers Moved(string name, Action<Entity> change, Action<WrittenEntity> write = null,
            params string[] words)
        {
            WrittenEntity entity = new WrittenEntity(2, name).At(10f, 0f, 0f).Whole(WHERE, 1).Three(1896, HOME).Three(1920, AWAY)
                .Float(1972, 20f).Float(1976, 5f).Whole(272, name.StartsWith("func_") ? 3 : 1);
            write?.Invoke(entity);
            string[] all = new string[words.Length + 2];
            (all[0], all[1]) = ("classname", name);
            words.CopyTo(all, 2);
            return Changed(entity, change, all);
        }
    }
}

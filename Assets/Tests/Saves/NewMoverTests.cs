using System;
using System.Linq;
using System.Numerics;
using NUnit.Framework;
using Overdue.Levels;

namespace Overdue.Tests
{
    /// <summary>The new blocks of what moves by itself: its way, its speed, and how it stands.</summary>
    internal sealed class NewMoverTests : NewTestBase
    {
        private static readonly Vector3 LOW = new Vector3(-1f, -1f, -1f), HIGH = new Vector3(65f, 9f, 97f);

        // The ends of its way in the order in which most have them.
        private static readonly int[] WAY = { 1836, 1848, 1884, 1896, 1908, 1920, 1932 };

        [Test]
        public void ADoorSlidesByItsSizeLessALip() => IsAt(Door(), Vector3.Zero, new Vector3(0f, 88f, 0f) * (2f / 88f), Vector3.UnitY, 2f);

        [Test]
        public void ADoorCanGoUpFromWhereItIsDrawn()
        {
            var origin = new Vector3(10f, 20f, 30f);

            IsAt(Door("angle", "-1", "lip", "4", "origin", "10 20 30"), origin, origin + new Vector3(0f, 0f, 94f), Vector3.UnitZ, 94f);
        }

        [Test]
        public void ADoorThatBeginsOpenIsAtHomeThere() =>
            IsAt(Door("angle", "-2", "spawnflags", "1"), new Vector3(0f, 0f, -90f), Vector3.Zero, -Vector3.UnitZ, 90f);

        [Test]
        public void ADoorHasThisWhenItsWordsSayNothing()
        {
            UnpackedSave.SavedNumbers door = Door();

            Assert.That((door.Whole(204), door.Whole(1692), door.Whole(1696), door.Whole(1700), door.Whole(1704), door.Float(1772)),
                Is.EqualTo((2, 12, 33, 0, 17, 0f)));
            Assert.That(Floats(door, 1724, 1728, 1732, 1968, 1972, 1976), Is.All.EqualTo(100f));
            Assert.That((door.Whole(252), door.Float(1760), door.Float(1984), door.Whole(1988), door.Whole(1668), door.Whole(1664)),
                Is.EqualTo((2, 3f, 3f, 1, 2, NOBODY)));
        }

        [Test]
        public void ADoorHasWhatItsWordsSay()
        {
            UnpackedSave.SavedNumbers door = Door("speed", "40", "wait", "-1", "dmg", "9", "targetname", "gate", "message", "Shut");

            Assert.That(Floats(door, 1724, 1728, 1732, 1968, 1972, 1976), Is.All.EqualTo(40f));
            Assert.That((door.Whole(252), door.Float(1760), door.Float(1984), door.Whole(1700)), Is.EqualTo((9, -1f, -1f, 18)));
        }

        [Test]
        public void ADoorCanGetFasterAndSlowerInItsOwnWay()
        {
            UnpackedSave.SavedNumbers door = Door("speed", "40", "accel", "10", "decel", "20");

            Assert.That(Floats(door, 1724, 1728, 1732, 1968, 1972, 1976), Is.EqualTo(new[] { 40f, 10f, 20f, 10f, 40f, 20f }));
        }

        [Test]
        public void ADoorThatIsToldSoMakesNoSoundOnItsWay()
        {
            UnpackedSave.SavedNumbers door = Door("noise", "a.wav;b.wav", "noise2", "c.wav", "sounds", "1");

            Assert.That(new[] { 216, 1944, 1948, 1956 }.Select(door.Whole), Is.EqualTo(new[] { 1, 0, 0, 0 }));
        }

        [TestCase("targetname")]
        [TestCase("message")]
        public void OnlyWithANameAndAMessageADoorIsTouched(string word) => Assert.That(Door(word, "gate").Whole(1700), Is.Zero);

        [TestCase("0", null, 0f, 90f, 0f, 90f)]
        [TestCase("2", "50", 0f, -50f, 0f, 50f)]
        [TestCase("64", "30", 0f, 0f, 30f, 30f)]
        [TestCase("128", "-30", -30f, 0f, 0f, -30f)]
        [TestCase("192", "30", 0f, 0f, 30f, 30f)]
        public void ADoorTurnsAboutOneAxis(string flags, string distance, float pitch, float yaw, float roll, float way)
        {
            var away = new Vector3(pitch, yaw, roll);

            UnpackedSave.SavedNumbers door = Turning(away, default, flags, distance);

            Assert.That(WAY.Select(door.Three), Is.EqualTo(new[]
            {
                Vector3.Zero, away, away / way, new Vector3(1f, 2f, 3f), Vector3.Zero, new Vector3(1f, 2f, 3f), away,
            }));
            Assert.That((door.Float(1980), door.Float(1984), door.Whole(1704), door.Whole(1988)), Is.EqualTo((way, 3f, 17, 1)));
        }

        [Test]
        public void ATurningDoorThatBeginsOpenIsAtHomeThere()
        {
            var home = new Vector3(0f, 70f, 0f);

            UnpackedSave.SavedNumbers door = Turning(Vector3.Zero, home, "1", "70");

            Assert.That((door.Three(136), door.Three(1836), door.Three(1848), door.Three(1884), door.Three(1908), door.Three(1932)),
                Is.EqualTo((home, home, Vector3.Zero, -Vector3.UnitY, home, Vector3.Zero)));
        }

        [Test]
        public void ATurningDoorThatOpenedToItsOtherSideSaysSo()
        {
            var away = new Vector3(0f, -90f, 0f);

            UnpackedSave.SavedNumbers door = Made(one =>
            {
                one.PutAt(default, away);
                one.Mover = new Motion { Stage = Stage.Away, AwayAngles = away, Due = 520 };
            }, "classname", "func_door_rotating", "spawnflags", "256");

            Assert.That((door.Three(1848), door.Three(1932), door.Whole(1988), door.Whole(1696), door.Float(1772)),
                Is.EqualTo((new Vector3(0f, 90f, 0f), away, 0, 16, 52f)));
        }

        [Test]
        public void ADoorOnItsWayGoesOnToTheEndThatItsBlockHas()
        {
            UnpackedSave.SavedNumbers door = Made(one =>
            {
                Box(one);
                one.PutAt(new Vector3(0f, 0f, 30f), default);
                one.Mover = new Motion { Stage = Stage.Leaving };
                one.Hum = "b.wav";
            }, "classname", "func_door", "angle", "-1", "noise", "a.wav;b.wav;c.wav");

            Assert.That((door.Whole(1988), door.Whole(1696), door.Float(1772), door.Three(1992), door.Float(2016), door.Whole(2024)),
                Is.EqualTo((2, 30, NEXT, Vector3.UnitZ, 60f, 15)));
            Assert.That((door.Whole(72), door.Whole(80) & 0xFFFF), Is.EqualTo((0, 0x6402)));
        }

        [Test]
        public void ADoorHasTheNumbersOfItsSounds()
        {
            UnpackedSave.SavedNumbers door = Door("noise", "a.wav;b.wav;A.wav", "noise2", "c.wav");

            Assert.That(new[] { 1944, 1948, 1952, 1956, 1960, 1964, 256 }.Select(door.Whole),
                Is.EqualTo(new[] { 1, 2, 1, 3, 0, 0, 0 }));
        }

        [Test]
        public void DoorsOfATeamKnowEachOther()
        {
            UnpackedSave written = Written(level =>
            {
                Box(Add(level, "classname", "func_door", "team", "gate", "angle", "-1"));
                Box(Add(level, "classname", "func_door", "team", "Gate", "angle", "-1"));
                Box(Add(level, "classname", "func_door", "team", "gate", "angle", "-1"));
                Box(Add(level, "classname", "func_door_rotating", "team", "gate"));
            });

            Assert.That(Enumerable.Range(2, 4).Select(number => written.Entity(number))
                .Select(door => (door.Whole(1668), door.Whole(1664), door.Whole(208))), Is.EqualTo(new[]
            {
                (2, 4, 0), (3, NOBODY, 0), (2, 5, 0x400), (2, NOBODY, 0x400),
            }));
        }

        [Test]
        public void DoorsOfATeamTakeTheSameTime()
        {
            // Their ways are 90, 45 and 60 long, and the first goes 30 in a second: 45 of them take 1.5 seconds.
            UnpackedSave written = Written(level =>
            {
                Box(Add(level, "classname", "func_door", "team", "gate", "angle", "-1", "speed", "30"));
                Box(Add(level, "classname", "func_door", "team", "gate", "angle", "-1", "lip", "53", "speed", "500"));
                Box(Add(level, "classname", "func_door_rotating", "team", "gate", "distance", "-60"));
            });

            Assert.That(Enumerable.Range(2, 3).SelectMany(number => Floats(written.Entity(number), 1968, 1972, 1976)),
                Is.EqualTo(new[] { 60f, 60f, 60f, 30f, 30f, 30f, 40f, 40f, 40f }).Within(0.0001f));
            Assert.That(Enumerable.Range(2, 3).Select(number => written.Entity(number).Float(1724)), Is.EqualTo(new[] { 30f, 500f, 100f }));
        }

        [Test]
        public void InATeamWhatIsNotTheSpeedChangesByAsMuchAsTheSpeed()
        {
            // Their ways are 90 and 45 long, and the first goes 30 in a second: both take 1.5 seconds, at 60 and 30.
            UnpackedSave written = Written(level =>
            {
                Box(Add(level, "classname", "func_door", "team", "gate", "angle", "-1", "speed", "30", "accel", "15"));
                Box(Add(level, "classname", "func_door", "team", "gate", "angle", "-1", "lip", "53", "speed", "500", "decel", "250"));
            });

            Assert.That(Enumerable.Range(2, 2).SelectMany(number => Floats(written.Entity(number), 1968, 1972, 1976)),
                Is.EqualTo(new[] { 30f, 60f, 60f, 30f, 30f, 15f }).Within(0.0001f));
            Assert.That(Enumerable.Range(2, 2).SelectMany(number => Floats(written.Entity(number), 1728, 1732)),
                Is.EqualTo(new[] { 15f, 30f, 500f, 250f }));
        }

        [Test]
        public void ATeamWithOneThatGoesNowhereKeepsItsSpeeds()
        {
            UnpackedSave written = Written(level =>
            {
                Box(Add(level, "classname", "func_door", "team", "gate", "angle", "-1", "speed", "30"));
                Box(Add(level, "classname", "func_door", "team", "gate", "angle", "-1", "lip", "98", "speed", "50"));
            });

            Assert.That((written.Entity(2).Float(1972), written.Entity(3).Float(1972)), Is.EqualTo((30f, 50f)));
        }

        [Test]
        public void AButtonIsLikeADoorAndYetNot()
        {
            UnpackedSave.SavedNumbers button = Made(Box, "classname", "func_button", "angle", "-2", "spawnflags", "1");

            IsAt(button, Vector3.Zero, new Vector3(0f, 0f, -94f), -Vector3.UnitZ, 0f);
            Assert.That((button.Whole(204), button.Whole(196), button.Whole(100), button.Whole(1692), button.Whole(1696),
                button.Whole(1700), button.Whole(1704)), Is.EqualTo((3, 0x2030003, 0x400, 0, 0, 9, 8)));
            Assert.That((button.Float(1724), button.Float(1972), button.Float(1760), button.Whole(252), button.Whole(1668),
                button.Whole(1988)), Is.EqualTo((40f, 40f, 3f, 0, NOBODY, 1)));
        }

        [Test]
        public void AButtonWithANameIsNotTouched() =>
            Assert.That(Made(Box, "classname", "func_button", "targetname", "bell").Whole(1700), Is.Zero);

        [Test]
        public void ALiftAndItsZoneNameEachOther()
        {
            UnpackedSave written = Written(level =>
            {
                Entity lift = Add(level, "classname", "func_plat", "height", "89", "origin", "1 2 3");
                lift.PutAt(new Vector3(1f, 2f, -86f), default);
                lift.Mover = new Motion();
                Add(level, "classname", "lift_zone").Stops = Stops.Zone;
            });

            UnpackedSave.SavedNumbers lift = written.Entity(2), zone = written.Entity(3);
            Assert.That((lift.Whole(1660), zone.Whole(1660), zone.Text(1398), zone.Whole(272)), Is.EqualTo((3, 2, "noclass", 1)));
            Assert.That((lift.Whole(204), lift.Whole(1692), lift.Whole(1696), lift.Whole(1704), lift.Whole(1988), lift.Whole(252)),
                Is.EqualTo((2, 40, 0, 45, 1, 2)));
            Vector3 up = new Vector3(1f, 2f, 3f), down = new Vector3(1f, 2f, -86f);
            Assert.That(WAY.Select(lift.Three), Is.EqualTo(new[]
            {
                up, down, Vector3.Zero, up, Vector3.Zero, down, Vector3.Zero,
            }));
            Assert.That(Floats(lift, 1724, 1728, 1732, 1968, 1972, 1976, 1980), Is.EqualTo(new[] { 20f, 5f, 5f, 5f, 20f, 5f, 0f }));
        }

        [Test]
        public void ALiftGoesATenthOfItsWord()
        {
            UnpackedSave.SavedNumbers lift = Made(one => one.Mover = new Motion(), "classname", "func_plat", "height", "9", "speed", "150");

            Assert.That((lift.Float(1724), lift.Float(1972)), Is.EqualTo((15f, 15f)));
        }

        [Test]
        public void ALiftGetsFasterAndSlowerByATenthOfItsWords()
        {
            UnpackedSave.SavedNumbers lift = Made(Box, "classname", "func_plat", "height", "9", "accel", "30", "decel", "70");

            Assert.That(Floats(lift, 1728, 1732, 1968, 1976), Is.EqualTo(new[] { 3f, 7f, 3f, 7f }));
        }

        [TestCase(null, -90f)]
        [TestCase("18", -80f)]
        public void ALiftWithoutAHeightGoesDownByItsOwnLessALip(string lip, float down)
        {
            UnpackedSave.SavedNumbers lift = Made(
                Box, lip == null ? new[] { "classname", "func_plat" } : new[] { "classname", "func_plat", "lip", lip });

            Assert.That(lift.Three(1848), Is.EqualTo(new Vector3(0f, 0f, down)));
        }

        [TestCase("0", false, 2, 0, 0)]
        [TestCase("32", false, 3, 0, 0)]
        [TestCase("64", false, 2, 0x1000, 0)]
        [TestCase("128", false, 2, 0x2000, 0)]
        [TestCase("16", false, 2, 0, 0)]
        [TestCase("17", true, 2, 0, 48)]
        [TestCase("1", true, 2, 0, 0)]
        public void ATurningBodyHasItsFlagsInItsNumbers(string flags, bool isOn, int moves, int bits, int touched)
        {
            UnpackedSave.SavedNumbers wheel = Made(
                one => one.Mover = new Motion { IsOn = isOn }, "classname", "func_rotating", "spawnflags", flags);

            Assert.That((wheel.Whole(204), wheel.Whole(100) & 0x3000, wheel.Whole(1700)), Is.EqualTo((moves, bits, touched)));
        }

        [TestCase("0", null, 2f, 0f, 0f, 0f, 0f, 0f)]
        [TestCase("1", "50", 2f, 0f, 1f, 0f, 50f, 0f)]
        [TestCase("7", "50", 2f, 0f, 0f, -1f, 0f, -50f)]
        [TestCase("9", null, 2f, 1f, 0f, 0f, 0f, 0f)]
        public void ATurningBodyTurnsWhenItIsOn(
            string flags, string speed, float hurts, float x, float y, float z, float yaw, float roll)
        {
            bool isOn = speed != null;
            UnpackedSave.SavedNumbers wheel = Made(one => one.Mover = new Motion { IsOn = isOn },
                isOn ? new[] { "classname", "func_rotating", "spawnflags", flags, "speed", speed }
                    : new[] { "classname", "func_rotating", "spawnflags", flags });

            Assert.That((wheel.Three(1884), wheel.Three(1872), wheel.Float(1724), wheel.Whole(252)),
                Is.EqualTo((flags == "0" ? Vector3.UnitY : new Vector3(x, y, z), new Vector3(0f, yaw, roll), isOn ? 50f : 100f, (int)hurts)));
        }

        [TestCase("0", null, 100)]
        [TestCase("0", "7", 7)]
        [TestCase("4", "7", 0)]
        public void ATrainAtTheEndOfItsWayDoesNothing(string flags, string dmg, int hurts)
        {
            UnpackedSave.SavedNumbers train = Made(one => one.Mover = new Motion(), new[]
            {
                "classname", "func_train", "target", "one", "spawnflags", flags, "noise", "b.wav;c.wav",
                "noise2", "d.wav",
            }.Concat(dmg == null ? new string[0] : new[] { "dmg", dmg }).ToArray());

            Assert.That((train.Text(998), train.Whole(1644), train.Whole(1680), train.Whole(1696), train.Float(1772), train.Whole(252)),
                Is.EqualTo(("", NOBODY, NOBODY, 0, 0f, hurts)));
            Assert.That(Floats(train, 1724, 1968, 1972, 1976), Is.All.EqualTo(100f));
            Assert.That(new[] { 1944, 1948, 1952, 1956 }.Select(train.Whole), Is.EqualTo(new[] { 1, 2, 0, 0 }));
        }

        [Test]
        public void ATrainThatWasSetGoingForGoodAndHasArrivedIsNotOnAnyMore() => Assert.That(
            Made(one => one.Mover = new Motion(), "classname", "func_train", "target", "one", "spawnflags", "1").Whole(200), Is.Zero);

        [Test]
        public void ATrainOnItsWayGoesOn()
        {
            UnpackedSave written = Written(level =>
            {
                Entity corner = Add(level, "classname", "path_corner", "targetname", "one", "target", "two", "wait", "4");
                corner.PutAt(new Vector3(100f, 0f, 0f), default);
                Entity train = Add(level, "classname", "func_train", "target", "none", "speed", "50");
                train.Mover = new Motion { IsOn = true, Corner = corner };
            });

            UnpackedSave.SavedNumbers train = written.Entity(3);
            Assert.That((train.Whole(200), train.Whole(1644), train.Text(998), train.Whole(1680), train.Float(1984)),
                Is.EqualTo((1, 2, "two", 2, 4f)));
            Assert.That((train.Whole(1696), train.Float(1772), train.Three(1992), train.Float(2016), train.Whole(2024)),
                Is.EqualTo((30, NEXT, Vector3.UnitX, 100f, 58)));
        }

        private static float[] Floats(UnpackedSave.SavedNumbers one, params int[] places) => places.Select(one.Float).ToArray();

        private static void Box(Entity one)
        {
            one.Lowest = LOW;
            one.Highest = HIGH;
            one.Stops = Stops.Body;
            one.Mover = new Motion();
        }

        private static void IsAt(UnpackedSave.SavedNumbers one, Vector3 home, Vector3 other, Vector3 way, float length)
        {
            Vector3[] wanted = { home, other, way, home, Vector3.Zero, other, Vector3.Zero };
            Assert.That(WAY.Select((at, index) => Vector3.Distance(one.Three(at), wanted[index])), Is.All.LessThan(0.0001f));
            Assert.That(one.Float(1980), Is.EqualTo(length).Within(0.0001f));
        }

        // One that goes 2 units along Y when it is told nothing else.
        private UnpackedSave.SavedNumbers Door(params string[] words) => Made(
            Box, new[] { "classname", "func_door" }.Concat(words.Contains("angle") ? words : words.Concat(new[] { "angle", "90" }))
                .ToArray());

        private UnpackedSave.SavedNumbers Turning(Vector3 away, Vector3 now, string flags, string distance) => Made(
            one =>
            {
                one.PutAt(new Vector3(1f, 2f, 3f), now);
                one.Mover = new Motion { AwayAngles = away };
            },
            new[] { "classname", "func_door_rotating", "origin", "1 2 3", "spawnflags", flags }
                .Concat(distance == null ? new string[0] : new[] { "distance", distance }).ToArray());
    }
}

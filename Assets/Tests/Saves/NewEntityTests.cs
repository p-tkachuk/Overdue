using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using NUnit.Framework;
using Overdue.Levels;
using Overdue.Models;

namespace Overdue.Tests
{
    /// <summary>Who gets a new block, what every one of them has, and the words in it.</summary>
    internal sealed class NewEntityTests : NewTestBase
    {
        private static readonly Vector3 PLACE = new Vector3(100f, 200f, 300f), LOW = new Vector3(-8f, -9f, 0f),
            HIGH = new Vector3(8f, 9f, 32f);

        [Test]
        public void WhatWasMadeSinceStandsAmongTheOthersByItsNumber()
        {
            var map = new SavedMap();
            WrittenSave save = new WrittenSave(map).With(new WrittenEntity(4, "crate"));

            UnpackedSave written = Written(map, save, level =>
            {
                Add(level, "classname", "character");
                Add(level, "classname", "crate");
            });

            Assert.That(written.Entities, Is.EqualTo(new[] { 0, 1, 4, 5, 6 }));
            Assert.That((written.Entity(5).Bytes.Length, written.Walk(5).Bytes.Length, written.Walk(6)), Is.EqualTo((2204, 436,
                (UnpackedSave.SavedNumbers)null)));
        }

        [TestCase(5, 6)]
        [TestCase(6, 6)]
        [TestCase(40, 40)]
        public void NobodyHasANumberFromWhichOnNobodyIsLookedAt(int before, int after)
        {
            var map = new SavedMap();
            WrittenSave save = new WrittenSave(map).With(new WrittenEntity(4, "crate"));
            save.Between.Add((WrittenSave.GAME, 0, BitConverter.GetBytes(before)));

            UnpackedSave written = Written(map, save, level => Add(level, "classname", "crate"));

            Assert.That((written.Entities.Max(), written.Find(WrittenSave.GAME, 0).Whole(0)), Is.EqualTo((5, after)));
        }

        [Test]
        public void WhatSomebodyHoldsIsLeftOut()
        {
            UnpackedSave written = Written(level =>
            {
                Add(level, "classname", "crate").Look.SeenWith = level.Leader;
                Add(level, "classname", "crate");
            });

            Assert.That(written.Entities, Is.EqualTo(new[] { 0, 1, 3 }));
        }

        [Test]
        public void WhatAScriptMadeIsLeftOut()
        {
            UnpackedSave written = Written(level =>
            {
                Add(level, "classname", "crate").IsOfScript = true;
                Add(level, "classname", "crate");
            });

            Assert.That(written.Entities, Is.EqualTo(new[] { 0, 1, 3 }));
        }

        [Test]
        public void WhoHasANumberWithoutRoomIsLeftOut()
        {
            var crate = new Dictionary<string, string> { ["classname"] = "crate" };

            UnpackedSave written = Written(level =>
            {
                level.Add(2047, crate, Parts.Kinds.Find("crate"));
                level.Add(2048, crate, Parts.Kinds.Find("crate"));
            });

            Assert.That(written.Entities, Is.EqualTo(new[] { 0, 1, 2047 }));
        }

        [Test]
        public void WhatHasABlockIsWrittenAlsoWhenSomebodyHoldsIt()
        {
            SavedMap map = new SavedMap().With("classname", "crate");

            UnpackedSave written = Written(
                map, new WrittenSave(map).With(new WrittenEntity(2, "crate")), level => level.Find(2).Look.SeenWith = level.Leader);

            Assert.That(written.Entities, Is.EqualTo(new[] { 0, 1, 2 }));
        }

        [Test]
        public void NothingIsKeptOfANewBlock()
        {
            var map = new SavedMap();
            Saves.ISaves saves = SavesUnderTest.Create(Parts);
            Saves.ISave read = saves.Read(new WrittenSave(map).File());
            Level level = read.Level(map);
            Entity crate = Add(level, "classname", "crate");

            byte[] first = saves.Write(read.Story(), level, "Once");
            Assert.That((crate.Unread, level.Unread.Count), Is.EqualTo(((byte[])null, read.Level(map).Unread.Count)));
            crate.PutAt(PLACE, default);
            var second = new UnpackedSave(saves.Write(read.Story(), level, "Twice"));

            Assert.That((new UnpackedSave(first).Entity(2).Three(124), second.Entity(2).Three(124)), Is.EqualTo((Vector3.Zero, PLACE)));
        }

        [Test]
        public void ASimpleThingHasThisAndNothingElse()
        {
            UnpackedSave.SavedNumbers crate = Made(one =>
            {
                one.PutAt(PLACE, new Vector3(1f, 2f, 3f));
                one.Lowest = LOW;
                one.Highest = HIGH;
                one.Stops = Stops.Box;
            }, "classname", "crate");

            var wanted = new WrittenEntity(2, "").Three(112, Vector3.One).At(100f, 200f, 300f).Three(136, new Vector3(1f, 2f, 3f))
                .Three(148, PLACE).Three(172, PLACE).Whole(100, int.MinValue).Whole(264, 1).Whole(272, 2).Whole(436, 'a' + 256)
                .Whole(1688, 65536).Three(1776, LOW).Three(1788, HIGH).Three(1800, PLACE + LOW - Vector3.One)
                .Three(1812, PLACE + HIGH + Vector3.One).Three(1824, new Vector3(16f, 18f, 32f));
            foreach (int at in Enumerable.Range(0, 12))
            {
                wanted.Whole(1640 + 4 * at, NOBODY);
            }

            Assert.That(crate.Text(1398), Is.EqualTo("crate"));
            Assert.That(crate.Changed(wanted.Bytes).Where(at => at < 1396 || at >= 1480), Is.Empty);
        }

        [Test]
        public void ATurnedBodyHasASpaceToAllSides()
        {
            UnpackedSave.SavedNumbers wall = Made(one =>
            {
                one.PutAt(PLACE, new Vector3(0f, 45f, 0f));
                one.Lowest = LOW;
                one.Highest = HIGH;
                one.Look.Body = 3;
                one.Stops = Stops.Body;
            }, "classname", "func_wall", "model", "*3");

            Assert.That((wall.Text(1318), wall.Whole(272), wall.Three(1800), wall.Three(1812)),
                Is.EqualTo(("*3", 3, PLACE - new Vector3(33f), PLACE + new Vector3(33f))));
        }

        [Test]
        public void ItsKindGivesItsClass() =>
            Assert.That(Made("classname", "rUnNeR").Text(1398), Is.EqualTo("Runner"));

        [TestCase("sequence", 276)]
        [TestCase("wsequence", 356)]
        [TestCase("touchconsole", 438)]
        [TestCase("map", 678)]
        [TestCase("message", 758)]
        [TestCase("killtarget", 838)]
        [TestCase("battlegroupname", 918)]
        [TestCase("target", 998)]
        [TestCase("command", 998)]
        [TestCase("targetname", 1078)]
        [TestCase("pathtarget", 1158)]
        [TestCase("pathanim", 1238)]
        [TestCase("team", 1478)]
        [TestCase("envmap", 1558)]
        public void ATextHasItsField(string word, int at) =>
            Assert.That(Made("classname", "info_player_start", word, "some text").Text(at), Is.EqualTo("some text"));

        [Test]
        public void ATargetComesBeforeALine() =>
            Assert.That(Made("classname", "trigger_console", "command", "line", "target", "exit").Text(998), Is.EqualTo("exit"));

        [TestCase("spawnflags", "17", 200)]
        [TestCase("style", "33", 212)]
        [TestCase("count", "3", 220)]
        [TestCase("gridsize", "32", 220)]
        [TestCase("dmg", "7", 252)]
        [TestCase("lowest", "-90.8", 252)]
        [TestCase("particleflags", "4129", 260)]
        [TestCase("particle_disable", "1", 268)]
        [TestCase("lighting", "2", 16)]
        public void AWholeNumberHasItsPlace(string word, string value, int at) =>
            Assert.That(Made("classname", "info_player_start", word, value).Whole(at), Is.EqualTo((int)float.Parse(value)));

        [TestCase("speed", 1724)]
        [TestCase("volume", 1740)]
        [TestCase("attenuation", 1744)]
        [TestCase("wait", 1760)]
        [TestCase("delay", 1764)]
        [TestCase("random", 1768)]
        [TestCase("norandom", 1768)]
        public void ANumberHasItsPlace(string word, int at) =>
            Assert.That(Made("classname", "info_player_start", word, "2.5").Float(at), Is.EqualTo(2.5f));

        [TestCase("100", "400", "0", 400.25f)]
        [TestCase("100", "400.9", "1", -400.25f)]
        [TestCase("1", "900", "0", 900.01f)]
        [TestCase("500", "400", "0", 400.99f)]
        [TestCase("0", "400", "0", 2f)]
        [TestCase("100", "0", "0", 2f)]
        public void WhereASoundBeginsToGetLostAndWhereItIsLost(string least, string most, string isFlat, float number) =>
            Assert.That(Made("classname", "info_player_start", "attenuation", "2", "min", least, "max", most, "force_2d", isFlat)
                .Float(1744), Is.EqualTo(number).Within(0.001f));

        [Test]
        public void OneWithoutAKindLooksAsItsWordsSay()
        {
            UnpackedSave.SavedNumbers spew = Made(
                "classname", "info_player_start", "rgb", ".5 .25 1", "newscaling", "1", "scale", "2 3 4", "offset",
                "5 6 7");

            Assert.That((spew.Whole(16), spew.Three(48), spew.Whole(104), spew.Three(112), spew.Three(160)),
                Is.EqualTo((-1, new Vector3(0.5f, 0.25f, 1f), 0x4000000, new Vector3(2f, 3f, 4f), new Vector3(5f, 6f, 7f))));
        }

        [Test]
        public void AColorCanBeWrittenInThreeWords() =>
            Assert.That(Made("classname", "info_player_start", "g", ".5", "b", "1").Three(48), Is.EqualTo(new Vector3(0f, 0.5f, 1f)));

        [Test]
        public void OneWithAKindLooksAsItDoesNow()
        {
            UnpackedSave.SavedNumbers crate = Made(one =>
            {
                one.Look.Model = "models/box.mda";
                one.Look.Scale = new Vector3(2f, 3f, 4f);
                one.Look.Lighting = new Lighting(5, Vector3.UnitX, null);
                one.Look.IsHidden = true;
                one.IsEmpty = true;
                one.Animation.Ask(new Act("talk_b", ActKind.Loop));
            }, "classname", "crate", "rgb", "9 9 9", "scale", "9 9 9", "lighting", "9", "newscaling", "1", "offset", "9 9 9", "model",
                "models/other.mda");

            Assert.That((crate.Whole(16), crate.Three(48), crate.Whole(104), crate.Three(112), crate.Three(160)),
                Is.EqualTo((5, Vector3.UnitX, 0, new Vector3(2f, 3f, 4f), Vector3.Zero)));
            Assert.That((crate.Text(1318), crate.Whole(192), crate.Whole(208)), Is.EqualTo(("models/box.mda", 1, 0x20000)));
            Assert.That((crate.Byte(2124), crate.Byte(2125), crate.Byte(2126), crate.Short(2128)), Is.EqualTo((3, 4, (int)'b', (short)5)));
        }

        [Test]
        public void ItsWaitIsNotComparedWithTheWordAgain() => Assert.That(
            Made("classname", "trigger_once", "wait", "4").Float(1760), Is.EqualTo(-1f));

        [Test]
        public void WhatHasABlockStaysAsItWasBesideSomethingNew()
        {
            SavedMap map = new SavedMap().With("classname", "trigger_once", "wait", "4");

            UnpackedSave written = Written(
                map, new WrittenSave(map).With(new WrittenEntity(2, "trigger_once").Float(1760, 2f)), level => Add(level, "classname",
                    "crate"));

            Assert.That(written.Entity(2).Bytes, Is.EqualTo(Old));
        }

        [Test]
        public void AnotherLeaderIsNamedInAllBlocks()
        {
            var map = new SavedMap();
            var save = new WrittenSave(map);
            save.Leader.Whole(1708, 1);

            UnpackedSave written = Written(map, save, level => level.Leader = Add(level, "classname", "member"));

            Assert.That(new[] { 0, 1, 2 }.Select(number => written.Entity(number).Whole(1708)), Is.EqualTo(new[] { 0, 0, 1 }));
        }

        [Test]
        public void WhoLedAlreadyIsNotNamedAgain()
        {
            var map = new SavedMap();
            var save = new WrittenSave(map);
            save.Leader.Whole(1708, 5);

            UnpackedSave written = Written(map, save, level => Add(level, "classname", "member"));

            Assert.That((written.Entity(1).Whole(1708), written.Entity(2).Whole(1708)), Is.EqualTo((5, 0)));
        }

        [Test]
        public void AnOlderSaveCountsWhatHappensInAnotherWay()
        {
            var map = new SavedMap();
            var save = new WrittenSave(map);
            save.Between.Add((UnpackedSave.GAME, 5, new byte[40]));

            UnpackedSave written = Written(map, save, level =>
            {
                Add(level, "classname", "crate");
                Add(level, "classname", "flyer", "target", "exit");
                Add(level, "classname", "path_corner");
                Add(level, "classname", "waiting_use").Mover = new Motion { Due = NOW + 9 };
            });

            Assert.That(Enumerable.Range(2, 4).Select(number => What(written.Entity(number))), Is.EqualTo(new[]
            {
                (-1, -1, -1, -1), (-1, 54, 67, -1), (-1, -1, 27, -1), (-1, 64, -1, -1),
            }));
        }

        private static (int, int, int, int) What(UnpackedSave.SavedNumbers one) =>
            (one.Whole(1692), one.Whole(1696), one.Whole(1700), one.Whole(1704));
    }
}

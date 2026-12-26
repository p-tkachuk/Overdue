using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using NUnit.Framework;
using Overdue.Collision;
using Overdue.Levels;
using Overdue.Maps;
using Overdue.Models;

namespace Overdue.Tests
{
    /// <summary>Where an entity is, what it stops and what it looks like, in its block.</summary>
    internal sealed class WrittenEntityTests : WriteTestBase
    {
        private static readonly Vector3 PLACE = new Vector3(100f, 200f, 300f);

        [Test]
        public void ItsPlaceIsWrittenWhereverItStood()
        {
            UnpackedSave.SavedNumbers crate = ChangedCrate(one => one.PutAt(PLACE, one.Angles), one => Standing(one));

            Assert.That((crate.Three(124), crate.Three(148), crate.Three(172)), Is.EqualTo((PLACE, PLACE, PLACE)));
            Assert.That((crate.Three(1800), crate.Three(1812)),
                Is.EqualTo((PLACE - new Vector3(9f, 9f, 1f), PLACE + new Vector3(9f, 9f, 33f))));
        }

        [Test]
        public void AThirdPlaceOfAnotherKindStays()
        {
            UnpackedSave.SavedNumbers crate = ChangedCrate(
                one => one.PutAt(PLACE, one.Angles), one => Standing(one.At(1f, 1f, 1f)));

            Assert.That((crate.Three(124), crate.Three(172)), Is.EqualTo((PLACE, Vector3.Zero)));
        }

        [Test]
        public void WhatHasNoSpaceGetsNone()
        {
            UnpackedSave.SavedNumbers crate = ChangedCrate(one =>
            {
                one.PutAt(PLACE, one.Angles);
                one.Highest = Vector3.One;
            });

            Assert.That((crate.Three(1800), crate.Three(1812)), Is.EqualTo((Vector3.Zero, Vector3.Zero)));
        }

        [Test]
        public void AnotherBoxHasItsSizeAndItsSpace()
        {
            UnpackedSave.SavedNumbers crate = ChangedCrate(one => one.Lowest = new Vector3(-20f, -8f, -4f), one =>
                Standing(one.At(1f, 2f, 3f)));

            Assert.That((crate.Three(1776), crate.Three(1788), crate.Three(1824)),
                Is.EqualTo((new Vector3(-20f, -8f, -4f), new Vector3(8f, 8f, 32f), new Vector3(28f, 16f, 36f))));
            Assert.That((crate.Three(1800), crate.Three(1812)), Is.EqualTo((new Vector3(-20f, -7f, -2f), new Vector3(10f, 11f, 36f))));
        }

        [Test]
        public void ATurnedBodyHasSpaceToAllSides()
        {
            UnpackedSave.SavedNumbers door = Changed(
                Standing(new WrittenEntity(2, "func_wall").At(1f, 2f, 3f).Whole(272, 3)), one =>
                    one.PutAt(one.Place, new Vector3(0f, 45f, 0f)),
                "classname", "func_wall");

            Assert.That((door.Three(1800), door.Three(1812)), Is.EqualTo((new Vector3(-32f, -31f, -30f), new Vector3(34f, 35f, 36f))));
        }

        [Test]
        public void TheSpaceOfAnotherThatTurnsStays()
        {
            UnpackedSave.SavedNumbers crate = ChangedCrate(one => one.PutAt(one.Place, new Vector3(0f, 45f, 0f)), one => Standing(one));

            Assert.That(crate.Changed(Old), Is.EqualTo(new[] { 140 }));
        }

        [TestCase(Stops.Nothing, 0)]
        [TestCase(Stops.Zone, 1)]
        [TestCase(Stops.Body, 3)]
        public void WhatItStopsIsWritten(Stops stops, int number) =>
            Assert.That(ChangedCrate(one => one.Stops = stops, one => one.Whole(272, 2)).Whole(272), Is.EqualTo(number));

        [TestCase("trigger_multiple", 0, Stops.Zone, 35)]
        [TestCase("trigger_once", 0, Stops.Zone, 35)]
        [TestCase("trigger_once", 1, Stops.Nothing, 69)]
        [TestCase("trigger_changelevel", 0, Stops.Zone, 69)]
        public void AZoneThatWasSwitchedOnGoesOffWhenItIsUsed(string name, int before, Stops now, int use) =>
            Assert.That(Changed(new WrittenEntity(2, name).Whole(272, before).Whole(1704, 69), one => one.Stops = now, "classname", name)
                .Whole(1704), Is.EqualTo(use));

        [Test]
        public void AnOlderSaveCountsWhatComesNextInAnotherWay()
        {
            SavedMap map = new SavedMap().With("classname", "trigger_once").With("classname", "func_wall")
                .With("classname", "trigger_multiple").With("classname", "target_speaker", "wait", "3");
            WrittenSave save = new WrittenSave(map).With(
                new WrittenEntity(2, "trigger_once").Whole(1704, 9), new WrittenEntity(3, "func_wall").Whole(272, 3).Whole(1704, 9),
                new WrittenEntity(4, "trigger_multiple"), new WrittenEntity(5, "target_speaker").Whole(200, 2).Float(1760, 3f));
            save.Between.Add((UnpackedSave.GAME, 5, new byte[40]));

            UnpackedSave written = Written(map, save, level =>
            {
                level.Find(2).Stops = Stops.Zone;
                level.Find(3).Stops = Stops.Nothing;
                level.Find(4).Mover.Due = level.Ticks + 4;
                level.Find(5).Mover.IsOn = true;
            });

            Assert.That((written.Entity(2).Whole(1704), written.Entity(3).Whole(1704), written.Entity(4).Whole(1696),
                written.Entity(5).Whole(1696)), Is.EqualTo((16, -1, 61, 13)));
        }

        [TestCase(1, 0)]
        [TestCase(3, 9)]
        [TestCase(4, 9)]
        public void AWallThatHasGoneForGoodCannotBeUsed(int flags, int use) =>
            Assert.That(Changed(new WrittenEntity(2, "func_wall").Whole(272, 3).Whole(200, flags).Whole(1704, 9),
                one => one.Stops = Stops.Nothing, "classname", "func_wall").Whole(1704), Is.EqualTo(use));

        [Test]
        public void AVelocityIsWrittenForTheLeaderAlone()
        {
            var map = new SavedMap();
            UnpackedSave written = Written(map, new WrittenSave(map).With(new WrittenEntity(2, "crate").Three(1860, PLACE)), level =>
            {
                level.Leader.Velocity = Vector3.One;
                level.Find(2).Velocity = Vector3.One;
            });

            Assert.That((written.Entity(1).Three(1860), written.Entity(2).Three(1860)), Is.EqualTo((Vector3.One, PLACE)));
        }

        [TestCase(0x4008, true, 0x20008)]
        [TestCase(0x20008, false, 0x4008)]
        public void WhatIsEmptyIsSoInTheSave(int before, bool isEmpty, int after) =>
            Assert.That(ChangedCrate(one => one.IsEmpty = isEmpty, one => one.Whole(208, before)).Whole(208), Is.EqualTo(after));

        [Test]
        public void HowItIsSeenThroughIsWritten()
        {
            UnpackedSave.SavedNumbers crate = ChangedCrate(one =>
            {
                one.Look.Alpha = 0.25f;
                one.Look.Drift = new Vector2(3f, 4f);
                one.Look.Blend = Blend.Adds;
            });

            Assert.That((crate.Float(60), crate.Float(64), crate.Float(68), crate.Byte(186)), Is.EqualTo((0.25f, 3f, 4f, 1)));
        }

        [Test]
        public void WhatCoversSaysSoAndWhatAddsStays()
        {
            Assert.That(ChangedCrate(one => one.Look.Blend = Blend.Covers, one => one.Whole(184, 0x50000)).Bytes[186], Is.Zero);
            Assert.That(ChangedCrate(one => one.Look.Alpha = 0.5f, one => one.Whole(184, 0x50000)).Bytes[186], Is.EqualTo(5));
        }

        [Test]
        public void WhoIsHiddenGetsTheBit() =>
            Assert.That(ChangedCrate(one => one.Look.IsHidden = true, one => one.Whole(192, 4)).Whole(192), Is.EqualTo(5));

        [Test]
        public void WhoIsSeenAgainLosesBothBits()
        {
            UnpackedSave.SavedNumbers crate = ChangedCrate(one => one.Look.IsHidden = false, one => one.Whole(192, 5).Whole(104, 0x2003));

            Assert.That((crate.Whole(192), crate.Whole(104)), Is.EqualTo((4, 3)));
        }

        [Test]
        public void ItsScaleItsOffsetAndItsLightingAreWritten()
        {
            UnpackedSave.SavedNumbers crate = ChangedCrate(one =>
            {
                one.Look.Scale = new Vector3(2f, 3f, 4f);
                one.Look.ScalesWhole = true;
                one.Look.Offset = PLACE;
                one.Look.Lighting = new Lighting(500, Vector3.One / 2f, null);
            }, one => one.Whole(104, 0x10));

            Assert.That((crate.Three(112), crate.Three(160), crate.Whole(16), crate.Three(48), crate.Whole(104)),
                Is.EqualTo((new Vector3(2f, 3f, 4f), PLACE, 500, Vector3.One / 2f, 0x4000010)));
        }

        [TestCase(true, 0x810)]
        [TestCase(false, 0x10)]
        public void OnlyTheLampOfTheWorldIsWritten(bool isTheWorlds, int bits)
        {
            SavedMap map = new SavedMap().With("classname", "crate");
            var save = new WrittenSave(map).With(new WrittenEntity(2, "crate").Whole(104, 0x10));

            UnpackedSave written = Written(map, save, level => level.Find(2).Look.Lighting =
                new Lighting(Lighting.BY_MAP, Vector3.Zero, isTheWorlds ? level.Lamp : new Lamp(Vector3.One, Vector3.One)));

            Assert.That(written.Entity(2).Whole(104), Is.EqualTo(bits));
        }

        [Test]
        public void ALampThatIsTakenAwayLosesItsBit() =>
            Assert.That(ChangedCrate(one => one.Look.Lighting = new Lighting(1, Vector3.Zero, null), one =>
                one.Whole(16, 1).Whole(104, 0x810))
                .Whole(104), Is.EqualTo(0x10));

        [Test]
        public void OneWithoutAKindKeepsWhatItsBlockSaysOfThem()
        {
            UnpackedSave.SavedNumbers light = Changed(new WrittenEntity(2, "light").Three(112, PLACE).Model("lamp.md2"), one =>
            {
                one.Look.Scale = Vector3.One * 2f;
                one.Look.Model = "other.md2";
            }, "classname", "light");

            Assert.That(light.Bytes, Is.EqualTo(Old));
        }

        [TestCase("models/box.md2!OPEN", "models/box.md2!OPEN")]
        [TestCase(null, "")]
        public void ItsModelIsWrittenAndNothingIsLeftBehindIt(string model, string text)
        {
            byte[] field = ChangedCrate(one => one.Look.Model = model, one => one.Model("models/a_long_name/of_a_crate/crate.mda")).Bytes
                .Skip(1318).Take(80).ToArray();

            Assert.That(UnpackedSave.SavedNumbers.TextIn(field, 0, 80), Is.EqualTo(text));
            Assert.That(field.Skip(text.Length), Has.All.Zero);
        }

        [Test]
        public void AnotherKindIsAnotherClass()
        {
            var map = new SavedMap();

            UnpackedSave written = Written(map, new WrittenSave(map), level => level.Leader.Kind = Parts.Kinds.Find("character"));

            Assert.That(written.Entity(1).Text(1398), Is.EqualTo("character"));
        }

        [Test]
        public void OnlyWhatHasChangedIsWritten()
        {
            UnpackedSave.SavedNumbers crate = ChangedCrate(one => one.Look.Alpha = 0.5f, one =>
                one.At(float.NaN, 1f, 2f).Float(64, float.NaN)
                .Whole(272, 9).Three(1800, PLACE).Text(276, "talk"));

            Assert.That(crate.Changed(Old), Is.EqualTo(new[] { 60 }));
        }

        [Test]
        public void ItsWordsAreInTheirFields()
        {
            var keys = new (int At, string Key)[]
            {
                (276, "sequence"), (356, "wsequence"), (438, "touchconsole"), (678, "map"), (758, "message"), (838, "killtarget"),
                (918, "battlegroupname"), (998, "target"), (1078, "targetname"), (1158, "pathtarget"), (1238, "pathanim"), (1478, "team"),
            };
            var words = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase) { ["classname"] = "crate" };
            foreach ((_, string key) in keys)
            {
                words[key.ToUpperInvariant()] = "a " + key;
            }

            UnpackedSave.SavedNumbers crate = Rewritten(new WrittenEntity(2, "crate").Text(758, "an old one"), words);

            Assert.That(keys.Select(one => crate.Text(one.At)), Is.EqualTo(keys.Select(one => "a " + one.Key)));
        }

        [Test]
        public void AWordThatIsTooLongIsCutAndOneThatIsGoneIsEmpty()
        {
            UnpackedSave.SavedNumbers crate = Rewritten(new WrittenEntity(2, "crate").Text(276, "an old one").Text(1478, "blue"),
                new Dictionary<string, string> { ["classname"] = "crate", ["sequence"] = new string('n', 100) });

            Assert.That((crate.Text(276), crate.Bytes[355], crate.Text(1478)), Is.EqualTo((new string('n', 79), (byte)0, "")));
        }

        [TestCase("func_wall", null, "open gate", "open gate")]
        [TestCase("func_wall", "gate", "open gate", "gate")]
        [TestCase("func_train", "gate", null, "corner7")]
        public void TheFieldOfTheTargetIsSharedWithTheCommand(string name, string target, string command, string wanted)
        {
            var words = new Dictionary<string, string> { ["classname"] = name };
            foreach ((string key, string word) in new[] { ("target", target), ("command", command) }.Where(one => one.Item2 != null))
            {
                words[key] = word;
            }

            Assert.That(Rewritten(new WrittenEntity(2, name).Target("corner7"), words).Text(998), Is.EqualTo(wanted));
        }

        [Test]
        public void ACommandDoesNotTakeThePlaceOfATargetThatIsGone()
        {
            var entity = new WrittenEntity(2, "func_wall");

            Assert.That(Changed(entity, one => one.PutAt(Vector3.One, default), "classname", "func_wall", "target", "gate", "command",
                "open gate").Text(998), Is.Empty);
        }

        [TestCase("2.5", 2.5f)]
        [TestCase("4.0004", 4f)]
        [TestCase("0", 4f)]
        [TestCase("-1", -1f)]
        public void ItsPauseIsWrittenWhenItIsAnotherOne(string wait, float wanted) =>
            Assert.That(Rewritten(new WrittenEntity(2, "crate").Float(1760, 4f),
                new Dictionary<string, string> { ["classname"] = "crate", ["wait"] = wait }).Float(1760), Is.EqualTo(wanted));

        // An entity never gets other words, so the level is made anew, with the blocks of the old one.
        private UnpackedSave.SavedNumbers Rewritten(WrittenEntity entity, IReadOnlyDictionary<string, string> words)
        {
            var map = new SavedMap();
            WrittenSave save = new WrittenSave(map).With(entity);
            Saves.ISaves saves = SavesUnderTest.Create(Parts);
            Level read = saves.Read(save.File()).Level(map);
            var level = new Level(map) { Ticks = read.Ticks, Lamp = read.Lamp, Music = read.Music };
            foreach (byte[] block in read.Unread)
            {
                level.Unread.Add(block);
            }

            foreach (Entity one in read.Entities)
            {
                Entity made = level.Add(one.Number, one.Number == 2 ? words : one.Words, one.Kind);
                made.Unread = one.Unread;
                made.PutAt(one.Place, one.Angles);
                made.Look.Scale = one.Look.Scale;
                made.Mover = one.Mover;
                made.Stops = one.Stops;
            }

            level.Leader = level.Find(1);
            return new UnpackedSave(saves.Write(new Stories.Story(), level, "Later")).Entity(2);
        }

        // Gives it a box, and some space in the map.
        private static WrittenEntity Standing(WrittenEntity entity) => entity.Three(1776, new Vector3(-8f, -8f, 0f))
            .Three(1788, new Vector3(8f, 8f, 32f)).Three(1800, Vector3.One);
    }
}

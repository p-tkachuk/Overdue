using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Overdue.Levels;

namespace Overdue.Tests
{
    /// <summary>The words of an entity: those of its thing in the map, and what the save lays over them.</summary>
    internal sealed class SavedWordTests : SaveTestBase
    {
        [Test]
        public void AThingOfTheMapHasItsWordsByKeysInAnyCase()
        {
            Entity door = Only(
                new WrittenEntity(2, "func_door").Model("*1"),
                "Classname", "FUNC_door", "model", "*1", "Speed", "250", "noise", "a.wav");

            Assert.That(Word(door, "SPEED"), Is.EqualTo("250"));
            Assert.That(Word(door, "classname"), Is.EqualTo("FUNC_door"));
            Assert.That(Word(door, "model"), Is.EqualTo("*1"));
        }

        [Test]
        public void TheWorldKeepsTheWordsOfTheMap()
        {
            var map = new SavedMap("message", "Harbour", "sky", "dusk");
            var save = new WrittenSave(map);
            save.World.Text(758, "Another");

            Assert.That(Read(save).Level(map).Find(0).Words, Is.EquivalentTo(map.Things[0]));
        }

        [TestCase(276, "sequence")]
        [TestCase(356, "wsequence")]
        [TestCase(438, "touchconsole")]
        [TestCase(678, "map")]
        [TestCase(758, "message")]
        [TestCase(838, "killtarget")]
        [TestCase(918, "battlegroupname")]
        [TestCase(998, "target")]
        [TestCase(1078, "targetname")]
        [TestCase(1158, "pathtarget")]
        [TestCase(1238, "pathanim")]
        [TestCase(1478, "team")]
        public void WhatTheSaveSaysCountsMore(int at, string key)
        {
            var words = new[] { "classname", "crate", key, "before", "other", "stays" };

            Entity changed = Only(new WrittenEntity(2, "crate").Text(at, "now"), words);
            Entity taken = Only(new WrittenEntity(2, "crate"), words);
            Entity added = Only(new WrittenEntity(2, "crate").Text(at, "now"), "classname", "crate");

            Assert.That(Word(changed, key), Is.EqualTo("now"));
            Assert.That(Word(changed, "other"), Is.EqualTo("stays"));
            Assert.That(taken.Words.ContainsKey(key), Is.False);
            Assert.That(Word(added, key), Is.EqualTo("now"));
        }

        [Test]
        public void ALineOfTheConsoleStandsWhereATargetDoes()
        {
            Entity zone = Only(
                new WrittenEntity(2, "trigger_console").Target("set light 2"),
                "classname", "trigger_console", "command", "set light 1");

            Assert.That(Word(zone, "command"), Is.EqualTo("set light 2"));
            Assert.That(Word(zone, "target"), Is.Null);
        }

        [Test]
        public void ATrainKeepsTheFirstCornerOfItsWay()
        {
            Entity train = Only(
                new WrittenEntity(2, "func_train").Model("*1").Target("third"),
                "classname", "func_train", "model", "*1", "target", "first");
            Assert.That(Word(train, "target"), Is.EqualTo("first"));
        }

        [TestCase("5", 0.2f, 0.2)]
        [TestCase("5", 0.0000625f, 0.0000625)]
        [TestCase("5", 5.0005f, 5)]
        [TestCase("-1", -1f, -1)]
        [TestCase("0", 3f, 0)]
        public void APauseCanBeAnotherOne(string wait, float now, double expected)
        {
            Entity zone = Only(
                new WrittenEntity(2, "trigger_multiple").Float(1760, now), "classname", "trigger_multiple", "wait", wait);

            Assert.That(Basics.LeadingNumber.Of(Word(zone, "wait")), Is.EqualTo(expected).Within(0.000001));
        }

        [Test]
        public void APauseThatTheMapDoesNotNameIsNotNamed()
        {
            Entity door = Only(new WrittenEntity(2, "func_door").Float(1760, 3f), "classname", "func_door");
            Assert.That(Word(door, "wait"), Is.Null);
        }

        [Test]
        public void WhatTheMapDoesNotHaveHasOnlyTheWordsOfTheSave()
        {
            Entity made = OnlyMade(new WrittenEntity(2, "crate").Model("models/crate.md2").Named("box").Text(276, "1:2"));

            Assert.That(made.Words, Is.EquivalentTo(new Dictionary<string, string>
            {
                ["classname"] = "crate", ["model"] = "models/crate.md2", ["targetname"] = "box", ["sequence"] = "1:2",
            }));
            Assert.That(Word(made, "TargetName"), Is.EqualTo("box"));
        }

        [TestCase("noclass", "lift_zone")]
        [TestCase("DelayedUse", "waiting_use")]
        public void TwoClassesAreCalledOtherwiseHere(string saved, string here) =>
            Assert.That(Word(OnlyMade(new WrittenEntity(2, saved)), "classname"), Is.EqualTo(here));

        [Test]
        public void ALoopOfTheMapIsForgottenWhenTheSaveKnowsOfNone()
        {
            Entity clerk = Only(new WrittenEntity(2, "character"), "classname", "character", "default_anim", "talk_b");

            Assert.That(clerk.Animation.IsAsked, Is.False);
            Assert.That(clerk.Animation.Own, Is.EqualTo("amb_a"));
            Assert.That(Word(clerk, "default_anim"), Is.EqualTo("talk_b"));
        }

        [Test]
        public void ThingsThatWereNotThereAreLeftOut()
        {
            var map = new SavedMap();
            foreach (string mark in new[] { "a", "b", "c", "d", "e" })
            {
                map.With("classname", mark == "b" || mark == "d" ? "character" : "crate", "mark", mark, "targetname", mark);
            }

            // Neither "a" nor "d" were there when the level was entered.
            Level level = LevelOf(
                map, new WrittenEntity(2, "character").Named("b"), new WrittenEntity(3, "crate").Named("c"),
                new WrittenEntity(4, "crate").Named("e"));

            Assert.That(MarksOf(level), Is.EqualTo(new[] { "b", "c", "e" }));
        }

        [Test]
        public void ANameThatWasTakenAwayDoesNotMatter()
        {
            var map = new SavedMap().With("classname", "crate", "targetname", "first", "mark", "a")
                .With("classname", "crate", "targetname", "second", "mark", "b").With("classname", "crate", "mark", "c");
            Level level = LevelOf(
                map, new WrittenEntity(2, "crate"), new WrittenEntity(3, "crate").Named("other"),
                new WrittenEntity(4, "crate"));

            Assert.That(MarksOf(level), Is.EqualTo(new[] { "a", "b", "c" }));
        }

        [Test]
        public void NumbersSayHowManyThingsAreBetween()
        {
            // Four that are all alike. One of the two in the middle is gone, or both are.
            var map = new SavedMap();
            for (int index = 0; index < 4; index++)
            {
                map.With("classname", "crate", "mark", index.ToString());
            }

            Assert.That(MarksOf(LevelOf(map, new WrittenEntity(2, "crate"), new WrittenEntity(5, "crate"))),
                Is.EqualTo(new[] { "0", "3" }));
            Assert.That(MarksOf(LevelOf(
                    map, new WrittenEntity(2, "crate"), new WrittenEntity(4, "crate"), new WrittenEntity(5, "crate"))),
                Is.EqualTo(new[] { "0", "2", "3" }));
        }

        [Test]
        public void ALiftCountsTwice()
        {
            var map = new SavedMap().With("classname", "crate", "mark", "a").With("classname", "func_plat", "model", "*1")
                .With("classname", "crate", "mark", "b").With("classname", "crate", "mark", "c");
            Level level = LevelOf(
                map, new WrittenEntity(3, "func_plat").Model("*1"), new WrittenEntity(4, "noclass"),
                new WrittenEntity(6, "crate"));

            Assert.That(MarksOf(level), Is.EqualTo(new[] { null, null, "c" }));
            Assert.That(Word(level.Find(4), "classname"), Is.EqualTo("lift_zone"));
        }

        [Test]
        public void AmongThoseAlikeNamesAndPlacesDecide()
        {
            var map = new SavedMap();
            for (int index = 0; index < 5; index++)
            {
                map.With("classname", "crate", "origin", $"{index * 100} 0 0", "targetname", "box", "mark", index.ToString());
            }

            map.With("classname", "crate", "targetname", "Lid", "mark", "lid").With("classname", "crate", "mark", "last");
            Level level = LevelOf(
                map, new WrittenEntity(2, "crate").Named("box").At(101f, 0f, -60f),
                new WrittenEntity(3, "crate").Named("box").At(300f, 0f, 0f),
                new WrittenEntity(4, "crate").Named("LID").At(300f, 7f, 0f));

            Assert.That(MarksOf(level), Is.EqualTo(new[] { "1", "3", "lid" }));
        }

        [Test]
        public void MoreThatFindTheirThingCountMoreThanNamesAndPlaces()
        {
            var map = new SavedMap().With("classname", "crate", "mark", "a")
                .With("classname", "crate", "origin", "50 0 0", "targetname", "box", "mark", "b");
            Level level = LevelOf(
                map, new WrittenEntity(2, "crate").Named("box").At(50f, 0f, 0f), new WrittenEntity(3, "crate"));

            Assert.That(MarksOf(level), Is.EqualTo(new[] { "a", "b" }));
        }

        [Test]
        public void ABodyIsAlwaysThatOfTheSameThing()
        {
            var map = new SavedMap().With("classname", "func_wall", "model", "*2", "targetname", "gate", "mark", "a")
                .With("classname", "func_wall", "model", "*1", "mark", "b");
            Level level = LevelOf(map, new WrittenEntity(2, "func_wall").Model("*1").Named("gate"));

            Assert.That(MarksOf(level), Is.EqualTo(new[] { "b" }));
        }

        [Test]
        public void WhatWasMadeCanHaveALowNumber()
        {
            var map = new SavedMap().With("classname", "crate", "mark", "a").With("classname", "character", "mark", "b")
                .With("classname", "crate", "mark", "c");
            Level level = LevelOf(
                map, new WrittenEntity(2, "scavenger"), new WrittenEntity(3, "character"), new WrittenEntity(4, "crate"),
                new WrittenEntity(5, "crate"));

            Assert.That(MarksOf(level), Is.EqualTo(new[] { null, "b", "c", null }));
        }

        [Test]
        public void ManyThingsAreNoTrouble()
        {
            const int MANY = 1300;
            var map = new SavedMap();
            for (int index = 0; index < MANY; index++)
            {
                map.With("classname", index % 3 == 0 ? "crate" : "path_corner", "mark", index.ToString());
            }

            Level level = LevelOf(map, Enumerable.Range(0, MANY).Where(index => index % 7 != 3)
                .Select(index => new WrittenEntity(index + 2, index % 3 == 0 ? "crate" : "path_corner")).ToArray());

            Assert.That(MarksOf(level), Is.EqualTo(
                Enumerable.Range(0, MANY).Where(index => index % 7 != 3).Select(index => index.ToString())));
        }

        // The word that no save has, of all that are neither the world nor the leader.
        private static string[] MarksOf(Level level) =>
            level.Entities.Where(one => one.Number > 1).Select(one => Word(one, "mark")).ToArray();
    }
}

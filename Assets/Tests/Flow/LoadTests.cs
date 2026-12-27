using System.Collections.Generic;
using NUnit.Framework;
using Overdue.Flow;

namespace Overdue.Tests
{
    /// <summary>A saved game goes on, and a new one begins (section 5 of the spec).</summary>
    public sealed class LoadTests
    {
        private static readonly byte[] BROKEN = { 1, 2, 3 };

        [TestCase("12", FlowStage.USER + "/anoxsave12")]
        [TestCase("anoxsave12", FlowStage.USER + "/anoxsave12")]
        [TestCase("12b", FlowStage.USER + "/12b")]
        [TestCase("other/12", "other/anoxsave12")]
        [TestCase("other/evening", "other/evening")]
        public void ASaveIsFoundByItsName(string name, string path)
        {
            using var stage = new FlowStage();
            stage.Install(path);

            Assert.That(stage.Flow.Load(name), Is.True);

            Journey journey = stage.Flow.Take();
            Assert.That(journey?.Save?.Comment, Is.EqualTo("comment of " + path));
            Assert.That(journey.MapName, Is.EqualTo("hall"));
            Assert.That(journey.Entry, Is.Null);
        }

        [Test]
        public void OursComesBeforeTheGames()
        {
            using var stage = new FlowStage();
            stage.Install("other/anoxsave1");
            stage.Write("save/other/anoxsave1.sav", FlowSaves.FileOf("yard", "ours"));

            stage.Flow.Load("other/1", "");

            Journey journey = stage.Flow.Take();
            Assert.That(journey?.Save?.Comment, Is.EqualTo("ours"));
            Assert.That(journey.Entry, Is.Null);
        }

        [Test]
        public void WhatIsNotThereOrBrokenLeadsNowhere()
        {
            using var stage = new FlowStage();
            stage.Files.All["save/other/anoxsave1.sav"] = BROKEN;
            stage.Install("other/anoxsave2");
            stage.Write("save/other/anoxsave2.sav", BROKEN);

            Assert.That(stage.Flow.Load("other/1"), Is.False);
            Assert.That(stage.Flow.Load("other/2"), Is.False);
            Assert.That(stage.Flow.Load("other/3"), Is.False);

            Assert.That(stage.Flow.Take(), Is.Null);
            Assert.That(stage.Log, Is.Not.Empty);
        }

        [Test]
        public void ASaveThatAnotherProgramHasOpenLeadsNowhere()
        {
            using var stage = new FlowStage();
            stage.Install("other/anoxsave1");
            stage.Write("save/other/anoxsave1.sav", FlowSaves.FileOf("yard", "ours"));

            using (stage.Occupy("save/other/anoxsave1.sav"))
            {
                Assert.That(stage.Flow.Load("other/1"), Is.False);
            }

            Assert.That(stage.Flow.Take(), Is.Null);
            Assert.That(stage.Log, Is.Not.Empty);
        }

        [Test]
        public void AnotherUserHasSavesOfHisOwn()
        {
            using var stage = new FlowStage();
            stage.Install(FlowStage.USER + "/anoxsave1");
            stage.Install("another/anoxsave1");

            stage.User = "another";
            stage.Flow.Load("1");
            stage.Flow.Save(2);

            Assert.That(stage.Flow.Take()?.Save?.Comment, Is.EqualTo("comment of another/anoxsave1"));
            Assert.That(stage.Written(), Is.EqualTo(new[] { "save/another/anoxsave2.sav" }));
        }

        [TestCase(Difficulty.Easy, "4:0001")]
        [TestCase(Difficulty.Normal, "4:0002")]
        [TestCase(Difficulty.Hard, "4:0003")]
        public void ANewGameIsASaveWithAnEntry(Difficulty difficulty, string entry)
        {
            using var stage = new FlowStage();
            stage.Install("global/anoxsave999");

            Assert.That(stage.Flow.BeginNewGame(difficulty), Is.True);

            Journey journey = stage.Flow.Take();
            Assert.That(journey?.Save?.Comment, Is.EqualTo("comment of global/anoxsave999"));
            Assert.That(journey.Entry, Is.EqualTo(entry));
        }

        [Test]
        public void WithoutThatSaveThereIsNoNewGame()
        {
            using var stage = new FlowStage();

            Assert.That(stage.Flow.BeginNewGame(Difficulty.Easy), Is.False);

            Assert.That(stage.Flow.Take(), Is.Null);
        }

        [Test]
        public void ASaveBringsTheKeysOfItsStory()
        {
            using var stage = new FlowStage();
            stage.Keys.Bind(3, "jump");
            // What he has chosen a key for stays where it is now: he has changed his mind since.
            stage.Saves.Keys = new IReadOnlyList<string>[] { new[] { "invoke 1:1", "+Hide", "+walk", "" } };
            Load(stage);
            Assert.That(stage.Keys.Restores, Is.Zero, "Not before the journey is taken.");

            stage.Flow.Take();

            Assert.That(stage.Keys.Restores, Is.EqualTo(1));
            Assert.That(stage.Keys.Sets, Is.EqualTo(new[] { new[] { "invoke 1:1", "+turn", "menu", "map" } }));
        }

        [Test]
        public void TheFurtherSetsAreJustAsInTheSave()
        {
            using var stage = new FlowStage();
            stage.Saves.Keys = new IReadOnlyList<string>[]
            {
                new[] { "", "", "", "a" }, new[] { "+turn", "", "b", "" }, new[] { "", "c", "", "" },
            };
            Load(stage);

            stage.Flow.Take();

            Assert.That(stage.Keys.Sets, Is.EqualTo(new[]
            {
                new[] { "+walk", "+turn", "menu", "a" }, new[] { "+turn", "", "b", "" }, new[] { "", "c", "", "" },
            }));
        }

        [Test]
        public void ASaveWithoutKeysGivesBackThePlayers()
        {
            using var stage = new FlowStage();
            stage.Keys.Bind(3, "jump");
            Load(stage);

            stage.Flow.Take();

            Assert.That(stage.Keys.Sets, Is.EqualTo(new[] { new[] { "+walk", "+turn", "menu", "map" } }));
        }

        [Test]
        public void OnTheWayToAMapTheKeysStay()
        {
            using var stage = new FlowStage();
            stage.Flow.Go("hall", null);
            Load(stage);

            stage.Flow.Take();

            Assert.That(stage.Keys.Restores, Is.Zero);
        }

        private static void Load(FlowStage stage)
        {
            stage.Install("other/anoxsave1");
            Assert.That(stage.Flow.Load("other/1"), Is.True);
        }
    }
}

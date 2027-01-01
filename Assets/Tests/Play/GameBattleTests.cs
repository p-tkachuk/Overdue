using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Numerics;
using System.Threading;
using NUnit.Framework;
using Overdue.Basics;
using Overdue.Collision;
using Overdue.Holding;
using Overdue.Levels;
using Overdue.Play;
using Overdue.Showing;
using Overdue.Stories;

namespace Overdue.Tests
{
    /// <summary>
    /// A battle in the whole game: a line begins it, the leader goes to his spot, the keys are its own while it lasts,
    /// and all is as before when it is over or its level is left.
    /// </summary>
    public sealed class GameBattleTests
    {
        private const float FRAME = 0.05f;
        private static readonly Vector3 SPOT = new Vector3(200f, 0f, 0f);

        private MadeUpFiles files;
        private Parts parts;
        private Game game;
        private Entity rat;

        [SetUp]
        public void MakeGame()
        {
            files = new MadeUpFiles();
            files.All["gameflow/room.ape"] = new DialogFile()
                .Switch("1:1", Command.Set("begun", 1)).Switch("1:2", Command.Set("won", 1))
                .Switch("1:3", Command.Line("battle_removefrombattle 3"))
                .Switch("1:4", Command.Line("setplayercurrenthp Boots 500")).Bytes();
            files.All["objects/people.gdb"] = GameText.ENCODING.GetBytes(
                "#object Global_Default_Values\n{\n\ttimed_effect_period int 5000\n}\n"
                + "#npc Boots\n{\n\tclassname string \"character_boots\"\n}\n"
                + "#monster Rat\n{\n\tclassname string \"monster_rat\"\n}\n");
            files.All["battle/room/room1/room1.bed"] = Layout(
                "classname info_battle_manager/uid 9/event_globalwin 1:2",
                "classname info_battle_posp/uid 1/message start1/origin 200 0 0",
                "classname info_battle_posp/uid 2/message nest/origin 200 200 0",
                "classname Rat/uid 3/targetname nest/battlegroupname rats/origin 200 220 0");
            files.All["graphics/mouse_cursor.tga"] = MadeUpPictures.Tga(2, 1, 1, 24, 0, 0, 255);
            files.All["maps/hall.bsp"] = new MadeUpMap
            {
                Things = "{ \"classname\" \"worldspawn\" }"
                    + "{ \"classname\" \"info_player_start\" \"origin\" \"8 16 24\" }",
            }.ToFile();
            files.All["models/entity.dat"] = GameText.ENCODING.GetBytes(string.Concat(
                new[] { "character_boots", "character_boots_com", "monster_rat" }.Select(name =>
                    MadeUpTable.Line(name, "char", box: "-12|-12|0|12|12|64", gait: "60|180", speed: "6") + "\r\n")));
            parts = MadeUpParts.Of(files, _ => { });
            game = new Game(parts, null);
            var story = new Story();
            story.Party.Members.Add(new Member("Boots") { Health = 50f, MostHealth = 50f });
            story.Party.Leader = story.Party.Members[0];
            game.Begin(story);
            EnterRoom();
        }

        [TearDown]
        public void LetGo() => parts.Dispose();

        [Test]
        public void ItTakesTheLeaderToHisSpotAndTheKeysAreItsOwn()
        {
            Pass(0.5f);
            parts.Console.Add("battlestart 1");
            Pass(4f);

            Assert.That(
                new[] { Things.Keys, Things.Pointer, Things.Leader, Things.View }.Select(game.Holds.Of),
                Is.All.EqualTo(Holder.Battle));
            Assert.That(Flat(game.Level.Leader.Place - SPOT), Is.LessThan(5f));
            Assert.That(game.Shown.Cutouts, Is.Not.Empty);

            Pass(0.2f, new KeyChange("ESCAPE", true), new KeyChange("ESCAPE", false));
            Assert.That(game.Holds.Of(Things.Keys), Is.EqualTo(Holder.Battle), "no menu opens");
        }

        [Test]
        public void ItsPointerIsSeenBesideTheScreen()
        {
            Pass(0.5f);
            parts.Console.Add("battlestart 1");
            Pass(4f);
            var beside = new Vector2(-50f, 100f);
            game.Frame(new FrameInput(FRAME, pointerPlace: beside));

            Cutout[] there = game.Shown.Cutouts.Where(one => one.First.Place == beside).ToArray();
            Assert.That(there, Has.Length.EqualTo(1));
            Assert.That(there[0].IsFree);
        }

        [Test]
        public void AllIsAsBeforeWhenItIsWonAndThePagesAreClosed()
        {
            Pass(0.5f);
            parts.Console.Add("battlestart 1");
            Pass(4f);
            parts.Console.Add("invoke 1:3");
            Pass(4f);
            Assert.That(game.Level.Entities, Has.No.Member(rat));
            Assert.That(game.Holds.Of(Things.Keys), Is.EqualTo(Holder.Battle), "the pages have them");
            Assert.That(game.Story.Variables.Number("won"), Is.Zero);

            for (int page = 0; page < 3; page++)
            {
                Pass(1f, new KeyChange("MOUSE1", true), new KeyChange("MOUSE1", false));
            }

            Assert.That(
                new[] { Things.Keys, Things.Pointer, Things.Leader, Things.View }.Select(game.Holds.Of),
                Is.All.EqualTo(Holder.Walking));
            Assert.That(game.Story.Variables.Number("won"), Is.EqualTo(1));
            Assert.That(game.Story.Fought, Has.Count.EqualTo(1));
        }

        [Test]
        public void ItBeginsWithNoMoreHealthThanTheMost()
        {
            parts.Console.Add("invoke 1:4");
            Pass(0.5f);
            parts.Console.Add("battlestart 1");
            Pass(4f);
            Assert.That(game.Holds.Of(Things.Leader), Is.EqualTo(Holder.Battle));
            Assert.That(game.Story.Party.Leader.Health, Is.EqualTo(50f));
        }

        // No frame lies between the two, in which health would be cut down to the most.
        [TestCase(false, 500f)]
        [TestCase(true, 50f)]
        public void ADialogThatHealsAndBeginsItGivesNoMoreThanTheMostWhenBattlesAreMended(bool isMended, float health)
        {
            parts.Choices.MendsBattles = isMended;
            parts.Console.Add("invoke 1:4");
            parts.Console.Add("battlestart 1");
            Pass(4f);
            Assert.That(game.Holds.Of(Things.Leader), Is.EqualTo(Holder.Battle));
            Assert.That(game.Story.Party.Leader.Health, Is.EqualTo(health));
        }

        [Test]
        public void WhatADialogGivesInItAboveTheMostStaysUntilItIsOver()
        {
            parts.Console.Add("battlestart 1");
            Pass(4f);
            parts.Console.Add("invoke 1:4");
            Pass(0.5f);
            Assert.That(game.Story.Party.Leader.Health, Is.EqualTo(500f));

            game.EnterMap("hall");
            Wait();
            Pass(0.5f);
            Assert.That(game.Story.Party.Leader.Health, Is.EqualTo(50f));
        }

        [Test]
        public void ItEndsWithItsLevel()
        {
            Pass(0.5f);
            parts.Console.Add("battlestart 1");
            Pass(4f);
            game.EnterMap("hall");
            Wait();
            Pass(1f);

            Assert.That(game.Holds.Of(Things.Leader), Is.EqualTo(Holder.Walking));
            Assert.That(game.Story.Fought, Is.Empty);
            Assert.That(game.Story.Variables.Number("won"), Is.Zero);
        }

        // A line for each block, its words with bars between them.
        private static byte[] Layout(params string[] blocks) => GameText.ENCODING.GetBytes(string.Concat(blocks.Select(
            block => "{\n" + string.Concat(block.Split('/').Select(word => word.Split(' ', 2)).Select(
                two => $"\"{two[0]}\" \"{two[1]}\"\n")) + "}\n")));

        private static float Flat(Vector3 way) => new Vector2(way.X, way.Y).Length();

        private void EnterRoom()
        {
            game.Enter(() =>
            {
                var level = new Level(new EmptyMap("room", MadeUpSolids.Floor(0f)));
                level.Add(0, new Dictionary<string, string> { ["classname"] = "worldspawn", ["sequence"] = "1:1" });
                level.Space = new Spaces().Enter(level);
                level.Leader = Made(level, Vector3.Zero, ("classname", "character_boots"));
                rat = Made(
                    level, new Vector3(200f, 220f, 0f), ("classname", "monster_rat"), ("battlegroupname", "rats"),
                    ("message", "nest"));
                return level;
            });
            Wait();
        }

        private Entity Made(Level level, Vector3 place, params (string Key, string Value)[] words) => parts.Levels.Make(
            level, words.ToDictionary(one => one.Key, one => one.Value), place + new Vector3(0f, 0f, 0.05f),
            Vector3.Zero);

        private void Wait()
        {
            Stopwatch waited = Stopwatch.StartNew();
            while (game.IsLoading)
            {
                Assert.That(waited.Elapsed, Is.LessThan(TimeSpan.FromSeconds(10)));
                game.Frame(new FrameInput(0f));
                Thread.Sleep(1);
            }
        }

        // The keys go down and up in the first frame.
        private void Pass(float seconds, params KeyChange[] keys)
        {
            for (float passed = 0f; passed < seconds - FRAME / 2f; passed += FRAME)
            {
                game.Frame(new FrameInput(FRAME, passed == 0f ? keys : null));
            }
        }
    }
}

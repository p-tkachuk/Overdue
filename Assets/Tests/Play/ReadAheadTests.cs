using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using NUnit.Framework;
using Overdue.Basics;
using Overdue.Collision;
using Overdue.Levels;
using Overdue.Play;
using Overdue.Stories;

namespace Overdue.Tests
{
    /// <summary>
    /// What a level needs later is read while the player goes about in it. No model is there in these tests, so each one
    /// that is asked for leaves a line in the log.
    /// </summary>
    public sealed class ReadAheadTests
    {
        private readonly ConcurrentQueue<string> log = new ConcurrentQueue<string>();
        private MadeUpFiles files;
        private Parts parts;
        private Game game;

        [SetUp]
        public void MakeGame()
        {
            log.Clear();
            files = new MadeUpFiles();
            files.All["gameflow/room.ape"] = new DialogFile().Switch("1:1", Command.Set("begun", 1))
                .Switch("1:2", Command.Scene("greeting 0 0"), Command.Line("ai_spawnentity who guest"),
                    Command.Line("playsound bell.wav"), Command.Line("playlevelmusic mp3/late.mp3")).Bytes();
            files.All["scripts/greeting.s"] = new ScriptText()
                .Orders(1, (0f, "newent=ghost"), (1f, "swapmdl=models/late.md2")).Camera((0f, 0)).Lasts(5f).ToBytes();
            files.All["objects/people.gdb"] = GameText.ENCODING.GetBytes(
                "#object Global_Default_Values\n{\n\ttimed_effect_period int 5000\n}\n"
                + "#npc Boots\n{\n\tclassname string \"character_boots\"\n}\n"
                + "#monster Rat\n{\n\tclassname string \"monster_rat\"\n}\n");
            files.All["battle/room/room1/room1.bed"] = GameText.ENCODING.GetBytes(
                "{\n\"classname\" \"info_battle_manager\"\n\"uid\" \"9\"\n}\n"
                + "{\n\"classname\" \"Rat\"\n\"uid\" \"3\"\n\"battlegroupname\" \"rats\"\n}\n");
            files.All["models/entity.dat"] = GameText.ENCODING.GetBytes(string.Concat(
                new[] { "character_boots", "character_boots_com", "monster_rat", "ghost", "guest" }.Select(name =>
                    MadeUpTable.Line(name, "char", $"models/{name}.md2", gait: "60|180", speed: "6") + "\r\n")));
            parts = MadeUpParts.Of(files, log.Enqueue);
            game = new Game(parts, null);
            var story = new Story();
            story.Party.Members.Add(new Member("Boots") { Health = 50f, MostHealth = 50f });
            story.Party.Leader = story.Party.Members[0];
            game.Begin(story);
        }

        [TearDown]
        public void LetGo() => parts.Dispose();

        [Test]
        public void ThePartyIsReadBeforeTheLevelIsThere()
        {
            Enter();
            Assert.That(Asked(), Has.Member("character_boots"));
        }

        [Test]
        public void WhoFightsAndWhoComesInAreReadBeforeThat()
        {
            Enter();
            PassUntil(() => Asked().Length >= 6);
            Assert.That(
                Asked(),
                Is.EquivalentTo(
                    new[] { "character_boots", "character_boots_com", "ghost", "guest", "late", "monster_rat" }));
            Assert.That(log, Has.None.Contains("had to be waited for: nobody asked for it ahead, or not early enough"));
        }

        [Test]
        public void WhomTheFirstScenesBringInIsReadBeforeTheLevelIsThere()
        {
            files.All["gameflow/room.ape"] = new DialogFile()
                .Switch("1:1", Command.Set("begun", 1), Command.Line("loopambient greeting 0 0")).Bytes();
            game.Enter(MakeRoom);
            var waited = Stopwatch.StartNew();
            while (game.IsLoading)
            {
                Assert.That(waited.Elapsed, Is.LessThan(TimeSpan.FromSeconds(10)));
                game.Frame(new FrameInput(0.05f));
            }

            Assert.That(Asked(), Is.EquivalentTo(new[] { "character_boots", "ghost", "late" }));
        }

        [Test]
        public void SoundsAndMusicOfTheDialogsAreReadBeforeSomebodyTalks()
        {
            Enter();
            PassUntil(() => parts.Sounds.IsRead("bell.wav") && parts.Sounds.IsRead("mp3/late.mp3"));
            Assert.That(log, Has.None.Contains("had to be waited for"));
        }

        [Test]
        public void NobodyIsReadForABattleThatHasBeenFought()
        {
            game.Story.Gone.All.Add(new GoneThings(Gone.NumberOf("room"), "battlegroupname", "room1"));
            Enter();
            PassUntil(() => Asked().Length >= 4);
            Assert.That(Asked(), Is.EquivalentTo(new[] { "character_boots", "ghost", "guest", "late" }));
        }

        // The models that were not there, by their names alone.
        private string[] Asked() => log.Where(line => line.StartsWith("models/") && line.Contains(".md2 cannot be had"))
            .Select(line => line.Substring("models/".Length, line.IndexOf('.') - "models/".Length)).Distinct().ToArray();

        private void Enter()
        {
            game.Enter(MakeRoom);
            PassUntil(() => !game.IsLoading);
        }

        private static Level MakeRoom()
        {
            var level = new Level(new EmptyMap("room", MadeUpSolids.Floor(0f)));
            level.Add(0, new Dictionary<string, string> { ["classname"] = "worldspawn", ["sequence"] = "1:1" });
            level.Space = new Spaces().Enter(level);
            return level;
        }

        // Some frames more, so that whatever else is asked for comes too.
        private void PassUntil(Func<bool> isSo)
        {
            Stopwatch waited = Stopwatch.StartNew();
            for (int more = 0; more < 20; more += isSo() ? 1 : 0)
            {
                Assert.That(waited.Elapsed, Is.LessThan(TimeSpan.FromSeconds(10)));
                game.Frame(new FrameInput(0.05f));
                Thread.Sleep(1);
            }
        }
    }
}

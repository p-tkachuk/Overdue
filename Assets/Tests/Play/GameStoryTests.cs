using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Text;
using System.Threading;
using NUnit.Framework;
using Overdue.Collision;
using Overdue.Levels;
using Overdue.Play;
using Overdue.Stories;

namespace Overdue.Tests
{
    /// <summary>The story's records in the whole game: a dialog changes them, and opens a shop.</summary>
    public sealed class GameStoryTests
    {
        private readonly List<string> logged = new List<string>();
        private Parts parts;
        private Game game;

        private Variables Variables => game.Story.Variables;

        [SetUp]
        public void MakeGame()
        {
            logged.Clear();
            var files = new MadeUpFiles();
            files.All["objects/things.gdb"] = Encoding.ASCII.GetBytes("#object Lamp\n{\n\tvalue int 20\n}\n");
            files.All["gameflow/room.ape"] = new DialogFile()
                .Switch(
                    "1:1", Command.Line("add_money 70"), Command.Line("addnew_to_inventory Lamp"),
                    Command.Line("check_money money"), Command.Line("shop_create corner"),
                    Command.Line("shop_set_active corner"), Command.Line("shop_add_object Lamp 3"),
                    Command.Line("shop_start 1:2"), Command.Set("order", 1))
                .Switch("1:2", Command.Set("order", new Sum("order", "+", 5)))
                .Bytes();
            parts = MadeUpParts.Of(files, logged.Add);
            game = new Game(parts, null);
        }

        [TearDown]
        public void LetGo() => parts.Dispose();

        [Test]
        public void ADialogGoesOnAfterItsShop()
        {
            game.Begin(new Story());
            Enter();
            Assert.That(game.Story.Party.Money, Is.EqualTo(70));
            Assert.That(game.Story.Party.Things, Has.Count.EqualTo(1));
            Assert.That(Variables.Number("money"), Is.EqualTo(70));

            game.Frame(new FrameInput(0.05f));

            Assert.That(Variables.Number("order"), Is.EqualTo(6), "The rest of the entry runs before it.");
            Assert.That(game.Story.Shops.All, Is.Empty);
            Assert.That(logged, Has.Some.Contains("corner"));
        }

        [Test]
        public void AnotherStoryHasItsOwnRecords()
        {
            game.Begin(new Story());
            Enter();
            Story before = game.Story;
            game.Begin(new Story());
            Enter();

            Assert.That(before.Party.Money, Is.EqualTo(70));
            Assert.That(game.Story.Party.Money, Is.EqualTo(70));
        }

        private void Enter()
        {
            game.Enter(() =>
            {
                var level = new Level(new EmptyMap("room"));
                level.Add(0, new Dictionary<string, string> { ["classname"] = "worldspawn", ["sequence"] = "1:1" });
                level.Leader = level.Add(new Dictionary<string, string>());
                level.Space = new Spaces().Enter(level);
                return level;
            });
            Stopwatch waited = Stopwatch.StartNew();
            while (game.IsLoading)
            {
                Assert.That(waited.Elapsed, Is.LessThan(TimeSpan.FromSeconds(10)));
                game.Frame(new FrameInput(0f));
                Thread.Sleep(1);
            }
        }
    }
}

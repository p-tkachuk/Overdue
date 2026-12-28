using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Numerics;
using System.Text;
using System.Threading;
using NUnit.Framework;
using Overdue.Collision;
using Overdue.Holding;
using Overdue.Levels;
using Overdue.Play;
using Overdue.Stories;

namespace Overdue.Tests
{
    /// <summary>The story's records in the whole game: a dialog changes them, and opens a shop.</summary>
    public sealed class GameStoryTests
    {
        private const float FRAME = 0.0625f;

        private Parts parts;
        private Game game;

        private Variables Variables => game.Story.Variables;

        [SetUp]
        public void MakeGame()
        {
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
            parts = MadeUpParts.Of(files, _ => { });
            game = new Game(parts, null);
        }

        [TearDown]
        public void LetGo() => parts.Dispose();

        [Test]
        public void AConditionOfALookGoesByTheStoryAsItIsNow()
        {
            Assert.That(game.IsMet("wears_coat"), Is.False, "There is no story yet.");
            game.Begin(new Story());
            Assert.That(game.IsMet("wears_coat"), Is.False);
            Variables.Set("Wears_Coat", 1);
            Assert.That(game.IsMet("wears_coat==1"), Is.True);
            Variables.Set("wears_coat", 0);
            Assert.That(game.IsMet("wears_coat==1"), Is.False);
        }

        [Test]
        public void ADialogGoesOnWhenItsShopIsLeft()
        {
            game.Begin(new Story());
            Enter();
            Assert.That(game.Story.Party.Money, Is.EqualTo(70));
            Assert.That(game.Story.Party.Things, Has.Count.EqualTo(1));
            Assert.That(Variables.Number("money"), Is.EqualTo(70));

            Pass(1f);
            Assert.That(game.Holds.Of(Things.Keys), Is.EqualTo(Holder.Menu));
            Assert.That(game.Shown.Cutouts, Is.Not.Empty);
            Assert.That(Variables.Number("order"), Is.EqualTo(1));

            LeaveShop();

            Assert.That(Variables.Number("order"), Is.EqualTo(6), "The rest of the entry runs before it.");
            Assert.That(game.Story.Shops.All, Is.Empty);
            Assert.That(game.Holds.Of(Things.Keys), Is.EqualTo(Holder.Walking));
        }

        [Test]
        public void NoMenuOpensBeforeTheShopIsSeen()
        {
            game.Begin(new Story());
            Enter();
            Assert.That(game.Holds.Of(Things.Keys), Is.EqualTo(Holder.Walking));
            parts.Console.Add("mainmenu");
            Pass(1f);

            LeaveShop();

            Assert.That(game.Holds.Of(Things.Keys), Is.EqualTo(Holder.Walking));
        }

        [Test]
        public void TheLevelGoesOnBehindAShop()
        {
            game.Begin(new Story());
            Enter();
            Pass(1f);
            long before = game.Level.Ticks;
            Pass(1f);
            Assert.That(game.Level.Ticks, Is.GreaterThan(before));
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

        // Clicks on what leads out, and waits until the screen has gone.
        private void LeaveShop()
        {
            var way = new Vector2(558f, 455f);
            game.Frame(new FrameInput(FRAME, pointerPlace: way));
            game.Frame(new FrameInput(FRAME, pointerPlace: way, mouseButtons: 1));
            Pass(1f);
        }

        private void Pass(float seconds)
        {
            for (float passed = 0f; passed < seconds; passed += FRAME)
            {
                game.Frame(new FrameInput(FRAME));
            }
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

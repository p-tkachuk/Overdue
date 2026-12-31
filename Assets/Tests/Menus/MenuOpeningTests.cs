using System.Linq;
using NUnit.Framework;
using Overdue.Flow;
using Overdue.Holding;

namespace Overdue.Tests
{
    /// <summary>What opens a menu, and with which page (section 1).</summary>
    public sealed class MenuOpeningTests
    {
        [TestCase("mainmenu", "show one 0")]
        [TestCase("mainmenu universe 3", "show one 3")]
        [TestCase("mainmenu OPTIONS", "show two 0")]
        [TestCase("mainmenu mods", "show three 0")]
        [TestCase("mainmenu credits", "show four 0")]
        [TestCase("fatstat goals", "show first 0")]
        [TestCase("fatstat equipment 1", "show second 1")]
        [TestCase("fatstat elementor", "show third 0")]
        [TestCase("fatstat collectables", "show fourth 0")]
        public void ALineOpensItsPageAlone(string line, string shown)
        {
            var stage = new MenuStage();

            stage.Line(line);
            stage.Arrive();

            Assert.That(
                stage.Log.Where(one => one.StartsWith("show") && !one.Contains("users")), Is.EqualTo(new[] { shown }));
        }

        [Test]
        public void AMenuOpensInItsOrder()
        {
            var stage = new MenuStage();

            stage.Line("mainmenu universe 2");

            Assert.That(stage.Log, Is.EqualTo(new[]
            {
                "line caminit", "open users", "open one", "open two", "open three", "open four", "show users 0",
            }));
            Assert.That(stage.Menu.IsOpen, Is.True);
        }

        [Test]
        public void ThePartysMenuHasNoUsers()
        {
            var stage = new MenuStage();

            stage.Line("fatstat");
            stage.Arrive();
            stage.Press("F9");

            Assert.That(stage.Log.Where(one => one.Contains("users")), Is.Empty);
            Assert.That(stage.Users.Frames, Is.Zero);
        }

        [Test]
        public void EveryPageGoesOnWhetherAMenuIsOpenOrNot()
        {
            var stage = new MenuStage();
            stage.Frames(2);
            stage.Line("mainmenu");
            stage.Frames(3);

            Assert.That(stage.Main.Concat(stage.Party).Select(page => page.AllFrames), Is.All.EqualTo(5));
        }

        [Test]
        public void OnlyTheFirstPageGetsTheItem()
        {
            var stage = new MenuStage();
            stage.Line("mainmenu universe 2");
            stage.Arrive();

            stage.Press("PGDN");
            stage.Arrive();

            Assert.That(stage.Log, Does.Contain("show two 0"));
        }

        [Test]
        public void AMenuTakesKeysPointerAndTimeButNotTheLeader()
        {
            var stage = MenuStage.Shown();

            Assert.That(stage.Holds.Of(Things.Keys), Is.EqualTo(Holder.Menu));
            Assert.That(stage.Holds.Of(Things.Pointer), Is.EqualTo(Holder.Menu));
            Assert.That(stage.Holds.Of(Things.Time), Is.EqualTo(Holder.Menu));
            Assert.That(stage.Holds.Of(Things.Leader), Is.EqualTo(Holder.Walking));
        }

        [TestCase(Holder.Talk, true)]
        [TestCase(Holder.Battle, false)]
        [TestCase(Holder.Scene, false)]
        [TestCase(Holder.Menu, false)]
        public void WhoHasTheLeaderDecides(Holder holder, bool opens)
        {
            var stage = new MenuStage();
            stage.Holds.Take(holder, Things.Leader);

            stage.Line("mainmenu");

            Assert.That(stage.Menu.IsOpen, Is.EqualTo(opens));
            Assert.That(stage.Log.Contains("line caminit"), Is.EqualTo(opens));
        }

        [Test]
        public void NothingOpensBeforeAStoryHasBegun()
        {
            var stage = new MenuStage(false);

            stage.Line("mainmenu");

            Assert.That(stage.Menu.IsOpen, Is.False);
        }

        [Test]
        public void NothingOpensWhileADialogWaits()
        {
            var stage = new MenuStage { IsAnswerWanted = true };

            stage.Line("mainmenu");

            Assert.That(stage.Menu.IsOpen, Is.False);
        }

        [TestCase(1, false)]
        [TestCase(2, true)]
        public void TheDialogsCanForbidIt(int number, bool opens)
        {
            var stage = new MenuStage();
            stage.Story.Variables.Set("anox_interface_active", number);

            stage.Line("fatstat");

            Assert.That(stage.Menu.IsOpen, Is.EqualTo(opens));
        }

        [TestCase("fatstat", false)]
        [TestCase("mainmenu", true)]
        public void OnlyTheMainMenuOpensWithoutAGame(string line, bool opens)
        {
            var stage = new MenuStage();
            stage.Asked.Hindrance = SaveHindrance.NoGame;

            stage.Line(line);

            Assert.That(stage.Menu.IsOpen, Is.EqualTo(opens));
        }

        [TestCase("mainmenu goals")]
        [TestCase("mainmenu credits")]
        public void AnUnknownWordAndAnOpenMenuChangeNothing(string line)
        {
            var stage = new MenuStage();
            if (line.EndsWith("credits"))
            {
                stage.Line("mainmenu");
                stage.Log.Clear();
            }

            stage.Line(line);

            Assert.That(stage.Log, Is.Empty);
        }

        [Test]
        public void APageThatCannotBeOpenedLeavesThePlaceToTheFirst()
        {
            var stage = new MenuStage();
            stage.Party[2].CanOpen = false;

            stage.Line("fatstat elementor");
            stage.Arrive();

            Assert.That(stage.Log.Last(), Is.EqualTo("show first 0"));
            Assert.That(stage.Bar("third").IsDim, Is.True);
        }

        [Test]
        public void ThePagesLearnWhyThePlayerCouldNotSaveAsTheMenuOpened()
        {
            var stage = new MenuStage();
            stage.Asked.Hindrance = SaveHindrance.WrongPlace;
            stage.Line("mainmenu");

            stage.Asked.Hindrance = SaveHindrance.None;

            Assert.That(stage.Main[3].Desk.WhyNotSave, Is.EqualTo(SaveHindrance.WrongPlace));
            Assert.That(stage.Main[3].Desk.Story, Is.SameAs(stage.Story));
        }

        [Test]
        public void WhatPagesSetIsKeptUntilTheMenuCloses()
        {
            MenuStage stage = MenuStage.Shown();
            Assert.That((stage.Users.Desk.IsUserFixed, stage.Main[2].Desk.HasSaved), Is.EqualTo((false, false)));

            stage.Main[0].Desk.IsUserFixed = true;
            stage.Frames(1);
            Assert.That((stage.Users.Desk.IsUserFixed, stage.Main[2].Desk.HasSaved), Is.EqualTo((true, false)));
            stage.Main[0].Desk.HasSaved = true;
            stage.Main[0].Desk.IsUserFixed = false;
            stage.Frames(1);
            Assert.That((stage.Users.Desk.IsUserFixed, stage.Main[2].Desk.HasSaved), Is.EqualTo((false, true)));
            stage.Main[0].Desk.IsUserFixed = true;
            stage.Main[0].Desk.Close(null);
            stage.Arrive();
            stage.Line("mainmenu");

            Assert.That((stage.Users.Desk.IsUserFixed, stage.Main[2].Desk.HasSaved), Is.EqualTo((false, false)));
        }

        [TestCase("mainmenu", "Fatima", "SwitchToFatima", "ExitMenu")]
        [TestCase("fatstat", "Menu", "SwitchToTheMainMenu", "Exit")]
        public void TheBarsSayWhereTheyLead(string line, string other, string help, string exit)
        {
            MenuStage stage = MenuStage.Shown(line);

            Assert.That(stage.Bar(other).Help, Is.EqualTo(help));
            Assert.That(stage.Bar(exit).Help, Is.EqualTo("CloseTheMenuSystem"));
        }
    }
}

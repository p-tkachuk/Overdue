using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using NUnit.Framework;
using Overdue.Flow;
using Overdue.Painting;

namespace Overdue.Tests
{
    /// <summary>Who gets a key (section 5).</summary>
    public sealed class MenuKeyTests
    {
        [Test]
        public void AKeyGoesToThePageThenToTheUsers()
        {
            var stage = MenuStage.Shown();

            stage.Press("F9");
            stage.Main[0].Key = "F9";
            stage.Press("F9");

            Assert.That(stage.Log, Is.EqualTo(new[] { "one F9", "users F9", "one F9" }));
        }

        [Test]
        public void WhatAPanelTakesGoesNoFurther()
        {
            var stage = MenuStage.Shown();
            stage.Users.Key = "ESCAPE";

            stage.Press("ESCAPE");

            Assert.That(stage.Log, Is.EqualTo(new[] { "one ESCAPE", "users ESCAPE" }));
        }

        [Test]
        public void TheControlWithTheKeysComesFirst()
        {
            var stage = MenuStage.Shown();
            stage.Main[0].Key = "ENTER";
            stage.Point(stage.Bar("two"));
            stage.Log.Clear();

            stage.Press("ENTER");

            Assert.That(stage.Log, Is.EqualTo(new[] { "sound select_yes", "leave one to a page", "hide one" }));
        }

        [Test]
        public void WhileABarRidesTheFrameTakesEveryKey()
        {
            var stage = new MenuStage();
            stage.Line("mainmenu");
            stage.Point(stage.Bar("three"));
            stage.Log.Clear();

            stage.Press("ESCAPE");
            stage.Press("DOWNARROW");
            stage.Press("TAB");

            Assert.That(stage.Log, Is.EqualTo(new[] { "users ESCAPE", "users DOWNARROW", "users TAB" }));
            Assert.That(stage.Board.WithKeys, Is.SameAs(stage.Bar("three")));
            stage.Arrive();
            Assert.That(stage.Menu.IsOpen, Is.True);
        }

        [TestCase("Fatima", "UPARROW", "ExitMenu")]
        [TestCase("Fatima", "DOWNARROW", "two")]
        [TestCase("two", "LEFTARROW", "Fatima")]
        [TestCase("two", "RIGHTARROW", "three")]
        [TestCase("three", "UPARROW", "two")]
        [TestCase("three", "DOWNARROW", "four")]
        [TestCase("four", "UPARROW", "three")]
        [TestCase("four", "RIGHTARROW", "ExitMenu")]
        [TestCase("ExitMenu", "LEFTARROW", "four")]
        [TestCase("ExitMenu", "DOWNARROW", "Fatima")]
        public void TheArrowsLeadFromBarToBar(string from, string key, string to)
        {
            var stage = MenuStage.Shown();
            stage.Point(stage.Bar(from));

            stage.Press(key);

            Assert.That(stage.Board.WithKeys, Is.SameAs(stage.Bar(to)));
        }

        [TestCase("DOWNARROW", "two")]
        [TestCase("UPARROW", "ExitMenu")]
        public void BelowTheOtherMenuTheArrowsLeadPastTheFirstPage(string key, string to)
        {
            var stage = MenuStage.Shown("mainmenu credits");
            stage.Point(stage.Bar("Fatima"));

            stage.Press(key);

            Assert.That(stage.Board.WithKeys, Is.SameAs(stage.Bar(to)));
        }

        [TestCase("mainmenu", "two", false, "one a")]
        [TestCase("mainmenu", "two", true, "users b")]
        [TestCase("mainmenu", "users a", true, "one b")]
        [TestCase("mainmenu", "users a", false, "two")]
        [TestCase("mainmenu", "users b", true, "two")]
        [TestCase("mainmenu", "one b", false, "users a")]
        [TestCase("mainmenu", "one a", true, "two")]
        [TestCase("fatstat", "third", false, "first a")]
        [TestCase("fatstat", "third", true, "first b")]
        [TestCase("fatstat", "first b", false, "second")]
        public void TabLeadsFromTheBarsToThePageAndBack(string line, string from, bool isBack, string to)
        {
            MenuStage stage = MenuStage.Shown(line);
            stage.Point(stage.Bar(from));

            stage.Press("TAB", isBack ? HeldKeys.Shift : HeldKeys.None);

            Assert.That(stage.Board.WithKeys, Is.SameAs(stage.Bar(to)));
            Assert.That(stage.Pointer.Place.X, Is.EqualTo(stage.Bar(to).X + 5));
        }

        [TestCase(HeldKeys.None)]
        [TestCase(HeldKeys.Shift)]
        public void FromTheOthersOfTheUsersTabLeadsToTheNextBar(HeldKeys held)
        {
            var stage = MenuStage.Shown();
            stage.Users.Last.Ways = new Ways { Before = stage.Users.First };
            stage.Point(stage.Users.Last);

            stage.Press("RIGHTARROW");
            Assert.That(stage.Board.WithKeys, Is.SameAs(stage.Users.Last));
            stage.Press("TAB", held);

            Assert.That(
                stage.Board.WithKeys, Is.SameAs(held == HeldKeys.None ? stage.Bar("two") : stage.Users.First));
        }

        [TestCase("mainmenu", "one b", "RIGHTARROW", "users a")]
        [TestCase("mainmenu", "one a", "LEFTARROW", "two")]
        [TestCase("mainmenu", "one a", "UPARROW", "one a")]
        [TestCase("mainmenu", "users a", "RIGHTARROW", "users a")]
        [TestCase("fatstat", "first a", "LEFTARROW", "first a")]
        public void LeftAndRightLeadOutOfAPageOfTheMainMenu(string line, string from, string key, string to)
        {
            MenuStage stage = MenuStage.Shown(line);
            stage.Point(stage.Bar(from));

            stage.Press(key);

            Assert.That(stage.Board.WithKeys, Is.SameAs(stage.Bar(to)));
        }

        [TestCase("two", false)]
        [TestCase("users a", true)]
        public void TabStaysWhereThePageHasNothing(string from, bool isBack)
        {
            var stage = new MenuStage();
            (stage.Main[0].First, stage.Main[0].Last) = (null, null);
            stage.Line("mainmenu");
            stage.Arrive();
            stage.Point(stage.Bar(from));

            stage.Press("TAB", isBack ? HeldKeys.Shift : HeldKeys.None);

            Assert.That(stage.Board.WithKeys, Is.SameAs(stage.Bar(from)));
        }

        [TestCase("mainmenu", "two", HeldKeys.None, "users a")]
        [TestCase("mainmenu", "users a", HeldKeys.Shift, "two")]
        [TestCase("fatstat", "third", HeldKeys.None, "second")]
        [TestCase("fatstat", "third", HeldKeys.Shift, "second")]
        public void TabLeadsPastAPageThatHasNothingAndLetsItPass(string line, string from, HeldKeys held, string to)
        {
            var stage = new MenuStage();
            foreach (MadePage page in new[] { stage.Main[0], stage.Party[0] })
            {
                (page.First, page.Last, page.LetsPass) = (null, null, true);
            }

            stage.Line(line);
            stage.Arrive();
            stage.Point(stage.Bar(from));

            stage.Press("TAB", held);

            Assert.That(stage.Board.WithKeys, Is.SameAs(stage.Bar(to)));
            Assert.That(stage.Pointer.Place.X, Is.EqualTo(stage.Bar(to).X + 5));
        }

        [Test]
        public void APageThatLetsItPassIsEnteredAllTheSameWhereItHasSomething()
        {
            var stage = MenuStage.Shown();
            stage.Main[0].LetsPass = true;
            stage.Point(stage.Bar("two"));

            stage.Press("TAB");

            Assert.That(stage.Board.WithKeys, Is.SameAs(stage.Bar("one a")));
        }

        [TestCase("mainmenu", "two", "DOWNARROW")]
        [TestCase("mainmenu", "two", "TAB")]
        [TestCase("mainmenu", "one b", "RIGHTARROW")]
        [TestCase("mainmenu", "one b", "TAB")]
        [TestCase("mainmenu", "users a", "TAB")]
        [TestCase("fatstat", "second", "UPARROW")]
        public void WhileHePointsAtNothingTabAndTheArrowsDoNothing(string line, string from, string key)
        {
            MenuStage stage = MenuStage.Shown(line);
            stage.Point(stage.Bar(from));
            stage.PointAway();
            stage.Frames(1);
            Vector2 place = stage.Pointer.Place;

            stage.Press(key);
            Assert.That(stage.Board.WithKeys, Is.Null);
            stage.Frames(1);

            Assert.That(stage.Board.WithKeys, Is.Null);
            Assert.That(stage.Pointer.Place, Is.EqualTo(place));
        }

        [Test]
        public void APageLeadsToTheNextBarItself()
        {
            var stage = MenuStage.Shown();
            stage.Point(stage.Bar("one a"));

            Assert.That(stage.Main[0].Desk.GoToNextBar());

            Assert.That(stage.Board.WithKeys, Is.SameAs(stage.Bar("two")));
            Assert.That(stage.Pointer.Place.X, Is.EqualTo(stage.Bar("two").X + 5));
        }

        [Test]
        public void WithoutANextBarAPageLeadsNowhere()
        {
            var stage = new MenuStage();
            stage.Asked.Hindrance = SaveHindrance.NoGame;
            foreach (MadePage page in stage.Main.Skip(1))
            {
                page.CanOpen = false;
            }

            stage.Line("mainmenu");
            stage.Arrive();
            stage.Point(stage.Bar("one a"));

            Assert.That(stage.Main[0].Desk.GoToNextBar(), Is.False);
            Assert.That(stage.Board.WithKeys, Is.SameAs(stage.Bar("one a")));
        }

        [Test]
        public void ThePageCanUncoverWhereTabLedBeforeAnythingIsPointedAt()
        {
            var stage = MenuStage.Shown();
            stage.Point(stage.Bar("two"));
            stage.Board.Remove(stage.Main[0].First);
            var cover = new PushButton(290, 190) { Text = "cover", Width = 60, Height = 60 };
            stage.Board.Add(cover);
            stage.Board.Add(stage.Main[0].First);
            stage.Log.Clear();
            stage.Main[0].InFrame = () => stage.Board.Remove(cover);

            stage.Press("TAB");
            stage.Frames(2);

            Assert.That(stage.Log, Is.EqualTo(new[] { "one TAB", "users TAB", "sound movesel3" }));
            Assert.That(stage.Board.WithKeys, Is.SameAs(stage.Main[0].First));
        }

        [Test]
        public void TheControlWithTheKeysIsWorkedWhileABarRidesToo()
        {
            var stage = new MenuStage();
            ((PushButton)stage.Users.First).Clicked = () => stage.Log.Add("clicked");
            stage.Line("mainmenu");
            stage.Point(stage.Users.First);

            stage.Press("ENTER");

            Assert.That(stage.Log.Last(), Is.EqualTo("clicked"));
        }

        [Test]
        public void TabDoesNothingWhenNothingHasTheKeys()
        {
            var stage = MenuStage.Shown();

            stage.Press("TAB");

            Assert.That(stage.Board.WithKeys, Is.Null);
        }

        [TestCase("", "two")]
        [TestCase("two", "three")]
        [TestCase("two three four", "Fatima")]
        public void AShownPageGivesTheKeysToTheNextBarThatCanBeUsed(string dim, string to)
        {
            var stage = new MenuStage();
            foreach (string name in dim.Split(' ').Where(name => name.Length > 0))
            {
                stage.Main.Single(page => page.Name == name).CanOpen = false;
            }

            stage.Line("mainmenu");
            stage.Point(stage.Bar("users a"));
            float place = stage.Pointer.Place.X;
            stage.Arrive();

            Assert.That(stage.Board.WithKeys, Is.SameAs(stage.Bar(to)));
            Assert.That(stage.Pointer.Place.X, Is.EqualTo(place));
        }

        [Test]
        public void AShownPageGivesNobodyTheKeysThatNobodyHad()
        {
            var stage = new MenuStage();
            stage.Line("mainmenu");

            stage.Frames(17);

            Assert.That(stage.Log.Last(), Is.EqualTo("show one 0"));
            Assert.That(stage.Board.WithKeys, Is.Null);
        }

        [Test]
        public void WithoutAUsableBarTheKeysStay()
        {
            var stage = new MenuStage();
            stage.Asked.Hindrance = SaveHindrance.NoGame;
            stage.Line("mainmenu credits");
            stage.Point(stage.Bar("users a"));
            stage.Arrive();

            Assert.That(stage.Board.WithKeys, Is.SameAs(stage.Bar("users a")));
        }

        [Test]
        public void ThePageThatAsksForAKeyGetsItAlone()
        {
            var stage = MenuStage.Shown();
            var caught = new List<string>();
            stage.Point(stage.Bar("two"));
            stage.Log.Clear();
            stage.Main[0].Desk.Catch(caught.Add);

            stage.Click(stage.Bar("three"));
            stage.Press("ENTER");
            stage.Menu.Type('x');

            Assert.That(caught, Is.EqualTo(new[] { "ENTER" }));
            Assert.That(stage.Log, Is.Empty);
            Assert.That(stage.Board.WithKeys, Is.SameAs(stage.Bar("two")));
            Assert.That(stage.Board.Typed, Is.Empty);
        }

        [Test]
        public void AClickThatIsCaughtClicksNothing()
        {
            var stage = MenuStage.Shown();
            stage.Point(stage.Bar("two"));
            stage.Log.Clear();
            stage.Main[0].Desk.Catch(_ => { });

            stage.Press("MOUSE1");
            stage.Pointer.Buttons = 1;
            stage.Frames(1);
            stage.Pointer.Buttons = 0;
            stage.Frames(1);
            Assert.That(stage.Log, Is.Empty);

            stage.Click(stage.Bar("two"));
            Assert.That(stage.Log, Does.Contain("leave one to a page"));
        }

        [Test]
        public void LettersGoToTheBoard()
        {
            var stage = MenuStage.Shown();

            stage.Menu.Type('x');

            Assert.That(stage.Board.Typed, Is.EqualTo("x"));
        }
    }
}

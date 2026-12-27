using System.Linq;
using System.Numerics;
using NUnit.Framework;
using Overdue.Painting;

namespace Overdue.Tests
{
    /// <summary>What the player points at, the line of help and notices (section 6).</summary>
    public sealed class MenuPointingTests
    {
        [Test]
        public void WhatHePointsAtGetsTheKeysWithASoundAndItsHelp()
        {
            var stage = MenuStage.Shown();
            Assert.That(stage.Help, Is.EqualTo("-"));

            stage.Point(stage.Bar("two"));

            Assert.That(stage.Board.WithKeys, Is.SameAs(stage.Bar("two")));
            Assert.That(stage.Log, Is.EqualTo(new[] { "sound movesel3" }));
            Assert.That(stage.Help, Is.EqualTo("about two"));
        }

        [Test]
        public void NothingTakesTheKeysButNotTheHelp()
        {
            var stage = MenuStage.Shown();
            stage.Point(stage.Bar("two"));

            stage.PointAway();
            stage.Frames(1);

            Assert.That(stage.Board.WithKeys, Is.Null);
            Assert.That(stage.Help, Is.EqualTo("about two"));
        }

        [Test]
        public void ComingBackToTheSameOneIsSilent()
        {
            var stage = MenuStage.Shown();
            stage.Point(stage.Bar("two"));
            stage.PointAway();
            stage.Frames(1);

            stage.Point(stage.Bar("two"));

            Assert.That(stage.Log, Is.EqualTo(new[] { "sound movesel3" }));
            Assert.That(stage.Board.WithKeys, Is.SameAs(stage.Bar("two")));
        }

        [Test]
        public void KeysThatWentOnStayThereWhileThePointerLies()
        {
            var stage = MenuStage.Shown();
            stage.Point(stage.Bar("two"));

            stage.Board.WithKeys = stage.Bar("three");
            stage.Frames(3);

            Assert.That(stage.Board.WithKeys, Is.SameAs(stage.Bar("three")));
        }

        [Test]
        public void AFieldKeepsTheKeysWhenThePointerLeavesIt()
        {
            var stage = new MenuStage();
            var field = new EditField(300, 100) { Width = 50, Height = 20 };
            stage.Main[0].First = field;
            stage.Line("mainmenu");
            stage.Arrive();
            stage.Point(field);

            stage.PointAway();
            stage.Frames(3);

            Assert.That(stage.Board.WithKeys, Is.SameAs(field));
        }

        [Test]
        public void WhatNeverHasTheKeysLeavesThemWhereTheyAre()
        {
            var stage = new MenuStage();
            var cover = new PushButton(300, 100) { Width = 50, Height = 20, NeverHasKeys = true, Help = "a cover" };
            stage.Main[0].First = cover;
            stage.Line("mainmenu");
            stage.Arrive();
            stage.Point(stage.Bar("two"));
            stage.Log.Clear();

            stage.Point(cover);
            stage.Frames(2);

            Assert.That(stage.Board.WithKeys, Is.SameAs(stage.Bar("two")));
            Assert.That(stage.Log, Is.EqualTo(new[] { "sound movesel3" }));
            Assert.That(stage.Help, Is.EqualTo("a cover"));
            stage.PointAway();
            stage.Frames(1);
            Assert.That(stage.Board.WithKeys, Is.Null, "but nothing takes them");
        }

        [TestCase(true)]
        [TestCase(false)]
        public void AClickInTheFrameInWhichHeComesMayGiveTheKeysAway(bool isDim)
        {
            var stage = new MenuStage();
            var button = new PushButton(300, 100) { Width = 50, Height = 20 };
            stage.Main[0].First = button;
            stage.Line("mainmenu");
            stage.Arrive();
            button.Clicked = () =>
            {
                (button.IsDim, button.IsHidden) = (isDim, !isDim);
                stage.Board.WithKeys = stage.Bar("two");
            };

            stage.Pointer.Place = new Vector2(305f, 105f);
            stage.Pointer.Buttons = 1;
            stage.Frames(1);

            Assert.That(stage.Board.WithKeys, Is.SameAs(stage.Bar("two")));
        }

        [Test]
        public void HelpThatChangesIsShownAsItIs()
        {
            var stage = MenuStage.Shown();
            stage.Point(stage.Bar("one a"));

            stage.Bar("one a").Help = "other";

            Assert.That(stage.Help, Is.EqualTo("other"));
        }

        [Test]
        public void ANewMenuHasForgottenWhatHePointedAt()
        {
            var stage = MenuStage.Shown();
            stage.Point(stage.Bar("ExitMenu"));
            stage.Main[0].Desk.Close(null);
            stage.PointAway();
            stage.Arrive();

            stage.Line("mainmenu");
            Assert.That(stage.Help, Is.EqualTo("-"));
            stage.Log.Clear();
            stage.Point(stage.Bar("ExitMenu"));

            Assert.That(stage.Log, Is.EqualTo(new[] { "sound movesel3" }));
        }

        [Test]
        public void ANoticeStandsForItsTime()
        {
            var stage = MenuStage.Shown();
            stage.Point(stage.Bar("two"));
            stage.Main[0].Desk.Say("Done.", 4 * MenuStage.FRAME);

            stage.Log.Clear();
            stage.Point(stage.Bar("three"));
            stage.Frames(2);
            Assert.That(stage.Help, Is.EqualTo("Done."));
            Assert.That(stage.Log, Is.EqualTo(new[] { "sound movesel3" }));
            stage.Frames(1);

            Assert.That(stage.Help, Is.EqualTo("about three"));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void BehindANoticeThereIsNoHelpWhenHePointsAtNothing(bool isTakenBack)
        {
            var stage = MenuStage.Shown();
            stage.Point(stage.Bar("two"));
            stage.PointAway();
            stage.Main[0].Desk.Say("Done.", 1f);
            stage.Frames(1);
            Assert.That(stage.Help, Is.EqualTo("Done."));

            if (isTakenBack)
            {
                stage.Main[0].Desk.Say(null, 0f);
            }
            else
            {
                stage.Frames(64);
            }

            Assert.That(stage.Help, Is.EqualTo("-"));
        }

        [Test]
        public void ANewNoticeTakesThePlaceOfTheOld()
        {
            var stage = MenuStage.Shown();
            stage.Main[0].Desk.Say("One.", 1f);
            stage.Main[0].Desk.Say("Two.", 2f);

            stage.Frames(65);

            Assert.That(stage.Help, Is.EqualTo("Two."));
        }

        [Test]
        public void ANoticeOfTheLastMenuIsGone()
        {
            var stage = MenuStage.Shown();
            stage.Main[0].Desk.Say("One.", 10f);
            stage.Press("ESCAPE");
            stage.Arrive();

            stage.Line("mainmenu");

            Assert.That(stage.Help, Is.EqualTo("-"));
        }

        [Test]
        public void PagesHaveTheirFramesOnlyWhileTheyAreShown()
        {
            var stage = new MenuStage();
            stage.Line("mainmenu");
            stage.Frames(17);
            Assert.That(stage.Main[0].Frames, Is.Zero);
            Assert.That(stage.Users.Frames, Is.EqualTo(17));

            stage.Frames(3);
            Assert.That(stage.Main[0].Frames, Is.EqualTo(3));
            stage.Press("PGDN");
            stage.Frames(1);

            Assert.That(stage.Main[0].Frames, Is.EqualTo(3));
            Assert.That(stage.Main[1].Frames, Is.Zero);
        }

        [Test]
        public void NothingIsAskedAnyMoreInTheFrameInWhichTheMenuCloses()
        {
            var stage = new MenuStage();
            stage.Line("mainmenu");
            stage.Frames(3);

            stage.Users.InFrame = () => stage.Users.Desk.Close(() => stage.Log.Clear());
            stage.Frames(1);

            Assert.That(stage.Log, Is.Empty);
            Assert.That(stage.Menu.IsOpen, Is.False);
        }

        [Test]
        public void AMenuThatOpensInTheMiddleOfAFrameBeginsWithTheNext()
        {
            var stage = new MenuStage();
            stage.Line("mainmenu");

            stage.Users.InFrame = () => stage.Users.Desk.Close(() => stage.Line("fatstat"));
            stage.Frames(1);

            Assert.That(stage.Bar("first").X, Is.EqualTo(58));
        }

        [Test]
        public void AClosedMenuOnlyTellsItsBoardsThatThePointerIsNotTheirs()
        {
            var stage = new MenuStage();

            stage.Frames(2);

            Assert.That(stage.Board.Frames, Is.EqualTo(new[] { false, false }));
            Assert.That(stage.Answers.Frames, Is.EqualTo(new[] { false, false }));
            Assert.That(stage.Log, Is.Empty);
        }
    }
}

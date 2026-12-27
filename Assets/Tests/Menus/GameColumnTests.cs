using System.Linq;
using NUnit.Framework;
using Overdue.Flow;
using Overdue.Painting;

namespace Overdue.Tests
{
    /// <summary>The three columns: which one is chosen and with what, which cannot be, and why.</summary>
    [TestFixture]
    public sealed class GameColumnTests
    {
        private const string PLACE = "anox_using_timeminder";
        private const string DIFFICULTY = "anox_game_difficulty";
        private const string ONLY_AT_PLACE =
            "Saving needs a TimeMinder here. Save Points in the options can allow it anywhere.";

        private GamesStage stage;

        [SetUp]
        public void SetUp() => stage = new GamesStage();

        [Test]
        public void NothingIsChosenAtFirstAndAllCanBePointedAt()
        {
            stage.Open();

            Assert.That(stage.Seen, Is.Empty);
            Assert.That(stage.Taken(), Is.EqualTo("photograph 256 256"));
            Assert.That(stage.Board.Controls.Where(one => one.Height != 220)
                .All(one => one.IsUnseen && one.IsDim && !one.IsHidden), "what is in the columns can get the keys");
            foreach (int number in new[] { 0, 1, 2 })
            {
                Control column = stage.Column(number);
                Assert.That((column.IsHidden, column.IsDim, column.IsUnseen, column.NeverHasKeys),
                    Is.EqualTo((false, false, true, true)), $"column {number}");
                Assert.That((column.Y, column.Width), Is.EqualTo((30, 120)));
            }
        }

        [TestCase(0, "ReallyEasy NormalDifficulty WayTooHard")]
        [TestCase(1, "list")]
        [TestCase(2, "EmptySlot EmptySlot EmptySlot EmptySlot EmptySlot EmptySlot EmptySlot EmptySlot EmptySlot")]
        public void PointingAtAColumnShowsWhatIsInIt(int number, string seen)
        {
            stage.Open();
            stage.PointAtColumn(number == 0 ? 1 : 0);
            stage.Taken();

            Control column = stage.PointAtColumn(number);

            Assert.That(string.Join(" ", stage.Seen), Is.EqualTo(seen));
            Assert.That(stage.Board.Controls.Where(one => !one.IsUnseen).All(one => !one.IsDim));
            Assert.That(column.IsHidden, "the button over the chosen one");
            Assert.That(stage.Board.Controls.Where(one => one.Height == 220).Count(one => one.IsHidden), Is.EqualTo(1));
            Assert.That(stage.Taken(), Is.Empty);
        }

        [Test]
        public void AColumnStaysChosenWhenThePointerIsElsewhere()
        {
            stage.Open();
            stage.PointAtColumn(1);

            stage.Frame();

            Assert.That(stage.Seen, Is.EqualTo(new[] { "list" }));
        }

        [Test]
        public void AControlOfTheColumnBeforeLosesTheKeys()
        {
            stage.Open(1);

            stage.PointAtColumn(0);
            Assert.That(stage.WithKeys, Is.EqualTo("NormalDifficulty"));
            stage.Desk.WhyNotSave = SaveHindrance.None;
            stage.Page.Hide();
            stage.Page.Open(stage.Desk);
            stage.Page.Show(0);
            stage.Frame();
            stage.PointAtColumn(0);
            stage.Board.WithKeys = stage.Button("WayTooHard");
            stage.PointAtColumn(1);

            Assert.That(stage.WithKeys, Is.EqualTo("nobody"));
            Assert.That(stage.Seen, Is.EqualTo(new[] { "list" }));
        }

        [TestCase(1, "NormalDifficulty", "pointer 225,134", new[] { false, true, true })]
        [TestCase(2, "nobody", "pointer 358,64", new[] { true, false, true })]
        [TestCase(3, "a (00:00)", "pointer 501,64", new[] { true, true, false })]
        [TestCase(4, "nobody", "", new[] { false, false, false })]
        public void TheItemChoosesAColumnAndDimsTheOthers(int item, string withKeys, string pointer, bool[] dim)
        {
            stage.Flow.Add(1, "a");
            stage.Page.Open(stage.Desk);
            stage.Taken();

            stage.Page.Show(item);
            Assert.That(stage.Seen, Is.Empty, "not before the first frame");
            stage.Frame();
            stage.Frame();

            Assert.That(stage.WithKeys, Is.EqualTo(withKeys));
            Assert.That(stage.Taken(), Is.EqualTo(pointer), "once");
            Assert.That(Names().Select(name => name.Contains(" dim")), Is.EqualTo(new[] { dim[0], dim[2], dim[1] }));
            Assert.That(Names().Count(name => name.Contains(" chosen")), Is.EqualTo(item == 4 ? 0 : 1));
        }

        [Test]
        public void WhatTheItemDimsStaysSoUntilTheMenuOpensAgain()
        {
            stage.Open(2);
            stage.Page.Hide();
            stage.Page.Show(0);
            stage.Frame();

            stage.PointAtColumn(0);
            Assert.That(stage.Seen, Is.Empty, "still dim");
            stage.Page.Hide();
            stage.Open();
            stage.PointAtColumn(0);

            Assert.That(stage.Seen, Does.Contain("WayTooHard"));
        }

        [Test]
        public void ForSavingWhenOneMayNotOnlyTheOthersAreDim()
        {
            stage.Desk.WhyNotSave = SaveHindrance.Forbidden;

            stage.Open(3);

            Assert.That(stage.Seen, Is.Empty);
            Assert.That(Names().All(name => name.Contains(" dim")));
            Assert.That((stage.Page.First, stage.Page.Last), Is.EqualTo(((Control)null, (Control)null)));
            Assert.That(stage.Page.LetsPass, "so Tab leads on past the page");
        }

        [TestCase(SaveHindrance.NoGame, "YouCannotSaveNow")]
        [TestCase(SaveHindrance.LeaderHeld, "YouCannotSaveNow")]
        [TestCase(SaveHindrance.Forbidden, "YouCannotSaveNow")]
        [TestCase(SaveHindrance.WrongPlace, ONLY_AT_PLACE)]
        public void WhereOneMayNotSaveTheColumnSaysWhy(SaveHindrance why, string said)
        {
            stage.Desk.WhyNotSave = why;
            stage.Desk.Story.Variables.Set(DIFFICULTY, 2.0);
            stage.Open();

            Control column = stage.PointAtColumn(2);

            Assert.That((column.Help, column.IsHidden, column.IsDim), Is.EqualTo((said, false, false)));
            Assert.That(stage.Seen, Is.Empty);
            Assert.That(Names()[1], Is.EqualTo("name SaveUniverse 494,30 dim"));
            Assert.That((stage.Column(0).Help, stage.Column(1).Help), Is.EqualTo(((string)null, (string)null)));
        }

        [TestCase(1, 0f, 0, false)]
        [TestCase(2, 0f, 0, true)]
        [TestCase(3, 0f, 0, true)]
        [TestCase(3, 1f, 0, false)]
        [TestCase(3, 0f, 1, false)]
        public void WhereOneMaySaveGoesByWhatTheSettingsSayNow(int difficulty, float always, int place, bool isDim)
        {
            stage.Desk.WhyNotSave = isDim ? SaveHindrance.None : SaveHindrance.WrongPlace;
            stage.Desk.Story.Variables.Set(DIFFICULTY, difficulty);
            stage.Desk.Story.Variables.Set(PLACE, place);
            stage.Settings.Set("u_savealways", isDim ? 1f : 0f);
            stage.Open();

            stage.Settings.Set("u_savealways", always);
            stage.Frame();

            Assert.That(stage.Column(2).Help, Is.EqualTo(isDim ? ONLY_AT_PLACE : null));
            Assert.That(Names()[1].Contains(" dim"), Is.EqualTo(isDim));
        }

        [Test]
        public void ThePlaceToSaveCountsForOneMenuOnly()
        {
            stage.Desk.Story.Variables.Set(DIFFICULTY, 2.0);
            stage.Desk.Story.Variables.Set(PLACE, 1.0);
            stage.Open();
            Assert.That(stage.Column(2).Help, Is.Null);
            Assert.That(stage.Desk.Story.Variables.Number(PLACE), Is.Zero);

            stage.Page.Hide();
            stage.Open();

            Assert.That(stage.Column(2).Help, Is.EqualTo(ONLY_AT_PLACE));
        }

        [Test]
        public void ThePageIsAlwaysThereAndNeverHoldsOneBack()
        {
            stage.Desk.WhyNotSave = SaveHindrance.NoGame;
            stage.Open();

            Assert.That((stage.Page.Name, stage.Page.Help), Is.EqualTo(("Universe", "StartOrLoadUniverse")));
            Assert.That((stage.Page.CanOpen, stage.Page.MayLeave(true, null), stage.Page.MayLeave(false, null)),
                Is.EqualTo((true, true, true)));
            Assert.That(stage.Taken(), Is.Empty, "no photograph outside a game");
            stage.Page.Hide();
            Assert.That(stage.Board.Controls, Is.Empty);
        }

        [Test]
        public void TheColumnsArePaintedInTheirOrderAndLooks()
        {
            stage.Settings.Set("u_usefancy2dgraphics", 1f);
            stage.Desk.WhyNotSave = SaveHindrance.Forbidden;
            stage.Open();
            stage.PointAtColumn(0);

            Assert.That(stage.Under(stage.Page).Take(4), Is.EqualTo(new[]
            {
                "panel 208,255 size 406,202",
                "column 208,30 size 120,220 picture 1 chosen",
                "column 494,30 size 120,220 picture 2 dim",
                "column 351,30 size 120,220 picture 0",
            }));
            Assert.That(Names(), Is.EqualTo(new[]
            {
                "name NewUniverse 208,30 chosen", "name SaveUniverse 494,30 dim", "name RestoreUniverse 351,30",
            }));
        }

        [Test]
        public void WithPlainGraphicsTheColumnsHaveNoPicture()
        {
            stage.Open();

            Assert.That(stage.Under(stage.Page), Has.Length.EqualTo(4));
            Assert.That(stage.Under(stage.Page)[1], Is.EqualTo("column 208,30 size 120,220 no picture"));
        }

        [TestCase(1f, 0f)]
        [TestCase(0f, 1f)]
        public void SlotsAndDifficultiesHaveABackWithTheFancyPicturesOnly(float first, float then)
        {
            stage.Settings.Set("u_usefancy2dgraphics", first);
            stage.Page.Open(stage.Desk);
            stage.Page.Show(0);
            Assert.That(Backs(), Is.EqualTo(first * 12f), "as the page is shown");

            stage.Settings.Set("u_usefancy2dgraphics", then);
            stage.Frame();

            Assert.That(Backs(), Is.EqualTo(then * 12f), "as the setting changes");
        }

        [TestCase(0)]
        [TestCase(1)]
        [TestCase(2)]
        public void WithoutFontsAllElseIsPainted(int column)
        {
            stage.Flow.Add(1, "a");
            stage.Open();
            stage.PointAtColumn(column);
            stage.Painter.HasFonts = false;
            foreach (Control one in stage.Board.Controls.Where(one => !one.IsUnseen).Append(null))
            {
                stage.Board.WithKeys = one;
                stage.List.Chosen = 0;

                Assert.That(stage.Under(stage.Page), Does.Contain("fill 208,255 614,265: 48 48 48 255"));
            }
        }

        private string[] Names() => stage.Over(stage.Page);

        private int Backs() => new[] { "ReallyEasy", "NormalDifficulty", "WayTooHard" }.Select(stage.Button)
            .Concat(stage.Slots()).Count(one => one.HasBack);
    }
}

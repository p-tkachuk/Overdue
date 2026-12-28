using NUnit.Framework;
using Overdue.Painting;
using Overdue.Shops;

namespace Overdue.Tests
{
    /// <summary>What the player does on the page of the goals, and what is painted there.</summary>
    [TestFixture]
    public sealed class GoalsUseTests
    {
        private const int CURRENT = 1, SUNDER = 2, KRAPTON = 3;
        private const string EVERYTHING = "fs_minus.tga ViewQuestOverview", OVERVIEW = "fs_plus.tga ViewExpandedQuests";

        private static readonly string[] ALL_HEADS = { " @ Live", "//-", " @ Find a key", "//-", " @ Eat" };

        private GoalsStage stage;

        [SetUp]
        public void SetUp() => stage = new GoalsStage().Fill();

        [Test]
        public void HeChoosesAnArea()
        {
            stage.Open();
            (stage.Goals.Top, stage.Information.Top) = (4, 5);

            stage.Choose(KRAPTON);

            Assert.That(stage.Goals.Lines, Is.EqualTo(new[] { " @ Live", "//-", " @ Eat", "   @ Cook" }));
            Assert.That(stage.Information.Lines, Is.EqualTo(new[] { "about _krapton" }));
            Assert.That((stage.Goals.Top, stage.Information.Top), Is.EqualTo((0, 0)));
            Assert.That(stage.Looks, Is.EqualTo($"QuestsFor(Krapton) InformationFor(Krapton) {EVERYTHING}"));
            Assert.That(stage.Machine.Heard(), Is.EqualTo("okay"));

            stage.Goals.Top = 1;
            stage.Choose(KRAPTON);
            Assert.That((stage.Goals.Top, stage.Goals.Lines.Count), Is.EqualTo((0, 4)), "once more the same");
            Assert.That(stage.Machine.Heard(), Is.EqualTo("okay"));
        }

        [Test]
        public void WithoutACurrentAreaEverythingStays()
        {
            stage.Open();
            stage.Choose(KRAPTON);
            stage.Goals.Top = 2;
            stage.Machine.Heard();

            stage.Choose(CURRENT);
            Assert.That((stage.Goals.Top, stage.Goals.Lines.Count), Is.EqualTo((2, 4)));
            Assert.That(stage.Information.Lines, Is.EqualTo(new[] { "about _krapton" }));
            Assert.That(stage.Goals.Help, Is.EqualTo("QuestsFor(Krapton)"));
            Assert.That(stage.Areas.Chosen, Is.EqualTo(CURRENT));
            Assert.That(stage.Machine.Heard(), Is.EqualTo("okay"));

            stage.Page.Press("-", HeldKeys.None);
            Assert.That(stage.Goals.Lines, Is.EqualTo(new[] { " @ Live", "//-", " @ Eat" }));
        }

        [Test]
        public void TheCurrentAreaIsShownByItsOwnName()
        {
            stage.Desk.Story.Variables.Set("current_planet", 3);
            stage.Open();

            stage.Choose(CURRENT);
            Assert.That(stage.Looks, Is.EqualTo($"QuestsFor(Sunder) InformationFor(Sunder) {EVERYTHING}"));
            Assert.That(stage.Areas.Chosen, Is.EqualTo(CURRENT));

            stage.Button.Clicked();
            Assert.That(stage.Goals.Lines, Is.EqualTo(new[] { " @ Live", "//-", " @ Find a key" }));
        }

        [Test]
        public void TheButtonGoesToTheOverviewAndBack()
        {
            stage.Open();
            stage.Choose(SUNDER);
            stage.Machine.Heard();
            (stage.Goals.Top, stage.Information.Top) = (4, 5);

            stage.Button.Clicked();
            Assert.That(stage.Goals.Lines, Is.EqualTo(new[] { " @ Live", "//-", " @ Find a key" }));
            Assert.That(stage.Looks, Is.EqualTo($"QuestsFor(Sunder) InformationFor(Sunder) {OVERVIEW}"));
            Assert.That((stage.Goals.Top, stage.Information.Top), Is.EqualTo((0, 0)));
            Assert.That(stage.Information.Lines, Has.Count.EqualTo(1));
            Assert.That(stage.Machine.Heard(), Is.EqualTo("okay"));

            stage.Button.Clicked();
            Assert.That(stage.Goals.Lines, Has.Count.EqualTo(7));
            Assert.That(stage.Looks, Does.EndWith(EVERYTHING));
        }

        [TestCase("+", true)]
        [TestCase("=", true)]
        [TestCase("KP_PLUS", true)]
        [TestCase("-", false)]
        [TestCase("KP_MINUS", false)]
        public void KeysDoItToo(string key, bool isEverything)
        {
            stage.Open();
            if (isEverything)
            {
                stage.Button.Clicked();
            }

            foreach (HeldKeys held in new[] { HeldKeys.None, HeldKeys.Shift, HeldKeys.Control })
            {
                stage.Machine.Heard();
                stage.Goals.Top = 1;
                Assert.That(stage.Page.Press(key, held), Is.True);
                Assert.That(stage.Goals.Lines, Has.Count.EqualTo(isEverything ? 10 : 5));
                Assert.That(stage.Goals.Top, Is.EqualTo(0));
                Assert.That(stage.Looks, Does.EndWith(isEverything ? EVERYTHING : OVERVIEW));
                Assert.That(stage.Machine.Heard(), Is.EqualTo("okay"), $"with {held}");
            }
        }

        [Test]
        public void OtherKeysAreNotForThePage()
        {
            stage.Open();

            Assert.That(stage.Page.Press("ENTER", HeldKeys.None), Is.False);
            Assert.That(stage.Page.Press("a", HeldKeys.None), Is.False);
            Assert.That(stage.Machine.Heard(), Is.Empty);
        }

        [Test]
        public void AMenuThatClosedWithTheOverviewListsOnlyThatAtFirst()
        {
            stage.Open();
            stage.Button.Clicked();
            stage.Machine.Heard();

            stage.OpenAgain();
            Assert.That(stage.Goals.Lines, Is.EqualTo(ALL_HEADS));
            Assert.That(stage.Looks, Does.EndWith(EVERYTHING), "but it says that this is everything");
            Assert.That(stage.Painter.Read(stage.Page.PaintUnder)[1], Does.Contain("QuestsExpanded"));

            stage.Button.Clicked();
            Assert.That(stage.Goals.Lines, Is.EqualTo(ALL_HEADS), "the click does what the button says");
            Assert.That(stage.Looks, Does.EndWith(OVERVIEW));

            stage.Desk.Story = new Overdue.Stories.Story();
            stage.OpenAgain();
            Assert.That(stage.Goals.Lines, Is.EqualTo(ALL_HEADS), "in the next story too");
            stage.OpenAgain();
            Assert.That(stage.Goals.Lines, Has.Count.EqualTo(10), "this time it closed with everything");
        }

        [Test]
        public void AnAreaChosenAfterThatIsListedWithAllItsParts()
        {
            stage.Open();
            stage.Button.Clicked();
            stage.OpenAgain();

            stage.Choose(KRAPTON);

            Assert.That(stage.Goals.Lines, Is.EqualTo(new[] { " @ Live", "//-", " @ Eat", "   @ Cook" }));
            Assert.That(stage.Looks, Does.EndWith(EVERYTHING));
        }

        [Test]
        public void PointingAtAnotherRowIsHeard()
        {
            stage.Open();

            Assert.That(stage.HeardOver(0), Is.EqualTo("move"));
            Assert.That(stage.HeardOver(0), Is.Empty);
            Assert.That(stage.HeardOver(2), Is.EqualTo("move"));
            Assert.That(stage.HeardOver(-1), Is.Empty);
            Assert.That(stage.HeardOver(2), Is.EqualTo("move"));
            Assert.That(stage.Goals.Help, Is.EqualTo("QuestsFor(AllAreas)"), "nothing is chosen by that");
        }

        [Test]
        public void TheRowIsRememberedWhileAnotherPageIsShown()
        {
            stage.Open();
            stage.HeardOver(2);
            stage.Page.Hide();
            stage.Page.Show(0);
            Assert.That(stage.HeardOver(2), Is.Empty);

            stage.OpenAgain();
            Assert.That(stage.HeardOver(2), Is.EqualTo("move"));
        }

        [Test]
        public void Painting()
        {
            stage.Open();

            Assert.That(stage.Painter.Read(stage.Page.PaintUnder), Is.EqualTo(new[]
            {
                "fill 220,50 to 630,237 (1 1 1)", "panel 220,50 size 410,187 QuestsExpanded",
                "fill 220,280 to 630,433 (1 1 1)", "panel 220,280 size 410,153 Information",
                "fill 56,254 to 196,423 (1 1 1)", "panel 56,254 size 140,169 without title",
            }));
            Assert.That(stage.Painter.Read(stage.Page.PaintOver), Is.Empty);

            stage.Button.Clicked();
            Assert.That(
                stage.Painter.Read(stage.Page.PaintUnder)[1], Is.EqualTo("panel 220,50 size 410,187 Quests"));
        }

        [Test]
        public void TheFrameOfWhatHasTheKeysIsLit()
        {
            stage.Open();
            Control[] all = { stage.Goals, stage.Information, stage.Areas, stage.Button };
            for (int at = 0; at < all.Length; at++)
            {
                stage.Board.WithKeys = all[at];
                string[] painted = stage.Painter.Read(stage.Page.PaintUnder);
                for (int panel = 0; panel < 3; panel++)
                {
                    Assert.That(painted[panel * 2 + 1].EndsWith(" lit"), Is.EqualTo(panel == at), $"{panel}, {at}");
                }
            }
        }

        [Test]
        public void AGoalWithoutATextHasOnlyThePartsBelowIt()
        {
            var child = new Goal("child", "Ask a child", new Goal[0]);
            var bread = new Goal("bread", "Buy bread", new[] { new Goal("baker", null, new[] { child }) });
            stage.Quests.Listed.Clear();
            stage.Quests.Listed.Add((null, bread));

            stage.Open();

            Assert.That(stage.Goals.Lines, Is.EqualTo(new[] { " @ Buy bread", "     @ Ask a child" }));
        }

        [Test]
        public void WithoutGoalsItSaysSo()
        {
            const string SAID = "_anox10 in the middle of 220,50 size 410,187: NoGoals";
            stage.Quests.Listed.Clear();
            stage.Open();
            Assert.That(stage.Painter.Read(stage.Page.PaintUnder), Has.Length.EqualTo(7).And.Some.EqualTo(SAID));
            Assert.That(stage.Painter.Read(stage.Page.PaintUnder)[6], Is.EqualTo(SAID));

            stage.Painter.HasFonts = false;
            Assert.That(stage.Painter.Read(stage.Page.PaintUnder), Has.Length.EqualTo(6));
        }
    }
}

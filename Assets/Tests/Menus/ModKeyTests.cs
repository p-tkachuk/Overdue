using NUnit.Framework;
using Overdue.Flow;
using Overdue.Painting;
using Overdue.Showing;

namespace Overdue.Tests
{
    /// <summary>Where Tab, left and right lead from the two lists.</summary>
    [TestFixture]
    public sealed class ModKeyTests
    {
        private const string TAB = "TAB", LEFT = "LEFTARROW", RIGHT = "RIGHTARROW";

        private ModStage stage;

        [SetUp]
        public void SetUp() => stage = new ModStage();

        [TearDown]
        public void TearDown() => stage.Dispose();

        [TestCase(TAB, HeldKeys.None)]
        [TestCase(LEFT, HeldKeys.None)]
        [TestCase(RIGHT, HeldKeys.None)]
        [TestCase(LEFT, HeldKeys.Shift)]
        public void EachLeadsFromOneListToTheOther(string key, HeldKeys held)
        {
            stage.Fill().Open();
            Enter("games");

            Assert.That(stage.Page.Press(key, held));
            Assert.That(stage.Seen, Is.EqualTo(new[] { "scenes" }), "before the next frame");
            Assert.That(stage.WithKeys, Is.EqualTo("scenes"));
            Assert.That(stage.Board.GoneTo, Is.EqualTo(stage.Control("scenes")), "the pointer goes along");

            stage.Frame();
            Assert.That(stage.Page.Press(key, held));
            Assert.That(stage.WithKeys, Is.EqualTo("games"));
        }

        [Test]
        public void ShiftWithTabLeadsBackAndThenOut()
        {
            stage.Fill().Open();
            Enter("scenes");

            Assert.That(stage.Page.Press(TAB, HeldKeys.Shift));
            Assert.That(stage.WithKeys, Is.EqualTo("games"));
            Assert.That(stage.Page.Press(TAB, HeldKeys.Shift), Is.False);
        }

        [TestCase("games", HeldKeys.None)]
        [TestCase("games", HeldKeys.Shift)]
        [TestCase("scenes", HeldKeys.None)]
        [TestCase("scenes", HeldKeys.Shift)]
        public void WhenTheOtherListIsEmptyTabLeadsOut(string only, HeldKeys held)
        {
            OpenWithOnly(only);
            Enter(only);

            Assert.That(stage.Page.Press(TAB, held), Is.False);
            stage.PointAtNothing();
            Assert.That(stage.Seen, Is.Empty, "no column is chosen any more");
        }

        [TestCase(HeldKeys.None)]
        [TestCase(HeldKeys.Shift)]
        public void OutIsToTheNextBar(HeldKeys held)
        {
            var bar = new PushButton(0, 100);
            stage.Desk.NextBar = bar;
            OpenWithOnly("scenes");
            stage.Board.Add(bar);
            Enter("scenes");

            Assert.That(stage.Page.Press(TAB, held), "the frame has done it");
            Assert.That(stage.Board.GoneTo, Is.EqualTo(bar));
            stage.Frame();
            Assert.That(stage.Seen, Has.None.EqualTo("scenes"), "no column is chosen any more");
        }

        [Test]
        public void AWantedColumnIsNotLostByAnEarlierWayOut()
        {
            OpenWithOnly("games");
            Enter("games");
            stage.Page.Press(TAB, HeldKeys.None);

            stage.Page.Hide();
            stage.Board.PointedAt = stage.Board.WithKeys = null;
            stage.Open(1);

            Assert.That(stage.Seen, Is.EqualTo(new[] { "games" }), "behind the first frame too");
        }

        [Test]
        public void ControlChangesNothing()
        {
            stage.Fill().Open();
            Enter("games");
            Assert.That(stage.Page.Press(TAB, HeldKeys.Shift | HeldKeys.Control), Is.False, "that leads out");
            Assert.That(stage.WithKeys, Is.EqualTo("games"));
            Assert.That(stage.Page.Press(TAB, HeldKeys.Control));
            Assert.That(stage.WithKeys, Is.EqualTo("scenes"));
        }

        [TestCase("games", LEFT)]
        [TestCase("games", RIGHT)]
        [TestCase("scenes", LEFT)]
        [TestCase("scenes", RIGHT)]
        public void WhenTheOtherListIsEmptyTheArrowsDoNothing(string only, string key)
        {
            OpenWithOnly(only);
            Enter(only);

            Assert.That(stage.Page.Press(key, HeldKeys.None), "nobody else gets it either");
            stage.Frame();
            Assert.That(stage.WithKeys, Is.EqualTo(only));
            Assert.That(stage.Seen, Is.EqualTo(new[] { only }));
        }

        [Test]
        public void TheColumnStaysWhenAListHasTheKeysAgain()
        {
            OpenWithOnly("games");
            Enter("games");

            stage.Page.Press(TAB, HeldKeys.None);
            stage.Frame();
            Assert.That(stage.Seen, Is.EqualTo(new[] { "games" }), "the frame led him nowhere");

            stage.PointAtNothing();
            Assert.That(stage.Seen, Is.EqualTo(new[] { "games" }), "and he has long forgotten the key");
        }

        [TestCase(TAB, HeldKeys.None)]
        [TestCase(TAB, HeldKeys.Shift)]
        [TestCase(LEFT, HeldKeys.None)]
        [TestCase(RIGHT, HeldKeys.None)]
        public void WhileHePointsAtNothingTheKeysDoNothing(string key, HeldKeys held)
        {
            stage.Fill().Open();
            Enter("scenes");
            stage.PointAtNothing();

            Assert.That(stage.Page.Press(key, held), Is.False, "whichever list had the keys last");
            stage.Frame();
            Assert.That(stage.WithKeys, Is.EqualTo("nobody"));
            Assert.That(stage.Seen, Is.EqualTo(new[] { "scenes" }), "the column stays");

            stage.PointAt("scenes");
            Assert.That(stage.Page.Press(TAB, HeldKeys.None));
            Assert.That(stage.WithKeys, Is.EqualTo("games"));
        }

        [Test]
        public void FromWhatIsNotThePagesNoKeyIsTaken()
        {
            stage.Fill().Open();
            Assert.That(stage.Page.Press(TAB, HeldKeys.None), Is.False, "nobody has had the keys yet");

            Enter("games");
            var other = new PushButton(0, 400);
            stage.Board.Add(other);
            stage.Board.WithKeys = other;
            stage.Frame();

            Assert.That(stage.Page.Press(RIGHT, HeldKeys.None), Is.False);
        }

        [TestCase("ESCAPE")]
        [TestCase("ENTER")]
        [TestCase("PGDN")]
        public void OtherKeysAreNotThePages(string key)
        {
            stage.Fill().Open();
            Enter("games");

            Assert.That(stage.Page.Press(key, HeldKeys.None), Is.False);
        }

        [Test]
        public void HeComesInAtAListThatHasRows()
        {
            stage.Open();
            Assert.That((stage.Page.First, stage.Page.Last), Is.EqualTo(((Control)null, (Control)null)));
            Assert.That(stage.Page.LetsPass, "so Tab leads on past the page");

            stage.Page.Hide();
            stage.Fill().Open();
            Assert.That(stage.Page.First, Is.EqualTo(stage.Control("games")));
            Assert.That(stage.Page.Last, Is.EqualTo(stage.Control("scenes")));
            stage.Frame();
            Assert.That(stage.Seen, Is.Empty, "to ask for them is not to go there");

            stage.Page.Hide();
            stage.Flow.Scenes.Clear();
            stage.Open();
            Assert.That(stage.Page.Last, Is.EqualTo(stage.Control("games")));
        }

        [Test]
        public void WithoutGamesTheScenesComeFirst()
        {
            OpenWithOnly("scenes");

            Assert.That(stage.Page.First, Is.EqualTo(stage.Control("scenes")));
            Assert.That(stage.Page.Last, Is.EqualTo(stage.Control("scenes")));
        }

        private void Enter(string list)
        {
            stage.PointAt(list == "games" ? "Games" : "Scenes");
            stage.PointAt(list);
        }

        private void OpenWithOnly(string list)
        {
            if (list == "games")
            {
                stage.Register("Ball", "ball", "50:1");
            }
            else
            {
                stage.Flow.Scenes.Add(new SeenScene(7, "The fall", "fall"));
            }

            stage.Open();
        }
    }
}

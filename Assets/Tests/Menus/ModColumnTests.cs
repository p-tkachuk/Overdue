using System.Linq;
using System.Numerics;
using NUnit.Framework;
using Overdue.Flow;
using Overdue.Painting;

namespace Overdue.Tests
{
    /// <summary>The three columns: what is in them, and which one is chosen.</summary>
    [TestFixture]
    public sealed class ModColumnTests
    {
        private ModStage stage;

        [SetUp]
        public void SetUp() => stage = new ModStage();

        [TearDown]
        public void TearDown() => stage.Dispose();

        [Test]
        public void ThePageCanAlwaysBeOpenedAndLeft()
        {
            stage.Open();

            Assert.That(stage.Page.Name, Is.EqualTo("Mods"));
            Assert.That(stage.Page.Help, Is.EqualTo("ModsMenuHelp"));
            Assert.That(stage.Page.CanOpen);
            Assert.That(stage.Page.HidesFoot, Is.False);
            Assert.That(stage.Page.MayLeave(true, () => Assert.Fail("it says yes at once")));
        }

        [Test]
        public void NoColumnIsChosenAtFirst()
        {
            stage.Fill().Open();

            Assert.That(stage.Seen, Is.Empty);
            Assert.That(stage.WithKeys, Is.EqualTo("nobody"));
        }

        [TestCase(1, "games")]
        [TestCase(3, "scenes")]
        public void AWantedColumnIsChosenAtOnce(int item, string list)
        {
            stage.Fill().Open(item);

            Assert.That(stage.Seen, Is.EqualTo(new[] { list }));
            Assert.That(stage.WithKeys, Is.EqualTo("nobody"));
            Assert.That(stage.Taken(), Is.Empty);
        }

        [Test]
        public void BothListsBeginAtTheTopWhenAMenuOpens()
        {
            stage.Fill().Open(1);
            PickList games = stage.List("games"), scenes = stage.List("scenes");
            (games.Top, scenes.Top) = (1, 1);

            stage.Page.Hide();
            stage.Page.Show(0);
            Assert.That((games.Top, scenes.Top), Is.EqualTo((1, 1)), "not when he comes back from another page");

            stage.Page.Hide();
            stage.Open();
            Assert.That((stage.List("games").Top, stage.List("scenes").Top), Is.EqualTo((0, 0)));
        }

        [TestCase(1, "NoApeArcadeGamesCurrentlyAvailable")]
        [TestCase(2, "NoUserCreatedPlanetsCurrentlyAvailable")]
        [TestCase(3, "NoInGameCinematicsCurrentlyAvailable")]
        public void OfAWantedColumnThatIsEmptyThatIsSaid(int item, string text)
        {
            stage.Open(item);

            Assert.That(stage.Seen, Is.Empty);
            Assert.That(stage.Taken(), Is.EqualTo($"say {text} 0.02"));
        }

        [Test]
        public void PointingAtAColumnChoosesIt()
        {
            stage.Fill().Open();

            stage.PointAt("Games");
            Assert.That(stage.Seen, Is.EqualTo(new[] { "games" }));

            stage.PointAtNothing();
            Assert.That(stage.Seen, Is.EqualTo(new[] { "games" }), "it stays when he points at something else");

            stage.PointAt("Scenes");
            Assert.That(stage.Seen, Is.EqualTo(new[] { "scenes" }));
            Assert.That(stage.Taken(), Is.Empty, "nothing is heard");
        }

        [Test]
        public void AClickOnAColumnDoesNothing()
        {
            stage.Fill().Open();
            stage.PointAt("Planets");

            ((PushButton)stage.Control("Planets")).Clicked?.Invoke();
            stage.Frame();

            Assert.That(stage.Taken(), Is.Empty);
        }

        [Test]
        public void AnEmptyColumnSaysWhyAndIsNotChosen()
        {
            stage.Flow.Scenes.Add(new SeenScene(7, "The fall", "fall"));
            stage.Open();
            stage.PointAt("Scenes");

            Assert.That(Help("Games"), Is.EqualTo("NoApeArcadeGamesCurrentlyAvailable"));
            Assert.That(Help("Planets"), Is.EqualTo("NoUserCreatedPlanetsCurrentlyAvailable"));
            Assert.That(Help("Scenes"), Is.Null);
            foreach (string empty in new[] { "Games", "Planets" })
            {
                stage.PointAt(empty);
                Assert.That(stage.Board.PointedAt?.Help, Is.EqualTo(Help(empty)), "he can point at it");
                Assert.That(stage.Seen, Is.EqualTo(new[] { "scenes" }), empty);
            }
        }

        [Test]
        public void WithoutScenesOnlyTheirColumnIsEmpty()
        {
            stage.Register("Ball", "ball", "50:1");
            stage.Open();

            Assert.That(Help("Scenes"), Is.EqualTo("NoInGameCinematicsCurrentlyAvailable"));
            Assert.That(Help("Games"), Is.Null);

            stage.PointAt("Scenes");
            Assert.That(stage.Seen, Is.Empty);
        }

        [Test]
        public void AListThatGetsTheKeysHasItsColumnChosen()
        {
            stage.Fill().Open();
            stage.PointAt("Games");

            stage.Board.WithKeys = stage.Control("scenes");
            stage.Frame();

            Assert.That(stage.Seen, Is.EqualTo(new[] { "scenes" }), "though he still points at the other one");
            Assert.That(stage.WithKeys, Is.EqualTo("scenes"));
        }

        [Test]
        public void AListLosesTheKeysWithItsColumn()
        {
            stage.Fill().Open();
            stage.PointAt("Games");
            stage.PointAt("games");
            Assert.That(stage.WithKeys, Is.EqualTo("games"));

            stage.PointAt("Scenes");

            Assert.That(stage.WithKeys, Is.EqualTo("nobody"));
        }

        [Test]
        public void TheListOfAColumnThatIsNotChosenWaitsUnseen()
        {
            stage.Fill().Open();
            stage.PointAt("Games");

            Control list = stage.Control("scenes");
            Assert.That((list.IsHidden, list.IsUnseen, list.IsDim), Is.EqualTo((false, true, true)));
            list = stage.Control("games");
            Assert.That((list.IsHidden, list.IsUnseen, list.IsDim), Is.EqualTo((false, false, false)));
            Assert.That(stage.Control("Games").IsHidden, "the button over the chosen column");
            Assert.That(stage.Control("Scenes").IsHidden, Is.False);
        }

        [TestCase("Games", 208)]
        [TestCase("Planets", 351)]
        [TestCase("Scenes", 494)]
        public void AButtonThatIsNotSeenLiesOverEachColumn(string name, int left)
        {
            stage.Fill().Open();

            var button = (PushButton)stage.Control(name);
            Assert.That((button.X, button.Y, button.Width, button.Height), Is.EqualTo((left, 30, 120, 220)));
            Assert.That(button.IsUnseen && button.NeverHasKeys);
        }

        [TestCase("games", 213, 165, "_anoxnarrow", "ChooseArcadeGameHelp")]
        [TestCase("scenes", 499, 168, "_anox6", "ChooseCinematicHelp")]
        public void TheListsLookAsTheyDo(string name, int left, int height, string font, string help)
        {
            stage.Fill().Open();

            PickList list = stage.List(name);
            Assert.That((list.X, list.Y, list.Width, list.Height), Is.EqualTo((left, 69, 110, height)));
            Assert.That((list.Font, list.Help), Is.EqualTo((font, help)));
            Assert.That(list.Columns, Is.EqualTo(new[] { 105 }));
            Assert.That(Rounded(list.TextColor ?? Vector4.Zero), Is.EqualTo("0 240 255 255"));
            Assert.That(Rounded(list.ChosenColor), Is.EqualTo("0 88 95 255"));
        }

        [Test]
        public void ARowIsANameOrATitle()
        {
            stage.Fill().Open();

            Assert.That(stage.Games, Is.EqualTo(new[] { "Ball", "Dice" }));
            Assert.That(
                stage.List("scenes").Rows.Select(row => row.Cells.Single()),
                Is.EqualTo(new[] { "The fall", "The rise" }));
        }

        [Test]
        public void ChosenRowsStayUntilTheMenuOpensAgain()
        {
            stage.Fill().Open();
            stage.Choose("games", 1);
            stage.Choose("scenes", 1);

            stage.Page.Hide();
            Assert.That(stage.Board.Controls, Is.Empty);
            stage.Page.Show(0);
            stage.Frame();

            Assert.That(stage.Seen, Is.Empty, "no column is chosen");
            Assert.That(stage.List("games").Chosen, Is.EqualTo(1));
            Assert.That(stage.List("scenes").Chosen, Is.EqualTo(1));

            stage.Page.Hide();
            stage.Flow.Scenes.RemoveAt(0);
            stage.Open();

            Assert.That(stage.List("games").Chosen, Is.LessThan(0));
            Assert.That(stage.List("scenes").Chosen, Is.LessThan(0));
            Assert.That(stage.List("scenes").Rows, Has.Count.EqualTo(1), "the list is asked for anew");
            Assert.That(stage.Games, Has.Length.EqualTo(2));
        }

        private static string Rounded(Vector4 color)
        {
            Vector4 whole = color * byte.MaxValue;
            return System.FormattableString.Invariant($"{whole.X:0} {whole.Y:0} {whole.Z:0} {whole.W:0}");
        }

        private string Help(string name) => stage.Control(name).Help;
    }
}

using System.Linq;
using System.Numerics;
using NUnit.Framework;
using Overdue.Painting;

namespace Overdue.Tests
{
    /// <summary>The setup of the keys: its list, how a key is caught, and where it goes.</summary>
    [TestFixture]
    public sealed class OptionKeyTests
    {
        private const string ASKS = "BackspaceToClear";
        private const string SILENCE = "say nothing";
        private const string UNTOLD = "SelectAnActionConfigure";

        private OptionStage stage;

        [SetUp]
        public void SetUp()
        {
            stage = new OptionStage();
            stage.Keys.Give(1, "a", "b", "MOUSE3");
            stage.Keys.Give(2, "c", string.Empty, string.Empty);
            stage.Keys.Give(3, string.Empty, "d", string.Empty);
        }

        [Test]
        public void TheListHasEightActionsWithTheirKeys()
        {
            stage.OpenSetup("ConfigureKeyboard");

            PickList list = stage.List;
            Assert.That((list.X, list.Y, list.Width, list.Height), Is.EqualTo((208, 300, 406, 145)));
            Assert.That(list.Font, Is.EqualTo("_anox10"));
            Assert.That(list.Columns, Is.EqualTo(new[] { 140, 90, 90 }));
            Assert.That(list.TextColor, Is.EqualTo(new Vector4(0f, 240f, 255f, 255f) / 255f));
            Assert.That(list.ChosenColor, Is.EqualTo(new Vector4(0f, 88f, 95f, 255f) / 255f));
            Assert.That((list.Chosen, list.Top, list.Help), Is.EqualTo((-1, 0, UNTOLD)));
            Assert.That(Enumerable.Range(0, 8).Select(Row), Is.EqualTo(new[]
            {
                "MoveForward a b MOUSE3", "MoveLeft c -- --", "MoveRight -- d --", "MoveBack -- -- --",
                "WorldSkill -- -- --", "LastItem -- -- --", "CycleCharacters -- -- --", "WorldSelect -- -- --",
            }));
        }

        [TestCase(0, "MoveForward, MoveAwayFromCamera")]
        [TestCase(1, "MoveLeft, MoveTowardLeftEdgeOfScreen")]
        [TestCase(2, "MoveRight, MoveTowardRightEdgeOfScreen")]
        [TestCase(3, "MoveBack, MoveTowardCamera")]
        [TestCase(4, "WorldSkill, WorldSkillHelp")]
        [TestCase(5, "LastItem, LastItemHelp")]
        [TestCase(6, "CycleCharacters, MakeNextPartyMemberTheLeader")]
        [TestCase(7, "WorldSelect, WorldSelectHelp")]
        public void AChosenRowIsToldOf(int row, string told)
        {
            stage.OpenSetup("ConfigureKeyboard");

            Choose(row);

            Assert.That(stage.Taken(), Is.EqualTo($"sound movesel3.wav; {SILENCE}"));
            Assert.That(stage.List.Help, Is.EqualTo($"SelectToConfigure({told})"));
        }

        [Test]
        public void AStartedRowWaitsForAKey()
        {
            stage.OpenSetup("ConfigureKeyboard");
            stage.List.Started();
            Assert.That(stage.Desk.IsCatching, Is.False, "no row is chosen");

            Choose(5);
            stage.Taken();
            stage.List.Started();
            Assert.That(stage.Taken(), Is.EqualTo($"say {ASKS} for 900"));
            Assert.That((stage.Desk.IsCatching, stage.List.Help), Is.EqualTo((true, ASKS)));

            stage.Desk.Bring("x");

            Assert.That(stage.Taken(), Is.EqualTo(SILENCE), "and no sound");
            Assert.That((stage.Desk.IsCatching, stage.List.Chosen), Is.EqualTo((false, 5)));
            Assert.That(stage.List.Help, Is.EqualTo(UNTOLD), "though it is still chosen");
            Assert.That(Row(5), Is.EqualTo("LastItem x -- --"));
        }

        [TestCase("ESCAPE", true)]
        [TestCase("BACKSPACE", false)]
        [TestCase("x", false)]
        public void ARowThatHasChangedIsNotToldOfAnyMore(string key, bool isTold)
        {
            stage.OpenSetup("ConfigureKeyboard");
            Choose(0);
            Give(0, "F1");
            Assert.That(stage.List.Help, Is.EqualTo(ASKS));

            stage.Desk.Bring(key);
            stage.Frame();

            Assert.That(stage.List.Help, isTold ? Does.StartWith("SelectToConfigure(") : Is.EqualTo(UNTOLD));
            Choose(0);
            Assert.That(stage.List.Help, Does.StartWith("SelectToConfigure("), "chosen once more, as by HOME");
            Choose(1);
            stage.Frame();
            Assert.That(stage.List.Help, Does.StartWith("SelectToConfigure(MoveLeft"));
        }

        [TestCase("Accept", false)]
        [TestCase("Defaults", false)]
        [TestCase("GameOptions", false)]
        [TestCase("list", true)]
        [TestCase(null, true)]
        public void ARowIsToldOfUntilHePointsAtSomethingElseOfThePage(string at, bool isTold)
        {
            stage.OpenSetup("ConfigureKeyboard");
            Give(3, "x");
            stage.PointAt("list");
            Choose(2);

            if (at == null)
            {
                stage.PointAtNothing();
            }
            else
            {
                stage.PointAt(at);
            }

            stage.PointAt("list");
            Assert.That(stage.List.Chosen, Is.EqualTo(2));
            Assert.That(stage.List.Help, isTold ? Does.StartWith("SelectToConfigure(") : Is.EqualTo(UNTOLD));
        }

        [TestCase("TAB", "TabKeyFixed")]
        [TestCase("tab", "TabKeyFixed")]
        [TestCase("UPARROW", "ArrowKeysFixed")]
        [TestCase("DOWNARROW", "ArrowKeysFixed")]
        [TestCase("LEFTARROW", "ArrowKeysFixed")]
        [TestCase("RIGHTARROW", "ArrowKeysFixed")]
        [TestCase("F1", "ThatKeyCannotBeAssigned")]
        [TestCase("F12", "ThatKeyCannotBeAssigned")]
        [TestCase("MOUSE1", "MouseButtonFixed")]
        [TestCase("MOUSE2", "MouseButtonFixed")]
        [TestCase("MOUSE3", "MouseButtonFixed")]
        public void SomeKeysAreRefusedAndHeIsAskedAgain(string key, string why)
        {
            stage.OpenSetup("ConfigureKeyboard");
            Start(3);
            stage.Taken();

            stage.Desk.Bring(key);

            Assert.That(stage.Taken(), Is.EqualTo($"sound failure.wav; say {why} for 2"));
            Assert.That((stage.Desk.IsCatching, stage.List.Help), Is.EqualTo((true, ASKS)));
            stage.Desk.Bring("x");
            Assert.That(Row(3), Is.EqualTo("MoveBack x -- --"));
        }

        [TestCase("ENTER")]
        [TestCase("f")]
        [TestCase("KP_UPARROW")]
        [TestCase("MWHEELUP")]
        [TestCase("SPACE")]
        [TestCase("DEL")]
        public void OthersAreTaken(string key)
        {
            stage.OpenSetup("ConfigureKeyboard");

            Give(3, key);

            Assert.That(Row(3), Is.EqualTo($"MoveBack {key} -- --"));
        }

        [Test]
        public void EscapeChangesNothing()
        {
            stage.OpenSetup("ConfigureKeyboard");
            Choose(0);
            Start(0);
            stage.Taken();

            stage.Desk.Bring("ESCAPE");
            stage.Frame();

            Assert.That((stage.Taken(), Row(0)), Is.EqualTo((SILENCE, "MoveForward a b MOUSE3")));
            Assert.That(stage.Desk.IsCatching, Is.False);
            Assert.That(stage.List.Help, Does.StartWith("SelectToConfigure"));
            Assert.That(stage.Button("Accept").IsDim);
        }

        // Each word is an action from 1 and the key it gets; then the rows of the first three.
        [TestCase("1x", "x b MOUSE3", "c -- --", "-- d --")]
        [TestCase("1x 1y", "x y MOUSE3", "c -- --", "-- d --")]
        [TestCase("1x 1y 1z", "z y MOUSE3", "c -- --", "-- d --")]
        [TestCase("2x", "a b MOUSE3", "c x --", "-- d --")]
        [TestCase("2x 2y", "a b MOUSE3", "y x --", "-- d --")]
        [TestCase("3x", "a b MOUSE3", "c -- --", "x d --")]
        [TestCase("1x 2x 1y", "y b MOUSE3", "c x --", "-- d --")]
        [TestCase("1x 2b 1y", "x y MOUSE3", "c b --", "-- d --")]
        [TestCase("1B", "a B MOUSE3", "c -- --", "-- d --")]
        [TestCase("3A", "-- b MOUSE3", "c -- --", "A d --")]
        [TestCase("1x 1BACKSPACE", "-- -- --", "c -- --", "-- d --")]
        [TestCase("1x 1BACKSPACE 1y", "y -- --", "c -- --", "-- d --")]
        [TestCase("2x 2BACKSPACE 2y 2z", "a b MOUSE3", "y z --", "-- d --")]
        [TestCase("1x 2y 1z", "x z MOUSE3", "c y --", "-- d --")]
        public void AKeyGoesToTheFirstTwoPlacesInTurnAndAwayFromOthers(string given, params string[] rows)
        {
            stage.OpenSetup("ConfigureKeyboard");

            foreach (string one in given.Split(' '))
            {
                Give(one[0] - '1', one.Substring(1));
            }

            Assert.That(Enumerable.Range(0, 3).Select(Row), Is.EqualTo(new[]
            {
                "MoveForward " + rows[0], "MoveLeft " + rows[1], "MoveRight " + rows[2],
            }));
        }

        [Test]
        public void TheSamePlacesAreNoChange()
        {
            stage.OpenSetup("ConfigureKeyboard");
            Give(1, "x");
            Assert.That(stage.Button("Accept").IsDim, Is.False);

            Give(1, "BACKSPACE");
            Give(1, "c");

            Assert.That(stage.Button("Accept").IsDim, "it is as it was");
            Give(2, "BACKSPACE");
            Give(2, "d");
            Assert.That(stage.Button("Accept").IsDim, Is.False, "the key is in another place");
        }

        [Test]
        public void AcceptedKeysAreChosenForAllEight()
        {
            stage.OpenSetup("ConfigureKeyboard");
            int reads = stage.Keys.Reads;
            Give(0, "x");
            Assert.That(stage.Taken(), Does.Not.Contain("gets"), "not before he accepts");
            Assert.That(stage.Keys.Reads, Is.EqualTo(reads));

            stage.Click("Accept");
            stage.Taken();
            stage.Desk.Answer(0);

            Assert.That(stage.Taken(), Is.EqualTo(
                "line1 gets x,b,MOUSE3; line2 gets c,,; line3 gets ,d,; line4 gets ,,; line5 gets ,,; line6 gets ,,; "
                + "line7 gets ,,; line8 gets ,,"));
        }

        [Test]
        public void DefaultsBringTheFirstKeysBackAndHaveToBeAcceptedToo()
        {
            stage.OpenSetup("ConfigureKeyboard");
            Give(0, "z");
            Give(1, "x");
            stage.Taken();

            stage.Click("Defaults");
            stage.Desk.Answer(0);
            stage.Frame();

            Assert.That(Enumerable.Range(0, 4).Select(Row), Is.EqualTo(new[]
            {
                "MoveForward p q MOUSE2", "MoveLeft r -- --", "MoveRight -- -- --", "MoveBack -- -- --",
            }));
            Assert.That(stage.Button("Accept").IsDim, Is.False);
            Assert.That(stage.Taken(), Does.Not.Contain("gets"));
            Assert.That((stage.List.Chosen, stage.List.Help), Is.EqualTo((-1, UNTOLD)));
            Give(0, "y");
            Assert.That(Row(0), Is.EqualTo("MoveForward y q MOUSE2"), "there is no last key any more");
        }

        [Test]
        public void EachTimeItBeginsWithNothingChosenAndNoKeyWanted()
        {
            stage.OpenSetup("ConfigureKeyboard");
            Choose(3);
            Start(3);

            stage.Page.Hide();
            stage.OpenSetup("ConfigureKeyboard");

            Assert.That((stage.List.Chosen, stage.List.Help), Is.EqualTo((-1, UNTOLD)));
        }

        [Test]
        public void WaysGoRoundThroughTheButtons()
        {
            stage.OpenSetup("ConfigureKeyboard");
            Give(0, "x");
            stage.Board.WithKeys = stage.List;

            Assert.That(new[] { "TAB", "TAB", "TAB", "TAB" }.Select(key => stage.Press(key)),
                Is.EqualTo(new[] { "Accept", "Cancel", "Defaults", "list" }));
            Assert.That(new[] { 0, 1, 2, 3 }.Select(_ => stage.Press("TAB", HeldKeys.Shift)),
                Is.EqualTo(new[] { "Defaults", "Cancel", "Accept", "list" }));
            Assert.That(new[] { "LEFTARROW", "RIGHTARROW" }.Select(key => stage.Press(key)),
                Is.EqualTo(new[] { "list", "list" }), "not out of the page");
            stage.Press("TAB");
            Assert.That(new[] { "RIGHTARROW", "RIGHTARROW", "RIGHTARROW", "LEFTARROW", "LEFTARROW", "LEFTARROW" }
                .Select(key => stage.Press(key)),
                Is.EqualTo(new[] { "Cancel", "Defaults", "Accept", "Defaults", "Cancel", "Accept" }));
            Assert.That(new[] { "UPARROW", "DOWNARROW" }.Select(key => stage.Press(key)), Is.All.EqualTo("out"));
        }

        private string Row(int number) => string.Join(" ", stage.List.Rows[number].Cells);

        private void Choose(int row)
        {
            stage.List.Chosen = row;
            stage.List.HasChosen();
        }

        private void Start(int row)
        {
            stage.List.Chosen = row;
            stage.List.Started();
        }

        private void Give(int row, string key)
        {
            Start(row);
            stage.Desk.Bring(key);
            stage.Frame();
        }
    }
}

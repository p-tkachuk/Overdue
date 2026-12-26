using System.Linq;
using System.Text;
using NUnit.Framework;
using Overdue.Painting;

namespace Overdue.Tests
{
    /// <summary>The commands that make controls, change them and take them away.</summary>
    public class ControlCommandTests
    {
        private ControlStage stage;

        [SetUp]
        public void SetUp() => stage = new ControlStage();

        [Test]
        public void ALineMakesAControlWithItsProperties()
        {
            stage.Start(
                "CreateAPE2DControl push a 10 20 width=60 height=30 font=plain message=\"Go on\" normal=game/a.tga "
                + "bright=\"/game/b.tga\" depressed=/game/c.tga nodrawflag=TRUE");
            var button = (PushButton)At(10, 20);
            Assert.That((button.X, button.Y, button.Width, button.Height), Is.EqualTo((10, 20, 60, 30)));
            Assert.That((button.Font, button.Text), Is.EqualTo(("plain", "Go on")));
            Assert.That(
                (button.Picture, button.BrightPicture, button.PressedPicture),
                Is.EqualTo(("game/a.tga", "game/b.tga", "game/c.tga")));
            Assert.That((button.IsUnseen, button.IsDim, button.NeverHasKeys), Is.EqualTo((true, false, false)));
        }

        [Test]
        public void WhatIsLeftOutIsAsAControlHasIt()
        {
            stage.Start("CreateAPE2DControl push a 10 20");
            var button = (PushButton)At(10, 20);
            Assert.That((button.Width, button.Height, button.Font), Is.EqualTo((100, 50, Control.USUAL_FONT)));
            Assert.That((button.Text, button.Picture), Is.EqualTo((string.Empty, (string)null)));
        }

        [TestCase("CreateAPE2DControl  push  a  10  20   message=\"one  two\"  height=30", "one  two", 30)]
        [TestCase("CreateAPE2DControl push \"a\" 10 20 height=\"30\" message=\"one two", "one two", 30)]
        [TestCase("CreateAPE2DControl push a 10 20 message=one two height=30", "one", 30)]
        [TestCase("CreateAPE2DControl push a 10 20 message=\"a=b\" height=30 colour=7", "a=b", 30)]
        public void WordsArePartedByBlanksOutsideOfQuotes(string line, string text, int height)
        {
            stage.Start(line);
            var button = (PushButton)At(10, 20);
            Assert.That((button.Text, button.Height), Is.EqualTo((text, height)));
        }

        [Test]
        public void ThreeKindsAreKnown()
        {
            stage.Start(
                "CreateAPE2DControl push a 0 0", "CreateAPE2DControl textbox b 200 0",
                "CreateAPE2DControl progress c 400 0 current=17.9", "CreateAPE2DControl edit d 0 200",
                "CreateAPE2DControl push e 200");
            Assert.That(At(0, 0), Is.TypeOf<PushButton>());
            Assert.That(At(200, 0), Is.TypeOf<TextBox>());
            Assert.That(((ProgressBar)At(400, 0)).Percent, Is.EqualTo(17));
            Assert.That(At(0, 200), Is.Null);
        }

        [Test]
        public void NumbersCanBeNamesOfVariables()
        {
            stage.With("2:1", "CreateAPE2DControl textbox a X[2] 220.9 width=wide line_height=high height=48.9")
                .Start();
            stage.Dialogs.Run.Set("X[2]", 40.9);
            stage.Dialogs.Run.Set("wide", 70.9);
            stage.Dialogs.Run.Set("high", 12.9);
            stage.Dialogs.Do("2:1");
            var box = (TextBox)At(41, 221);
            Assert.That(
                (box.X, box.Y, box.Width, box.Height, box.LineHeight), Is.EqualTo((40, 220, 70, 48, 12)));
        }

        [Test]
        public void ALabelIsTakenUntilItsControlIsGone()
        {
            stage.With("2:1", "CreateAPE2DControl push a 200 0", "CreateAPE2DControl push A 400 0")
                .With("2:2", "RemoveAPE2DControl a", "RemoveAPE2DControl nobody", "CreateAPE2DControl push a 200 0")
                .Start("CreateAPE2DControl push a 0 0");
            stage.Dialogs.Do("2:1");
            Assert.That(At(0, 0), Is.Not.Null);
            Assert.That(At(200, 0), Is.Null);
            Assert.That(At(400, 0), Is.Not.Null);
            stage.Dialogs.Do("2:2");
            Assert.That(At(0, 0), Is.Null);
            Assert.That(At(200, 0), Is.Not.Null);
        }

        [Test]
        public void AControlCanBeChanged()
        {
            stage.With("2:1", "ModifyAPE2DControl a dimflag=true", "ModifyAPE2DControl A height=1")
                .With("2:2", "ModifyAPE2DControl a dimflag=no nodrawflag=true holdfocusflag=false message=\"cost$\"")
                .Start("CreateAPE2DControl push a 0 0");
            var button = (PushButton)At(0, 0);
            stage.Dialogs.Do("2:1");
            Assert.That((button.IsDim, button.Height), Is.EqualTo((true, 50)));
            stage.Dialogs.Do("2:2");
            Assert.That((button.IsDim, button.IsUnseen, button.NeverHasKeys), Is.EqualTo((false, true, true)));

            // Only the line that makes a control looks for a text of that name.
            Assert.That(button.Text, Is.EqualTo("cost$"));
        }

        [Test]
        public void ATextCanStandInAVariable()
        {
            stage.Dialogs.Add("game/some.txt", Encoding.ASCII.GetBytes("one\r\ntwo."));
            stage.With(
                "2:1", "CreateAPE2DControl push a 0 0 message=say$",
                "CreateAPE2DControl textbox b 200 0 addfile=\"where$\"").Start();
            stage.Dialogs.Run.Set("say$", "Hello");
            stage.Dialogs.Run.Set("where$", "/game/some.txt");
            stage.Dialogs.Do("2:1");
            Assert.That(((PushButton)At(0, 0)).Text, Is.EqualTo("Hello"));
            Assert.That(((TextBox)At(200, 0)).Lines, Is.EqualTo(new[] { "one", "two" }));
        }

        [Test]
        public void ABoxIsFilledInTheOrderOfItsProperties()
        {
            // "aa bb" is 31 wide in the font "plain" and has room for less than that in a box 61 wide.
            stage.Dialogs.Add("game/some.txt", new byte[] { (byte)'c', 0xE9, (byte)'!' });
            stage.With("2:1", "ModifyAPE2DControl a addline=\"more\"").Start(
                "CreateAPE2DControl textbox a 0 0 font=plain addline=\"aa bb\" width=61 addline=\"aa bb\" "
                + "addfile=/game/some.txt addfile=game/none.txt border=true");
            var box = (TextBox)At(0, 0);
            Assert.That(box.Lines, Is.EqualTo(new[] { "aa bb", "aa", "bb", "c\u00E9" }));
            Assert.That(box.HasFrame, Is.False);
            stage.Dialogs.Do("2:1");
            Assert.That(box.Lines.Last(), Is.EqualTo("more"));
        }

        [Test]
        public void TheKeysCanBeGivenAndTaken()
        {
            stage.With("2:1", "ModifyAPE2DControl a setfocus=false")
                .With("2:2", "ModifyAPE2DControl a holdfocusflag=true setfocus=true")
                .Start("CreateAPE2DControl push a 0 0", "CreateAPE2DControl push b 200 0 setfocus=True");
            Assert.That(stage.Board.WithKeys, Is.EqualTo(At(200, 0)));
            stage.Dialogs.Do("2:1");
            Assert.That(stage.Board.WithKeys, Is.Null);
            stage.Dialogs.Do("2:2");
            Assert.That(stage.Board.WithKeys, Is.EqualTo(At(0, 0)));
        }

        [TestCase("gamevar=v returnvalue=-3", "> wave -3", "")]
        [TestCase("gamevar=v", "> wave 0", "> wave 3")]
        [TestCase("returnvalue=5", "> wave 9", "> wave 9")]
        [TestCase("", "> wave 9", "> wave 9")]
        public void AButtonSetsItsVariableAndRunsItsEntry(string properties, string click, string letGo)
        {
            stage.Dialogs.Level.Switch("2:1", Command.Console("wave %d", "v"));
            stage.Start($"CreateAPE2DControl push a 0 0 sequence=2:1 {properties}");
            stage.Dialogs.Run.Set("v", 9);
            stage.Down(10f, 10f);
            Assert.That(string.Join(", ", Waves()), Is.EqualTo(click));
            stage.Up();
            Assert.That(string.Join(", ", Waves()), Is.EqualTo(letGo));
            stage.Dialogs.Run.Set("v", 9);
            stage.Board.Press("ENTER");
            Assert.That(string.Join(", ", Waves()), Is.EqualTo(click));
        }

        [Test]
        public void AValueIsReadAtTheClick()
        {
            stage.Start("CreateAPE2DControl push a 0 0 gamevar=v returnvalue=w");
            stage.Dialogs.Run.Set("w", 7);
            stage.Down(10f, 10f);
            Assert.That(stage.Dialogs.Run.Number("v"), Is.EqualTo(7));
        }

        [Test]
        public void WhatAButtonDoesCanBeChanged()
        {
            stage.Dialogs.Level.Switch("2:2", Command.Console("wave %d", "w"));
            stage.With("2:1", "ModifyAPE2DControl a sequence=2:2 gamevar=w returnvalue=4")
                .Start("CreateAPE2DControl push a 0 0 gamevar=v");
            stage.Dialogs.Run.Set("v", 9);
            stage.Down(10f, 10f);
            Assert.That(stage.Dialogs.Run.Number("v"), Is.Zero);
            Assert.That(Waves(), Is.Empty);
            stage.Up();
            stage.Dialogs.Do("2:1");
            stage.Down(10f, 10f);
            Assert.That(Waves(), Is.EqualTo(new[] { "> wave 4" }));
        }

        [Test]
        public void TheControlsOfALevelGoWithIt()
        {
            stage.With("2:1", "CreateAPE2DControl push a 0 0").Start("CreateAPE2DControl push a 0 0");
            var other = new PushButton(200, 0);
            stage.Board.Add(other);
            stage.Controls.Leave();
            Assert.That(At(0, 0), Is.Null);
            stage.Dialogs.Do("2:1");
            Assert.That(At(0, 0), Is.Not.Null);
            stage.Controls.Begin(stage.Dialogs.Run);
            Assert.That(At(0, 0), Is.Null);
            Assert.That(At(200, 0), Is.EqualTo(other), "one that is not the dialogs'");
        }

        private Control At(int x, int y)
        {
            stage.Point(x, y);
            return stage.Board.PointedAt;
        }

        private string[] Waves() => stage.Dialogs.Taken().Where(one => one.StartsWith("> wave")).ToArray();
    }
}

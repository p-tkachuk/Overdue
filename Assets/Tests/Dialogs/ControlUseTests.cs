using System.Numerics;
using NUnit.Framework;
using Overdue.Painting;

namespace Overdue.Tests
{
    /// <summary>Which control the player points at, what a click does, and who has the keys.</summary>
    public class ControlUseTests
    {
        private BoardStage stage;

        [SetUp]
        public void SetUp() => stage = new BoardStage();

        [TestCase(10f, 20f, true)]
        [TestCase(30.9f, 32.9f, true)]
        [TestCase(9.9f, 25f, false)]
        [TestCase(31f, 25f, false)]
        [TestCase(20f, 19.9f, false)]
        [TestCase(20f, 33f, false)]
        public void AControlHasBothOfItsEnds(float x, float y, bool isOn)
        {
            PushButton button = stage.Button("a", 10, 20, 20, 12);
            stage.Point(x, y);
            Assert.That(stage.Board.PointedAt, Is.EqualTo(isOn ? button : null));
        }

        [Test]
        public void ABoxOfTextIsAsHighAsItsLines()
        {
            TextBox box = stage.Box(0);
            box.Height = 70;
            stage.Point(120f, 110f);
            Assert.That(stage.Board.PointedAt, Is.EqualTo(box));
            stage.Point(120f, 111f);
            Assert.That(stage.Board.PointedAt, Is.Null);
        }

        [Test]
        public void OfSeveralTheFirstHasThePointerAndLiesOverTheOthers()
        {
            stage.Button("first", 10, 10, 50, 50).Text = "f";
            stage.Button("second", 10, 10, 50, 50).Text = "s";
            stage.Click(20f, 20f);
            Assert.That(stage.Taken(), Is.EqualTo("first clicked, first released"));
            Assert.That(string.Concat(stage.Paint().Rows), Does.Match("s.*f"));
        }

        [Test]
        public void ADimOneIsPassedByAndAnUnseenOneIsNot()
        {
            stage.Button("dim", 10, 10, 50, 50).IsDim = true;
            stage.Button("unseen", 10, 10, 50, 50).IsUnseen = true;
            stage.Click(20f, 20f);
            Assert.That(stage.Taken(), Is.EqualTo("unseen clicked, unseen released"));
        }

        [Test]
        public void OnlyTheLeftButtonClicksAndOnlyWhenItGoesDown()
        {
            stage.Button("a", 10, 10, 50, 50);
            stage.Pointer.Buttons = 2;
            stage.Point(20f, 20f);
            Assert.That(stage.Taken(), Is.Empty);
            stage.Pointer.Buttons = 3;
            stage.Frame();
            stage.Frame();
            Assert.That(stage.Taken(), Is.EqualTo("a clicked"));
        }

        [Test]
        public void WhoIsUnderThePointerWhenTheButtonGoesUpIsLetGo()
        {
            stage.Button("a", 10, 10, 20, 20);
            stage.Button("b", 50, 10, 20, 20);
            stage.Down(15f, 15f);
            stage.Point(55f, 15f);
            stage.Up();
            Assert.That(stage.Taken(), Is.EqualTo("a clicked, b released"));
        }

        [Test]
        public void WhatIsNotThePointersIsNotWorked()
        {
            stage.Button("a", 10, 10, 50, 50);
            stage.Pointer.Place = new Vector2(20f, 20f);
            stage.Pointer.Buttons = 1;
            stage.Board.Frame(false);
            Assert.That(stage.Board.PointedAt, Is.Null);

            // The button went down for somebody else.
            stage.Board.Frame(true);
            Assert.That(stage.Taken(), Is.Empty);
        }

        [Test]
        public void ACallCanTakeTheControlsAway()
        {
            PushButton button = stage.Button("a", 10, 10, 50, 50);
            button.Clicked = () =>
            {
                stage.Called.Add("gone");
                stage.Board.Clear();
            };
            stage.Down(20f, 20f);
            Assert.That(stage.Board.PointedAt, Is.Null);
            Assert.That(stage.Board.WithKeys, Is.Null);
            Assert.That(stage.Paint().Cutouts, Is.Empty);
            stage.Up();
            Assert.That(stage.Taken(), Is.EqualTo("gone"));
        }

        [Test]
        public void AClickGivesTheKeysAndOneElsewhereTakesThem()
        {
            PushButton button = stage.Button("a", 10, 10, 20, 20);
            stage.Button("b", 50, 10, 20, 20).NeverHasKeys = true;
            stage.Click(15f, 15f);
            Assert.That(stage.Board.WithKeys, Is.EqualTo(button));
            stage.Click(200f, 200f);
            Assert.That(stage.Board.WithKeys, Is.Null);

            stage.Click(15f, 15f);
            stage.Click(55f, 15f);
            Assert.That(stage.Board.WithKeys, Is.Null);
        }

        [Test]
        public void ABarNeverHasTheKeys()
        {
            var bar = new ProgressBar(10, 10);
            stage.Board.Add(bar);
            stage.Click(20f, 20f);
            Assert.That(stage.Board.WithKeys, Is.Null);
        }

        [Test]
        public void WhileAControlHasTheKeysNobodyElseGetsThem()
        {
            PushButton button = stage.Button("a", 10, 10, 20, 20);
            Assert.That(stage.Board.Press("x"), Is.False);
            stage.Board.WithKeys = button;
            Assert.That(stage.Board.Press("x"), Is.True);
            Assert.That(stage.Board.Press("ENTER"), Is.True);
            Assert.That(stage.Taken(), Is.EqualTo("a clicked"));
            button.IsDim = true;
            Assert.That(stage.Board.Press("x"), Is.True);
            Assert.That(stage.Board.Press("ESCAPE"), Is.True);
            Assert.That(stage.Board.WithKeys, Is.Null);
            Assert.That(stage.Board.Press("ESCAPE"), Is.False);
        }

        [Test]
        public void TabGoesToTheOneThatWasAddedBefore()
        {
            PushButton first = stage.Button("1", 10, 10, 20, 20);
            stage.Button("2", 50, 10, 20, 20).IsDim = true;
            stage.Button("3", 90, 10, 20, 20).NeverHasKeys = true;
            PushButton fourth = stage.Button("4", 130, 10, 20, 20);
            PushButton fifth = stage.Button("5", 170, 10, 20, 20);
            stage.Board.WithKeys = fifth;
            stage.Board.Press("TAB");
            Assert.That(stage.Board.WithKeys, Is.EqualTo(fourth));
            stage.Board.Press("TAB");
            Assert.That(stage.Board.WithKeys, Is.EqualTo(first));
            stage.Board.Press("TAB");
            Assert.That(stage.Board.WithKeys, Is.EqualTo(fifth));
        }

        [Test]
        public void WhoIsNotThereOrNeverHasKeysDoesNotGetThem()
        {
            PushButton gone = stage.Button("a", 10, 10, 20, 20);
            PushButton button = stage.Button("b", 50, 10, 20, 20);
            stage.Board.WithKeys = gone;
            stage.Board.Remove(gone);
            Assert.That(stage.Board.WithKeys, Is.Null);
            stage.Board.WithKeys = gone;
            Assert.That(stage.Board.WithKeys, Is.Null);
            button.NeverHasKeys = true;
            stage.Board.WithKeys = button;
            Assert.That(stage.Board.WithKeys, Is.Null);
        }
    }
}

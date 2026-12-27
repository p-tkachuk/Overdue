using System.Linq;
using NUnit.Framework;
using Overdue.Painting;

namespace Overdue.Tests
{
    /// <summary>
    /// A field to type in. It stands at 100, 50, is 80 wide and 24 high, and has room for 13 letters of 6.
    /// </summary>
    public sealed class EditFieldTests
    {
        private const string LETTERS = "abcdefghijklmnopqrstuvwxyz";

        private BoardStage stage;

        [SetUp]
        public void SetUp() => stage = new BoardStage();

        [Test]
        public void ItShowsItsText()
        {
            stage.Field(LETTERS);
            Painted painted = stage.Point(110f, 60f);
            Assert.That(painted.Rows, Is.EqualTo(new[] { "102,57 abcdefghijklm" }));
            Assert.That(painted.Order, Is.EqualTo("text"));
            Assert.That(Painted.ColorOf(painted.Letter('a').First), Is.EqualTo("255 255 255 255"));
        }

        [Test]
        public void WithTheKeysItHasAMark()
        {
            EditField field = Typing("abc");
            field.Mark = 2;
            Painted painted = stage.Frame(400);
            Assert.That(painted.Boxes, Is.EqualTo(new[] { "114 64 122 66: 0 240 255 255" }));
            Assert.That(painted.Order, Is.EqualTo("box text"));
            Assert.That(Painted.ColorOf(painted.Letter('a').First), Is.EqualTo("255 255 255 255"));
            Assert.That(stage.Frame(700).Boxes, Has.Length.EqualTo(1));
            field.IsInserting = true;
            Assert.That(stage.Frame().Boxes, Is.EqualTo(new[] { "114 57 116 66: 0 240 255 255" }));
        }

        [Test]
        public void ATextIsTypedOverAndThenOn()
        {
            EditField field = Typing("abc");
            Type("XY");
            Assert.That((field.Text, field.Mark), Is.EqualTo(("XYc", 2)));
            Type("Z !~");
            Assert.That(field.Text, Is.EqualTo("XYZ !~"));
            Assert.That(stage.Taken(), Is.Empty);
        }

        [TestCase("INS")]
        [TestCase("KP_INS")]
        public void OrBetweenItsLetters(string key)
        {
            EditField field = Typing("abc");
            field.Mark = 1;
            stage.Board.Press(key);
            Type("XY");
            Assert.That((field.Text, field.Mark), Is.EqualTo(("aXYbc", 3)));
            stage.Board.Press(key);
            Type("Z");
            Assert.That(field.Text, Is.EqualTo("aXYZc"));
        }

        [Test]
        public void ItTakesOnlySoManyLetters()
        {
            EditField field = Typing("abc");
            field.MostLetters = 4;
            field.Mark = 3;
            Type("de");
            Assert.That((field.Text, field.Mark), Is.EqualTo(("abcd", 4)));
            field.Mark = 1;
            Type("X");
            Assert.That(field.Text, Is.EqualTo("aXcd"));
            field.IsInserting = true;
            Type("Y");
            Assert.That((field.Text, field.Mark), Is.EqualTo(("aXYc", 3)));
        }

        [TestCase('\n')]
        [TestCase('\b')]
        [TestCase((char)127)]
        [TestCase((char)228)]
        [TestCase('\u20ac')]
        public void OtherCharactersAreNotTyped(char letter)
        {
            EditField field = Typing("abc");
            Assert.That(stage.Board.Type(letter), Is.True);
            Assert.That((field.Text, field.Mark), Is.EqualTo(("abc", 0)));
        }

        [TestCase("BACKSPACE", 2, "acd", 1)]
        [TestCase("BACKSPACE", 0, "abcd", 0)]
        [TestCase("DEL", 2, "abd", 2)]
        [TestCase("KP_DEL", 2, "abd", 2)]
        [TestCase("DEL", 4, "abcd", 4)]
        [TestCase("LEFTARROW", 2, "abcd", 1)]
        [TestCase("LEFTARROW", 0, "abcd", 0)]
        [TestCase("RIGHTARROW", 2, "abcd", 3)]
        [TestCase("RIGHTARROW", 4, "abcd", 4)]
        [TestCase("HOME", 2, "abcd", 0)]
        [TestCase("KP_HOME", 2, "abcd", 0)]
        [TestCase("END", 2, "abcd", 4)]
        [TestCase("KP_END", 2, "abcd", 4)]
        [TestCase("UPARROW", 2, "abcd", 2)]
        public void KeysMoveAndTakeAway(string key, int mark, string text, int then)
        {
            EditField field = Typing("abcd");
            field.Mark = mark;
            Assert.That(stage.Board.Press(key), Is.True);
            Assert.That((field.Text, field.Mark), Is.EqualTo((text, then)));
        }

        [Test]
        public void ItScrollsByFiveSoThatTheMarkIsSeen()
        {
            EditField field = Typing(string.Empty);
            Type(LETTERS.Substring(0, 13));
            Assert.That(field.First, Is.Zero);
            Type("n");
            Assert.That(field.First, Is.EqualTo(5));
            Assert.That(stage.Frame().Rows, Is.EqualTo(new[] { "102,57 fghijklmn" }));
            field.Mark = 5;
            stage.Board.Press("LEFTARROW");
            Assert.That((field.Mark, field.First), Is.EqualTo((4, 0)));
            stage.Board.Press("END");
            Assert.That(field.First, Is.EqualTo(5));
            stage.Board.Press("BACKSPACE");
            Assert.That(field.First, Is.EqualTo(4));
            field.First = 3;
            field.Mark = 3;
            stage.Board.Press("LEFTARROW");
            Assert.That(field.First, Is.Zero);
            stage.Board.Press("END");
            stage.Board.Press("HOME");
            Assert.That(field.First, Is.Zero);
        }

        [TestCase("abcdefgh", 0, 110f, 1)]
        [TestCase("abcdefgh", 0, 112f, 2)]
        [TestCase("abcdefgh", 0, 111f, 1)]
        [TestCase("abcdefgh", 0, 105f, 4)]
        [TestCase("abcdefgh", 0, 170f, 8)]
        [TestCase("abcdefgh", 2, 112f, 4)]
        [TestCase(LETTERS, 0, 180f, 13)]
        public void AClickPutsTheMark(string text, int first, float x, int mark)
        {
            EditField field = stage.Field(text);
            (field.Mark, field.First) = (4, first);
            stage.Click(x, 60f);
            Assert.That(stage.Board.WithKeys, Is.EqualTo(field));
            Assert.That(field.Mark, Is.EqualTo(mark));
        }

        [Test]
        public void ItIsFinishedWhenItLosesTheKeys()
        {
            EditField field = Typing("abc");
            PushButton button = stage.Button("a", 300, 100, 50, 50);
            stage.Board.Press("ENTER");
            Expect("finished abc", null);
            stage.Board.Press("ESCAPE");
            Expect("finished abc", null);
            stage.Board.Press("TAB");
            Expect("finished abc", button);
            stage.Click(310f, 110f);
            Expect("finished abc, a clicked, a released", button);
            stage.Click(400f, 300f);
            Expect("finished abc", null);
            stage.Board.WithKeys = button;
            Expect("finished abc", button);
            stage.Board.WithKeys = field;
            stage.Click(110f, 60f);
            Assert.That(stage.Taken(), Is.Empty);
            PickList list = stage.Pick(3);
            list.X = 200;
            stage.Point(210f, 53f);
            Expect("finished abc, list chose 0", list);

            void Expect(string called, Control withKeys)
            {
                Assert.That(stage.Taken(), Is.EqualTo(called));
                Assert.That(stage.Board.WithKeys, Is.EqualTo(withKeys));
                stage.Board.WithKeys = field;
            }
        }

        [Test]
        public void ItIsNotFinishedWhenItGoes()
        {
            EditField field = Typing("abc");
            field.IsHidden = true;
            stage.Frame();
            field.IsHidden = false;
            stage.Board.WithKeys = field;
            stage.Board.Remove(field);
            stage.Board.Add(field);
            stage.Board.WithKeys = field;
            stage.Board.Clear();
            Assert.That(stage.Taken(), Is.Empty);
        }

        [Test]
        public void FinishingCanTakeEverythingAway()
        {
            EditField field = Typing("abc");
            stage.Button("a", 300, 100, 50, 50);
            field.Finished = () => stage.Board.Clear();
            stage.Click(310f, 110f);
            Assert.That(stage.Taken(), Is.Empty);
            Assert.That(stage.Board.WithKeys, Is.Null);
        }

        [Test]
        public void FinishingCanGiveTheKeysToAnother()
        {
            EditField field = Typing("abc");
            PushButton button = stage.Button("a", 300, 100, 50, 50);
            field.Finished = () =>
            {
                field.Finished = null;
                stage.Board.WithKeys = button;
            };
            stage.Board.Press("ENTER");
            Assert.That(stage.Board.WithKeys, Is.EqualTo(button));
        }

        [Test]
        public void WhatFinishingMakesDimIsClickedAllTheSame()
        {
            EditField field = Typing("abc");
            PushButton button = stage.Button("a", 300, 100, 50, 50);
            field.Finished = () => button.IsDim = true;
            stage.Down(310f, 110f);
            Assert.That(stage.Taken(), Is.EqualTo("a clicked"));
            stage.Up();
            Assert.That(stage.Taken(), Is.Empty);
        }

        [Test]
        public void ARowThatFinishingTakesAwayIsNotChosen()
        {
            EditField field = Typing("abc");
            PickList list = stage.Pick(3);
            list.X = 200;
            field.Finished = () => list.Rows.Clear();
            stage.Point(210f, 53f);
            Assert.That(stage.Taken(), Is.Empty);
            Assert.That(list.Chosen, Is.EqualTo(-1));
        }

        private EditField Typing(string text)
        {
            EditField field = stage.Field(text);
            stage.Board.WithKeys = field;
            return field;
        }

        private void Type(string text) => text.ToList().ForEach(letter => stage.Board.Type(letter));
    }
}

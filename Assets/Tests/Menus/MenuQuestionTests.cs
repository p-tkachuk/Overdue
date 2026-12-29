using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Overdue.Menus;
using Overdue.Painting;
using Overdue.Showing;

namespace Overdue.Tests
{
    /// <summary>The box in which the player is asked something (section 7).</summary>
    public sealed class MenuQuestionTests
    {
        // The frames of each stage: 0.25 and 0.2 seconds.
        private const int GROWS = 16;
        private const int DARKENS = 13;

        private const string FOLDER = "graphics/interface/fatstat/";

        [Test]
        public void TheAnswersComeWhenTheBoxHasGrownAndTheFirstHasTheKeys()
        {
            MenuStage stage = Asking();
            Assert.That(stage.Log, Is.EqualTo(new[] { "sound ask" }));

            stage.Frames(GROWS - 1);
            Assert.That(stage.Answers.Controls, Is.Empty);
            stage.Frames(1);

            Assert.That(
                stage.Answers.Controls.Select(Told), Is.EqualTo(new[] { "yes 237,290 64,24", "no 338,290 64,24" }));
            Assert.That(stage.Answers.WithKeys, Is.SameAs(stage.Answers.Button("yes")));
            Assert.That(stage.Pointer.Place.X, Is.EqualTo(242f));
        }

        [Test]
        public void ThreeAnswersStandCloser()
        {
            var stage = MenuStage.Shown();
            stage.Main[0].Desk.Ask(new Question("t", "?", null, Of("a"), Of("b"), Of("c")));

            stage.Frames(GROWS);

            Assert.That(stage.Answers.Controls.Select(control => control.X), Is.EqualTo(new[] { 212, 288, 364 }));
        }

        [TestCase("yes", "ENTER")]
        [TestCase("no", "ESCAPE")]
        [TestCase("no", "click")]
        public void TheAnswerIsCalledWhenTheBoxHasGone(string answer, string way)
        {
            MenuStage stage = Asking();
            stage.Frames(GROWS + DARKENS);
            stage.Log.Clear();
            int left = DARKENS + GROWS;

            if (way == "click")
            {
                stage.Click(stage.Answers.Button(answer));
                left--;
            }
            else
            {
                stage.Press(way);
            }

            stage.Frames(left - 1);
            Assert.That(stage.Log.Last(), Is.EqualTo("sound backout"));
            stage.Frames(1);

            Assert.That(stage.Log.Last(), Is.EqualTo("chosen " + answer));
        }

        [Test]
        public void EscapeIsTheSecondOfThreeAnswers()
        {
            var stage = MenuStage.Shown();
            var second = new Answer("b", null, () => stage.Log.Add("b"));
            stage.Main[0].Desk.Ask(new Question(null, "?", null, Of("a"), second, Of("c")));
            stage.Frames(GROWS + DARKENS);

            stage.Press("ESCAPE");
            stage.Frames(DARKENS + GROWS);

            Assert.That(stage.Log.Last(), Is.EqualTo("b"));
        }

        [Test]
        public void OnlyWhileItWaitsDoAnswersCount()
        {
            MenuStage stage = Asking();
            stage.Press("ESCAPE");
            stage.Frames(GROWS + DARKENS - 1);

            stage.Press("ESCAPE");
            stage.Press("ENTER");
            stage.Press("TAB");
            Assert.That(stage.Answers.WithKeys, Is.SameAs(stage.Answers.Button("yes")));
            stage.Frames(1);
            stage.Press("ESCAPE");
            stage.Press("ENTER");
            stage.Frames(DARKENS + GROWS);

            Assert.That(stage.Log.Where(one => one != "sound movesel3"), Is.EqualTo(
                new[] { "sound ask", "sound backout", "chosen no" }));
        }

        [Test]
        public void AQuestionTakesEveryKeyAndLetterAndThePointer()
        {
            MenuStage stage = Asking();
            stage.Main[0].Key = "F9";

            foreach (int frames in new[] { 1, GROWS, DARKENS })
            {
                stage.Frames(frames);
                stage.Press("F9");
                stage.Press("PGDN");
                stage.Menu.Type('x');
                stage.Click(stage.Bar("two"));
            }

            Assert.That(stage.Log.Except(new[] { "sound ask", "sound movesel3" }), Is.Empty);
            Assert.That(stage.Board.Typed, Is.Empty);
        }

        [TestCase("TAB", HeldKeys.None, "b", "c", "a")]
        [TestCase("RIGHTARROW", HeldKeys.None, "b", "c", "a")]
        [TestCase("TAB", HeldKeys.Shift, "c", "b", "a")]
        [TestCase("LEFTARROW", HeldKeys.None, "c", "b", "a")]
        [TestCase("DOWNARROW", HeldKeys.None, "a", "a", "a")]
        public void KeysLeadRoundTheAnswers(string key, HeldKeys held, string first, string second, string third)
        {
            var stage = MenuStage.Shown();
            stage.Main[0].Desk.Ask(new Question("t", "?", null, Of("a"), Of("b"), Of("c")));
            stage.Frames(GROWS + DARKENS);

            foreach (string expected in new[] { first, second, third })
            {
                stage.Press(key, held);
                Assert.That(((PushButton)stage.Answers.WithKeys).Text, Is.EqualTo(expected));
            }
        }

        [Test]
        public void TheKeysAndThePointerGoBackBehindTheAnswer()
        {
            MenuStage stage = Asking("one a");
            stage.PointAway();
            stage.Frames(GROWS + DARKENS);

            stage.Press("ESCAPE");
            stage.Frames(DARKENS + GROWS);

            Assert.That(stage.Board.WithKeys, Is.SameAs(stage.Bar("one a")));
            Assert.That(stage.Pointer.Place.X, Is.EqualTo(stage.Bar("one a").X + 5));
            Assert.That(stage.Answers.Controls, Is.Empty);
        }

        [Test]
        public void AnAnswerCanAskTheNextQuestion()
        {
            var stage = MenuStage.Shown();
            stage.Point(stage.Bar("one a"));
            var next = new Question(null, "!", null, Of("c"), new Answer("d", null, () => stage.Log.Add("d")));
            var asking = new Answer("b", null, () => stage.Main[0].Desk.Ask(next));
            stage.Main[0].Desk.Ask(new Question(null, "?", null, Of("a"), asking));
            stage.Frames(GROWS + DARKENS);

            stage.Press("ESCAPE");
            stage.Frames(DARKENS + GROWS);
            Assert.That(stage.Pointer.Place.X, Is.EqualTo(242f), "the pointer waits for the last answer");
            stage.Frames(GROWS + DARKENS);
            stage.Press("ESCAPE");
            stage.Frames(DARKENS + GROWS);

            Assert.That(stage.Log.Last(), Is.EqualTo("d"));
            Assert.That(stage.Board.WithKeys, Is.SameAs(stage.Bar("one a")));
        }

        [Test]
        public void AnAnswerCanHaveNothingToDo()
        {
            var stage = MenuStage.Shown();
            stage.Point(stage.Bar("one a"));
            stage.Main[0].Desk.Ask(new Question(null, "?", null, Of("a"), Of("b")));
            stage.Frames(GROWS + DARKENS);

            stage.Press("ENTER");
            stage.Frames(DARKENS + GROWS);

            Assert.That(stage.Board.WithKeys, Is.SameAs(stage.Bar("one a")));
        }

        [Test]
        public void ANoticeGoesOnMeanwhile()
        {
            var stage = MenuStage.Shown();
            stage.Main[0].Desk.Say("Done.", 1f);

            stage.Main[0].Desk.Ask(new Question(null, "?", null, Of("a"), Of("b")));
            stage.Frames(GROWS + 1);

            Assert.That(stage.Help, Is.EqualTo("Done."));
        }

        [Test]
        public void AMenuThatClosesTakesItsQuestionAlong()
        {
            MenuStage stage = Asking();
            stage.Frames(GROWS + DARKENS);
            stage.Log.Clear();

            stage.Users.Desk.Close(null);
            stage.Arrive();

            Assert.That(stage.Menu.IsOpen, Is.False);
            Assert.That(stage.Answers.Controls, Is.Empty);
            Assert.That(stage.Log, Has.None.Contains("chosen"));
        }

        [Test]
        public void PagesAndBarsGoOnMeanwhile()
        {
            var stage = new MenuStage();
            stage.Line("mainmenu");
            stage.Frames(1);

            stage.Users.Desk.Ask(new Question(null, "?", null, Of("a"), Of("b")));
            stage.Frames(18);

            Assert.That(stage.Log, Does.Contain("show one 0"));
            Assert.That(stage.Users.Frames, Is.EqualTo(19));
            Assert.That(stage.Main[0].Frames, Is.EqualTo(2));
        }

        [Test]
        public void TheLineOfHelpTellsOfTheAnswers()
        {
            var stage = MenuStage.Shown();
            stage.Main[0].Desk.Ask(new Question(null, "?", "about it", new Answer("a", "about a", null), Of("b")));
            stage.Frames(GROWS);
            stage.Log.Clear();

            stage.Frames(1);
            Assert.That(stage.Help, Is.EqualTo("about a"));
            stage.PointAway();
            stage.Frames(1);
            Assert.That(stage.Help, Is.EqualTo("about it"));
            stage.Point(stage.Answers.Button("b"));
            Assert.That(stage.Help, Is.EqualTo("about it"));

            Assert.That(stage.Log, Is.EqualTo(new[] { "sound movesel3", "sound movesel3", "sound movesel3" }));
        }

        [Test]
        public void WithoutAnyHelpTheLineAsksToChoose()
        {
            MenuStage stage = Asking();
            stage.Frames(GROWS);

            stage.PointAway();
            stage.Frames(1);

            Assert.That(stage.Help, Is.EqualTo("ChooseAnOptionToContinue"));
            Assert.That(stage.Answers.WithKeys, Is.SameAs(stage.Answers.Button("yes")));
        }

        // The frames of the first and the last stage show how far the box has grown, the others how dark it is.
        [TestCase(8, "0,0 640,480: 1 1 1 127", "fs_justfacelg 84,120 size 304,304", null, null)]
        [TestCase(16, "0,0 640,480: 1 1 1 255", "fs_justfacelg 160,80 size 480,480",
            "(255 255 255 0)", "(0 240 255 0)")]
        [TestCase(20, "0,0 640,480: 1 1 1 255", "fs_justfacelg 160,80 size 480,480",
            "(255 255 255 64)", "(0 240 255 63)")]
        [TestCase(29, "0,0 640,480: 1 1 1 255", "fs_justfacelg 160,80 size 480,480",
            "(255 255 255 204)", "(0 240 255 255)")]
        [TestCase(33, "0,0 640,480: 1 1 1 255", "fs_justfacelg 160,80 size 480,480",
            "(255 255 255 140)", "(0 240 255 140)")]
        [TestCase(46, "0,0 640,480: 1 1 1 191", "fs_justfacelg 122,100 size 392,392", null, null)]
        public void TheBoxIsPaintedAsFarAsItHasCome(int frames, string shade, string face, string dark, string text)
        {
            var stage = MenuStage.Shown();
            stage.Main[0].Desk.Ask(new Question("Title", "Shall we?", null, Of("yes"), Of("no")));

            stage.Frames(System.Math.Min(frames, GROWS + DARKENS));
            if (frames > GROWS + DARKENS)
            {
                stage.Press("ESCAPE");
                stage.Frames(frames - GROWS - DARKENS);
            }

            string[] painted = stage.Paint();
            var expected = new List<string> { "fill " + shade, face };
            if (dark != null)
            {
                expected.Add($"fs_justfaceblk 160,80 size 480,480 {dark}");
                expected.Add($"middle _main12 200,160 in 240,110: Shall we? {text}");
                expected.Add($"line _main12 308,50: Title {text}");
                expected.AddRange(new[] { "control yes 237,290", "control no 338,290" });
            }

            int begin = System.Array.IndexOf(painted, expected[0]);
            Assert.That(painted.Skip(begin).SkipLast(1), Is.EqualTo(expected));
            Assert.That(painted.Last(), Does.StartWith("help"));
        }

        [Test]
        public void OnlyTheBlackOfAQuestionGoesToAllSidesOfTheWindow()
        {
            MenuStage stage = Asking();
            stage.Frames(GROWS + DARKENS);
            var painted = new List<Cutout>();
            stage.Menu.Paint(painted);

            Cutout[] sent = painted.Where(one => one.Sides != WindowSides.None).ToArray();
            Assert.That(sent.Select(one => one.Sides), Is.EqualTo(new[] { WindowSides.All }));
            Assert.That(sent[0].Picture, Is.Null);
            Assert.That(sent[0].Third.Color.W, Is.EqualTo(1f));
        }

        [Test]
        public void TheAnswersHaveTheLookOfTheirOwn()
        {
            MenuStage stage = Asking();
            stage.Frames(GROWS);

            PushButton button = stage.Answers.Button("yes");

            var look = new[]
            {
                button.Font, button.Picture, button.BrightPicture, button.PressedPicture, button.DimPicture,
            };
            Assert.That(look, Is.EqualTo(new[]
            {
                "_anox10sub", FOLDER + "mm_user_dim.tga", FOLDER + "mm_user_dim_hi.tga",
                FOLDER + "mm_user_bright.tga", FOLDER + "mm_user_dim_dead.tga",
            }));
            Assert.That(button.TextColor.Value.Y * byte.MaxValue, Is.EqualTo(240f).Within(0.01f));
        }

        private static Answer Of(string name) => new Answer(name, null, null);

        private static string Told(Control control) =>
            $"{((PushButton)control).Text} {control.X},{control.Y} {control.Width},{control.Height}";

        // A question that has just been asked, with the pointer where nothing is; or by a button that has the keys.
        private static MenuStage Asking(string button = null)
        {
            var stage = MenuStage.Shown();
            if (button != null)
            {
                stage.Point(stage.Bar(button));
            }

            stage.Log.Clear();
            stage.Main[0].Desk.Ask(new Question(
                "Title", "Shall we?", null, new Answer("yes", null, () => stage.Log.Add("chosen yes")),
                new Answer("no", null, () => stage.Log.Add("chosen no"))));
            return stage;
        }
    }
}

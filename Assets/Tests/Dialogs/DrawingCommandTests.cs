using System.Linq;
using System.Numerics;
using NUnit.Framework;
using Overdue.Showing;

namespace Overdue.Tests
{
    /// <summary>The commands that draw something under their window for one frame.</summary>
    public class DrawingCommandTests
    {
        private ControlStage stage;

        [SetUp]
        public void SetUp() => stage = new ControlStage();

        [Test]
        public void APictureIsRegisteredAndDrawn()
        {
            Draw(
                "RegisterPic one$ /game/a.tga", "RegisterPic two$ \"game/b.tga\"", "RegisterPic none$ game/none.tga",
                "DrawPic two$ x 21", "DrawPic one$ 10.5 20.49", "DrawPic none$ 1 1", "DrawPic nobody$ 1 1",
                "DrawPic one$ 5");
            stage.Dialogs.Run.Set("x", -3);
            Assert.That(stage.Frame().Things, Is.EqualTo(new[] { "b.tga -3 21 21 33", "a.tga 11 20 35 32" }));
        }

        [TestCase("game/a.tga", false)]
        [TestCase("gameflow/hivegame/made_up.tga", true)]
        [TestCase("/GameFlow/HiveGame/shot/made_up.tga", true)]
        public void OnlyWhatThePlayerAimsWithIsSeenBeyondTheRim(string path, bool isFree)
        {
            stage.Shelf.Add(path.TrimStart('/'), 24, 12);
            Draw("UI_FillRect 0 0 10 10 255 0 0 0", $"RegisterPic one$ {path}", "DrawPic one$ 650 20");
            Painted painted = stage.Frame();
            Assert.That(painted.Cutouts.Single(one => one.Picture != null && one.First.Place.X == 650f).IsFree,
                Is.EqualTo(isFree));
            Assert.That(painted.Cutouts[0].IsFree, Is.False);
        }

        [Test]
        public void WhatIsRegisteredCanBeCopiedAndIsGoodInASave()
        {
            Draw("RegisterPic one$ game/a.tga", "DrawPic two$ 10 20");
            stage.Frame();
            string kept = stage.Dialogs.Run.Text("one$");

            stage = new ControlStage();
            Draw("DrawPic two$ 10 20");
            stage.Dialogs.Run.Set("two$", kept);
            Assert.That(stage.Frame().Things, Is.EqualTo(new[] { "a.tga 10 20 34 32" }));
        }

        [TestCase("UI_FillRect 10 20 30 40 191 1 2 3", "10 20 40 60: 3 2 1 191")]
        [TestCase("UI_FillRect 10.5 20.4 30.5 40.4 191.5 1 2 3", "11 20 42 60: 3 2 1 192")]
        [TestCase("UI_FillRect -5 -6 0 -1 300 -1 256 0", "0 0 1 1: 0 255 0 255")]
        [TestCase("UI_FillRect 700 500 700 500 255 0 0 0", "640 480 1280 960: 0 0 0 255")]
        [TestCase("UI_FillRect 1 1 640 480 255 1 2 3", "-20000 -20000 20000 20000: 3 2 1 255")]
        [TestCase("UI_FillRect 2 1 640 480 255 1 2 3", "2 1 642 481: 3 2 1 255")]
        [TestCase("UI_FillRect 0 0 639 480 255 1 2 3", "0 0 639 480: 3 2 1 255")]
        [TestCase("UI_FillRect 10 20 30 40 191 1 2", null)]
        public void ARectangleIsFilled(string line, string box)
        {
            Draw(line);
            Assert.That(stage.Frame().Boxes.SingleOrDefault(), Is.EqualTo(box));
        }

        [TestCase(255, "84 0 0 200, 255 0 0 200, 31 0 0 200, 6 0 0 200")]
        [TestCase(65535, "58 254 0 200, 255 255 0 200, 95 253 0 200, 182 252 0 200")]
        [TestCase(16744448, "0 128 255 200, 0 128 255 200, 0 128 255 200, 0 128 255 200")]
        public void ARectangleHasAColorForEachCorner(int color, string corners)
        {
            Draw($"DrawNiceRect 10 20 30.5 40 {color} 200");
            Cutout one = stage.Frame().Cutouts.Single(cutout => cutout.Picture == null);
            Assert.That(Painted.Place(one), Is.EqualTo("10 20 31 40"));
            Assert.That(one.Second.Place, Is.EqualTo(new Vector2(31f, 20f)));
            Assert.That(
                string.Join(", ", new[] { one.First, one.Second, one.Third, one.Fourth }.Select(Painted.ColorOf)),
                Is.EqualTo(corners));
        }

        [Test]
        public void DrawingsLieUnderTheirWindowForOneFrame()
        {
            stage.Dialogs.Level.Switch("3:2", Command.Gosub("3:3"));
            stage.With("3:1", "UI_FillRect 0 0 10 10 255 0 0 0").With("3:3", "UI_FillRect 0 0 20 20 255 0 0 0")
                .WithWindow("2:1", 0, 0, 200, 100, "3:1").WithWindow("2:2", 0, 100, 200, 100)
                .WithWindow("2:3", 0, 200, 200, 100, "3:2").Start();
            foreach (string window in new[] { "2:1", "2:2", "2:3" })
            {
                stage.Dialogs.Do(window);
            }

            Painted painted = stage.Frame();
            Assert.That(painted.Order, Is.EqualTo("box text box text"));
            Assert.That(painted.Things, Is.EqualTo(new[] { "box 0 0 10 10", "box 0 0 20 20" }));
            Assert.That(painted.Rows, Has.Length.EqualTo(3));
            Assert.That(stage.Paint().Things, Is.Empty);
        }

        [Test]
        public void TheWindowThatIsPointedAtTakesItsDrawingsToTheFront()
        {
            stage.With("3:1", "UI_FillRect 0 0 10 10 255 0 0 0").WithWindow("2:1", 0, 0, 200, 100, "3:1")
                .WithWindow("2:2", 0, 200, 200, 100).Start();
            stage.Dialogs.Do("2:1");
            stage.Dialogs.Do("2:2");
            stage.Frame();
            Assert.That(stage.Point(20f, 220f).Order, Is.EqualTo("box text"));
            Assert.That(stage.Point(20f, 20f).Order, Is.EqualTo("text box text"));
        }

        [Test]
        public void WhatIsUnderAWindowThatIsNotThereIsForgotten()
        {
            stage.WithWindow("2:1", 0, 0, 200, 100).Start();
            stage.Windows.Under(DialogFile.Number("2:1")).Add(new Cutout(Vector2.Zero, Vector2.One, Vector4.One));
            stage.Paint();
            stage.Dialogs.Do("2:1");
            Assert.That(stage.Frame().Things, Is.Empty);
        }

        [Test]
        public void NothingIsDrawnOutsideOfAWindowsTurn()
        {
            stage.With("3:1", "wave").WithWindow("2:1", 0, 0, 200, 100, "3:1").With(
                "3:2", "UI_FillRect 0 0 10 10 255 0 0 0", "DrawNiceRect 0 0 10 10 255 255").Start();
            stage.Dialogs.Do("2:1");
            stage.Frame();
            stage.Dialogs.Do("3:2");
            Assert.That(stage.Paint().Things, Is.Empty);
        }

        [Test]
        public void AMovingPictureIsSentToAFrame()
        {
            // The first pixel of a moving picture is here what frame it was sent to.
            Draw(
                "FindTexture one /game/moves.atd", "FindTexture same game/moves.atd", "FindTexture other game/a.tga",
                "SetAnimFrame one 40.6", "SetAnimFrame other 3", "SetAnimFrame 99 5", "SetAnimFrame 0 5",
                "SetAnimFrame one", "RegisterPic moves$ game/moves.atd", "DrawPic moves$ 0 0");
            Painted painted = stage.Frame();
            double one = stage.Dialogs.Run.Number("one");
            Assert.That(one, Is.GreaterThan(0));
            Assert.That(stage.Dialogs.Run.Number("same"), Is.EqualTo(one));
            Assert.That(stage.Dialogs.Run.Number("other"), Is.Not.EqualTo(one));
            Assert.That(painted.Of("moves.atd").Played.Pixels[0], Is.EqualTo(41));
        }

        [Test]
        public void APictureThatIsOnlyAskedForStandsStill()
        {
            stage.Start("FindTexture one game/moves.atd", "SetAnimFrame one 5");
            stage.Frame(100);
            var painted = new Painted(stage.Shelf);
            stage.Painter.Picture(painted.Cutouts, "game/moves.atd", Vector2.Zero, null, Vector4.One);
            Assert.That(painted.Of("moves.atd").Played.Pixels[0], Is.EqualTo(5));
        }

        // Has a window run these lines in every frame.
        private void Draw(params string[] lines)
        {
            stage.With("3:1", lines).WithWindow("2:1", 0, 0, 200, 100, "3:1").Start();
            stage.Dialogs.Do("2:1");
        }
    }
}

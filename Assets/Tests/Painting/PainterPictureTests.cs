using System.Linq;
using System.Numerics;
using NUnit.Framework;
using Overdue.Chance;
using Overdue.Painting;
using Overdue.Pictures;
using Overdue.Showing;

namespace Overdue.Tests
{
    /// <summary>Whole pictures, frames, and pictures that move.</summary>
    public sealed class PainterPictureTests
    {
        private PictureShelf shelf;
        private IPainter painter;
        private Painted painted;

        [SetUp]
        public void SetUp()
        {
            shelf = new PictureShelf();
            painter = PaintingUnderTest.Painter(shelf, new Dice(1));
            painted = new Painted(shelf);
        }

        [Test]
        public void APictureHasItsOwnSizeOrThatOfTheCaller()
        {
            Picture face = shelf.Add("faces/bob.pcx", 40, 30);

            bool isThere = painter.Picture(painted.Cutouts, "faces/bob.pcx", new Vector2(5f, 6f), null, Vector4.One);
            painter.Picture(
                painted.Cutouts, "faces/bob.pcx", new Vector2(5f, 6f), new Vector2(10f, 20f), new Vector4(0.5f));

            Assert.That(isThere, Is.True);
            Assert.That(painted.Things, Is.EqualTo(new[] { "bob.pcx 5 6 45 36", "bob.pcx 5 6 15 26" }));
            Assert.That(painted.Cutouts.Select(Painted.Part), Is.All.EqualTo("0 0 40 30"));
            Assert.That(painted.Cutouts[0].Picture, Is.SameAs(face));
            Assert.That(painted.Cutouts[1].Second.Color, Is.EqualTo(new Vector4(0.5f)));
        }

        [Test]
        public void WhatIsNotThereIsLeftOut()
        {
            Assert.That(painter.Picture(painted.Cutouts, "nobody.pcx", Vector2.Zero, null, Vector4.One), Is.False);
            Assert.That(painter.Frame(painted.Cutouts, "nobody.pcx", Vector2.Zero, new Vector2(50f)), Is.False);
            Assert.That(
                painter.Part(painted.Cutouts, "nobody.pcx", Vector2.Zero, Vector2.Zero, new Vector2(8f)), Is.False);
            Assert.That(painted.Cutouts, Is.Empty);
        }

        [Test]
        public void APartHasItsOwnSizeAndMovesWithItsPicture()
        {
            shelf.Add("faces/bob.atd", 40, 30, true);

            bool isThere = painter.Part(
                painted.Cutouts, "faces/bob.atd", new Vector2(5f, 6f), new Vector2(8f, 9f), new Vector2(10f, 20f));
            painter.Advance(0.05f);

            Assert.That(isThere, Is.True);
            Assert.That(painted.Things, Is.EqualTo(new[] { "bob.atd 5 6 15 26" }));
            Assert.That(Painted.Part(painted.Cutouts[0]), Is.EqualTo("8 9 18 29"));
            Assert.That(painted.Cutouts[0].First.Color, Is.EqualTo(Vector4.One));
            Assert.That(painted.Cutouts[0].Played.Pixels[0], Is.EqualTo(50));
        }

        [Test]
        public void AFrameLiesRoundItsBox()
        {
            shelf.Add("wood.pcx", 64, 64);

            bool isThere = painter.Frame(painted.Cutouts, "wood.pcx", new Vector2(100f, 200f), new Vector2(40f, 20f));

            Assert.That(isThere, Is.True);
            string[] places = painted.Cutouts.Select(one => $"{Painted.Place(one)} from {Painted.Part(one)}").ToArray();
            Assert.That(places, Is.EquivalentTo(new[]
            {
                // The corners.
                "84 184 100 200 from 0 0 16 16", "140 184 156 200 from 48 0 64 16",
                "84 220 100 236 from 0 48 16 64", "140 220 156 236 from 48 48 64 64",
                // Above and below, with the last square cut.
                "100 184 116 200 from 16 0 32 16", "116 184 132 200 from 16 0 32 16", "132 184 140 200 from 16 0 24 16",
                "100 220 116 236 from 16 48 32 64", "116 220 132 236 from 16 48 32 64",
                "132 220 140 236 from 16 48 24 64",
                // Left and right.
                "84 200 100 216 from 0 16 16 32", "84 216 100 220 from 0 16 16 20",
                "140 200 156 216 from 48 16 64 32", "140 216 156 220 from 48 16 64 20",
            }));
            Assert.That(painted.Cutouts.Select(one => one.First.Color), Is.All.EqualTo(Vector4.One));
        }

        [Test]
        public void APictureThatStandsStillIsNotPlayed()
        {
            shelf.Add("faces/bob.pcx", 40, 30);
            painter.Picture(painted.Cutouts, "faces/bob.pcx", Vector2.Zero, null, Vector4.One);

            Assert.That(painted.Cutouts[0].Played, Is.Null);
        }

        [Test]
        public void AMovingPictureIsTheSameForAllWhoShowIt()
        {
            shelf.Add("light.atd", 64, 64, true);

            PlayedPicture first = Play(), second = Play();
            painter.Frame(painted.Cutouts, "light.atd", Vector2.Zero, new Vector2(16f));

            Assert.That(first, Is.Not.Null);
            Assert.That(second, Is.SameAs(first));
            Assert.That(painted.Cutouts.Select(one => one.Played), Is.All.SameAs(first));
        }

        [Test]
        public void AMovingPictureGoesOnOnlyWhileItIsShown()
        {
            shelf.Add("light.atd", 64, 64, true);
            PlayedPicture played = Play();
            Play();
            painter.Advance(0.01f);
            Assert.That(played.Pixels[0], Is.EqualTo(10), "once, though it was shown twice");

            painter.Advance(0.02f);
            Assert.That(played.Pixels[0], Is.EqualTo(10), "nobody has shown it since");

            Assert.That(Play(), Is.SameAs(played), "it goes on from where it stood");
            painter.Advance(0.02f);
            Assert.That(played.Pixels[0], Is.EqualTo(30));
        }

        private PlayedPicture Play()
        {
            painter.Picture(painted.Cutouts, "light.atd", Vector2.Zero, null, Vector4.One);
            return painted.Cutouts[painted.Cutouts.Count - 1].Played;
        }
    }
}

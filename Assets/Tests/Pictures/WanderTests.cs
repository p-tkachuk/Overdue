using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Overdue.Chance;
using Overdue.Pictures;
using static Overdue.Tests.MadeUpPictures;

namespace Overdue.Tests
{
    /// <summary>Layers that wander: the end of section 7 of the spec.</summary>
    public sealed class WanderTests
    {
        private const string NAMES =
            "ATD1\ntype=interform\nmother=mother.png\nfather=father.png\npalette=palette.png\n";

        // The side of a wandering layer.
        private const int SIDE = 16;

        private MadeUpFiles files;
        private IPictures pictures;

        // The palette's red is the number of the colour.
        [SetUp]
        public void Make()
        {
            files = new MadeUpFiles();
            pictures = PicturesUnderTest.Create(files, new MadeUpTables());
            files.All["palette.png"] = Png(256, 1, COLOR, Enumerable.Range(0, 256)
                .SelectMany(number => new[] { (byte)number, (byte)5, (byte)6 }).ToArray());
        }

        [Test]
        public void AWanderingLayerSetsOutInAnyDirection()
        {
            var quarters = new int[4];
            Picture picture = Wanderer(string.Empty);
            for (int seed = 0; seed < 400; seed++)
            {
                float angle = Wander(picture, seed, 0.25f, 60)[0];
                quarters[(int)(((angle % 360f) + 360f) % 360f / 90f)]++;
            }

            // A hundred each, give or take.
            Assert.That(quarters.Min(), Is.GreaterThan(60));
        }

        [TestCase("", 0.3f)]
        [TestCase("mother_speed=1.5\n", 1.5f)]
        public void AWanderingLayerHasASteadySpeed(string settings, float expected)
        {
            IMovingPicture playing = Wanderer(settings, 64).Movement.Start(new Dice(3));
            (int X, int Y) before = Place(playing, 64);
            var ways = new List<float>();
            for (int part = 0; part < 100; part++)
            {
                float x = 0f;
                float y = 0f;
                for (int step = 0; step < 5; step++)
                {
                    playing.Advance(0.05f);
                    (int X, int Y) after = Place(playing, 64);
                    x += Wrapped(after.X - before.X, 64);
                    y += Wrapped(after.Y - before.Y, 64);
                    before = after;
                }

                ways.Add(MathF.Sqrt(x * x + y * y) / 64f / 0.25f);
            }

            // The places are whole pixels, so a way is uncertain by up to one and a half.
            Assert.That(ways.Average(), Is.EqualTo(expected).Within(expected * 0.05f));
            Assert.That(ways, Is.All.EqualTo(expected).Within(expected * 0.05f + 0.1f));
        }

        [TestCase("", 1f, 0.6f, 60)]
        [TestCase("", 1f, 0.6f, 30)]
        [TestCase("", 1f, 0.6f, 144)]
        [TestCase("mother_strength=80\nmother_rate=6\n", 1f, 1f, 60)]
        [TestCase("mother_strength=0.5\nmother_rate=0.4\n", 0.5f, 0.4f, 60)]
        [TestCase("mother_strength=.3\nmother_rate=.5\n", 0.3f, 0.5f, 60)]
        public void AWanderingLayerTurnsAsItsSettingsSay(string settings, float strength, float rate, int frames)
        {
            var turns = new List<float>();
            var afterThree = new List<float>();
            var afterTen = new List<float>();
            Picture picture = Wanderer(settings);
            for (int seed = 0; seed < 150; seed++)
            {
                // One direction for each quarter of a second.
                float[] angles = Wander(picture, seed, 10.25f, frames);
                turns.AddRange(angles.Skip(2).Select((angle, index) => MathF.Abs(angle - angles[index]) / 0.5f));
                afterThree.Add(MathF.Abs(angles[12] - angles[0]));
                afterTen.Add(MathF.Abs(angles[40] - angles[0]));
            }

            // The places are whole pixels, which makes the directions uncertain by some degrees.
            float expected = 57f * strength / rate;
            Assert.That(turns.Max(), Is.LessThan(65f * strength + 20f));
            Assert.That(turns.Average(), Is.InRange(20f * strength, 50f * strength + 5f));
            Assert.That(Middle(afterThree), Is.InRange(expected * 0.3f, expected * 0.9f));
            Assert.That(Middle(afterTen), Is.InRange(expected * 0.6f, expected * 1.7f));
        }

        [TestCase("mother_rate=0\n")]
        [TestCase("mother_rate=-1\n")]
        public void WithARateOfNothingItGoesOnTurningAsItBegan(string settings)
        {
            Picture picture = Wanderer(settings);
            for (int seed = 0; seed < 20; seed++)
            {
                float[] angles = Wander(picture, seed, 10f, 60);
                float turn = (angles[angles.Length - 1] - angles[0]) / (angles.Length - 1);
                for (int part = 0; part < angles.Length; part++)
                {
                    Assert.That(angles[part], Is.EqualTo(angles[0] + turn * part).Within(10f));
                }
            }
        }

        [Test]
        public void NoTwoWanderTheSameWay()
        {
            var dice = new Dice(1);
            Picture picture = Wanderer(string.Empty);
            IMovingPicture one = picture.Movement.Start(dice);
            IMovingPicture other = picture.Movement.Start(dice);
            int together = 0;
            for (int step = 0; step < 100; step++)
            {
                one.Advance(0.1f);
                other.Advance(0.1f);
                together += Place(one, SIDE) == Place(other, SIDE) ? 1 : 0;
            }

            Assert.That(together, Is.LessThan(30));

            // The same numbers give the same way.
            one = picture.Movement.Start(new Dice(7));
            other = picture.Movement.Start(new Dice(7));
            for (int step = 0; step < 100; step++)
            {
                one.Advance(0.1f);
                other.Advance(0.1f);
            }

            Assert.That(Place(one, SIDE), Is.EqualTo(Place(other, SIDE)));
        }

        // ---- Helpers

        private static float Middle(List<float> values) => values.OrderBy(value => value).ElementAt(values.Count / 2);

        // A layer that is black but for its first pixel, which tells where it is. It is fast, so that whole pixels tell
        // its direction well enough.
        private Picture Wanderer(string settings) => Wanderer(settings + "mother_speed=10\n", SIDE);

        private Picture Wanderer(string settings, int side)
        {
            var layer = new byte[side * side];
            layer[0] = 255;
            files.All["mother.png"] = Png(side, side, GREY, layer);
            files.All["father.png"] = Png(side, side, GREY, new byte[side * side]);
            files.All["a.atd"] = Text(NAMES + $"width={side}\nheight={side}\nmother_move=wander\n" + settings);
            return pictures.Read("a");
        }

        private static (int X, int Y) Place(IMovingPicture playing, int side)
        {
            for (int pixel = 0; pixel < side * side; pixel++)
            {
                if (playing.Pixels[pixel * Picture.PIXEL_SIZE] != 0)
                {
                    return (pixel % side, pixel / side);
                }
            }

            throw new AssertionException("The layer's bright pixel is gone.");
        }

        private static int Wrapped(int way, int side) => (way + side + side / 2) % side - side / 2;

        // Its direction in degrees over each quarter of a second, counted on beyond a full turn.
        private static float[] Wander(Picture picture, int seed, float seconds, int rate)
        {
            IMovingPicture playing = picture.Movement.Start(new Dice(seed));
            (int X, int Y) before = Place(playing, SIDE);
            var angles = new List<float>();
            int steps = rate / 4;
            for (int part = 0; part < (int)(seconds * 4f); part++)
            {
                float x = 0f;
                float y = 0f;
                for (int step = 0; step < steps; step++)
                {
                    playing.Advance(0.25f / steps);
                    (int X, int Y) after = Place(playing, SIDE);
                    x += Wrapped(after.X - before.X, SIDE);
                    y += Wrapped(after.Y - before.Y, SIDE);
                    before = after;
                }

                float angle = MathF.Atan2(y, x) * 180f / MathF.PI;
                float last = angles.Count == 0 ? angle : angles[angles.Count - 1];
                angles.Add(angle + 360f * MathF.Round((last - angle) / 360f));
            }

            return angles.ToArray();
        }
    }
}

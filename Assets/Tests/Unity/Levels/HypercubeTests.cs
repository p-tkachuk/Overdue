using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Overdue.Levels;
using Overdue.Maps;
using Overdue.Models;
using UnityEngine;
using Vector2 = System.Numerics.Vector2;
using Vector3 = System.Numerics.Vector3;

namespace Overdue.Tests
{
    /// <summary>
    /// The cube of four dimensions, which is in no file: things.md, 11. Its middle is 50 units ahead of the eye. A place
    /// there is as many pixels from the picture's middle as it is units aside, times 80, by how far ahead it is.
    /// </summary>
    public sealed class HypercubeTests
    {
        private const float AHEAD = 50f;
        private const int CORNERS = 16;

        // What a face adds at most, and what it adds on average.
        private const int MOST_OF_FACE = 32;
        private const double FACE = 16;

        // So many pictures that the average of their colours is sure to be near what it should be.
        private const int MANY = 60;

        // The first face is drawn before all others, so nothing can hide its rim.
        private static readonly int[] FIRST_FACE = { 0, 2, 6, 4 };

        private DrawnLevel level;
        private Entity cube;

        [SetUp]
        public void Begin()
        {
            level = new DrawnLevel();
            cube = Add(Look.HYPERCUBE, AHEAD);
        }

        [TearDown]
        public void End() => level.Dispose();

        // The rims at the front are 40 units away, and those at the back 60. The pixels of those at the back have their
        // middles on the faces at the sides, which come towards the eye from there and hide them.
        [Test]
        public void UnturnedItIsACubeWithWhiteRimsAtTheFront()
        {
            level.Draw();
            foreach (int aside in new[] { -20, 20 })
            {
                AssertWhite(new Vector2(80 + aside, 60.5f), $"{aside} to the right");
                AssertWhite(new Vector2(80.5f, 60 + aside), $"{aside} down");
            }

            foreach (float aside in new[] { -40 / 3f, 40 / 3f })
            {
                Assert.That(IsWhiteAt(new Vector2(80 + aside, 60.5f)), Is.False, $"{aside} to the right");
                Assert.That(IsWhiteAt(new Vector2(80.5f, 60 + aside)), Is.False, $"{aside} down");
            }

            Assert.That(IsDark(level.At(57, 60)), "beside it");
            Assert.That(IsDark(level.At(102, 60)), "beside it on the right");
            Assert.That(Brightest(level.At(63, 60)), Is.LessThan(200), "between the rims");
            Assert.That(Brightest(level.Middle), Is.LessThanOrEqualTo((2 * MOST_OF_FACE) + 3), "in the middle");
        }

        // Of each of its two cubes the nearer face comes before the farther one, or behind it.
        [TestCase(0, 2)]
        [TestCase(180, 3)]
        public void AFaceHidesWhatComesLaterBehindIt(int yaw, int faces)
        {
            cube.PutAt(cube.Place, new Vector3(0, yaw, 0));
            Vector3 average = AverageOfMiddle();
            Assert.That((average.X + average.Y + average.Z) / 3, Is.EqualTo(faces * FACE).Within(5));
        }

        [Test]
        public void EachShowHasOtherColours()
        {
            var seen = new HashSet<Color32>();
            for (int time = 0; time < 10; time++)
            {
                Color32 before = level.Draw().Middle;
                Assert.That(level.Render().Middle, Is.EqualTo(before), "without a Show between them");
                seen.Add(before);
            }

            Assert.That(seen.Count, Is.GreaterThan(5));
            Assert.That(seen.Any(color => Math.Abs(color.r - color.g) > 5), "red and green are made each by itself");
            Assert.That(seen.Any(color => Math.Abs(color.g - color.b) > 5), "green and blue too");
        }

        [TestCase(30)]
        [TestCase(45)]
        [TestCase(77)]
        [TestCase(200)]
        [TestCase(-60)]
        public void ItTurnsThroughItself(float roll)
        {
            cube.PutAt(cube.Place, new Vector3(0, 0, roll));
            level.Draw();
            AssertTurned(roll);
        }

        [Test]
        public void ItTurnsBetweenTwoTicks()
        {
            level.Level.Ticks = 1;
            cube.MoveTo(cube.Place, new Vector3(0, 0, 80));
            level.Draw(0.25f);
            AssertTurned(20);
        }

        [Test]
        public void ItIsScaledAndMovedAsTheSquareIs()
        {
            cube.Look.Scale = new Vector3(1, 1.5f, 1);
            cube.Look.Offset = new Vector3(0, 10, 0);
            level.Draw();
            AssertWhite(new Vector2(80 - 50, 60.5f), "on the left, 25 units aside");
            AssertWhite(new Vector2(80 + 10, 60.5f), "on the right, 5 units aside");
            Assert.That(IsDark(level.At(26, 60)), "beside it");
        }

        [Test]
        public void ItIsAddedToWhatIsSolidBehindItAndHiddenByWhatIsNearer()
        {
            level.AddThing(MadeUpModel.Showing(level.Paint("grey", 100, 100, 100)), new Vector3(80, 0, 0));
            level.Draw();
            Assert.That((int)level.Middle.r, Is.InRange(100 - 3, 100 + (2 * MOST_OF_FACE) + 3), "before a pane");
            level.AddThing(MadeUpModel.Showing(level.Paint("green", 0, 200, 0)), new Vector3(20, 0, 0));
            level.Draw();
            DrawnLevel.AssertColor(level.Middle, 0, 200, 0, about: "behind a pane");
        }

        [Test]
        public void ItHidesWhatIsSortedBehindIt()
        {
            level.Paint("glass", 0, 0, 255, 200);
            level.Map.Add(DrawnLevel.Look("glass", Cover.SeeThrough), DrawnLevel.Wall(100));
            level.Draw();
            Assert.That((int)level.Middle.b, Is.LessThanOrEqualTo((2 * MOST_OF_FACE) + 3));
            Assert.That((int)level.At(20, 60).b, Is.EqualTo(200).Within(3), "beside it");
        }

        // A square writes depth too, so one that came later would not be seen through the cube.
        [Test]
        public void TheFartherOfItAndASquareComesFirst()
        {
            Entity square = Add(Look.SQUARE, 90);
            square.PutAt(square.Place, new Vector3(0, 180, 0));
            square.Look.Scale = new Vector3(10);
            square.Look.SquareColor = new Vector3(0.5f, 0, 0);
            level.Draw();
            Assert.That((int)level.Middle.r, Is.GreaterThanOrEqualTo(127 - 3));
        }

        [Test]
        public void OnlyWhoHidesItKeepsItFromBeingDrawn()
        {
            level.Map.SeesBox = (lowest, highest) => false;
            cube.Look.Alpha = 0f;
            cube.Look.Blend = Blend.Multiplies;
            cube.Look.Lighting = new Lighting(Lighting.BY_COLOR, new Vector3(0.1f), null);
            level.Draw();
            AssertWhite(new Vector2(60, 60.5f), "out of sight, with an alpha of 0");
            cube.Look.IsHidden = true;
            level.Draw();
            Assert.That(level.Count(color => !IsDark(color)), Is.Zero, "hidden");
            cube.Look.IsHidden = false;
            level.Shown.Unseen = cube;
            level.Draw();
            Assert.That(level.Count(color => !IsDark(color)), Is.Zero, "unseen");
        }

        // The middle of its front is 40 units away. The fog takes the place of a part of what each face adds.
        [Test]
        public void ItHasTheFog()
        {
            level.Level.Weather.Fog = new Fog(0.01f, Vector3.UnitZ);
            double kept = Math.Exp(-0.4);
            Vector3 average = AverageOfMiddle();
            Assert.That(average.X, Is.EqualTo(2 * FACE * kept).Within(5));
            Assert.That(average.Z, Is.EqualTo(2 * ((FACE * kept) + (MOST_OF_FACE * (1 - kept)))).Within(5));
        }

        [Test]
        public void NobodyIsAskedForItsModel()
        {
            level.Draw();
            Assert.That(level.Models.Asked, Has.No.Member(Look.HYPERCUBE));
            Assert.That(level.Models.AskedAhead, Has.No.Member(Look.HYPERCUBE));
        }

        [Test]
        public void OneThatComesInOrGoesIsSoAtOnce()
        {
            level.Draw();
            level.Level.Remove(cube);
            level.Draw();
            Assert.That(level.Count(color => !IsDark(color)), Is.Zero);
            Entity other = Add("nothing", AHEAD);
            other.Look.Model = Look.HYPERCUBE;
            level.Draw();
            AssertWhite(new Vector2(60, 60.5f), "one that has come");
            other.Look.Model = Look.SQUARE;
            level.Draw();
            Assert.That(level.Count(color => !IsDark(color)), Is.Zero, "a square that looks away");
        }

        private Entity Add(string model, float ahead)
        {
            Entity thing = level.AddThing(MadeUpModel.Showing("nothing"), new Vector3(ahead, 0, 0));
            thing.Look.Model = model;
            return thing;
        }

        private Vector3 AverageOfMiddle()
        {
            Vector3 sum = Vector3.Zero;
            for (int time = 0; time < MANY; time++)
            {
                Color32 color = level.Draw().Middle;
                sum += new Vector3(color.r, color.g, color.b);
            }

            return sum / MANY;
        }

        // The rim of the first face is where it should be, though its own face breaks it up, and nothing is drawn beyond
        // all the corners.
        private void AssertTurned(float roll)
        {
            Vector2[] corners = Enumerable.Range(0, CORNERS).Select(corner => OnPicture(corner, roll)).ToArray();
            for (int side = 0; side < FIRST_FACE.Length; side++)
            {
                Vector2 from = corners[FIRST_FACE[side]];
                Vector2 to = corners[FIRST_FACE[(side + 1) % FIRST_FACE.Length]];
                int seen = new[] { 0.2f, 0.5f, 0.8f }.Count(share => IsWhiteAt(Vector2.Lerp(from, to, share)));
                Assert.That(seen, Is.GreaterThanOrEqualTo(2), $"places of three on side {side} that are white");
            }

            int left = (int)MathF.Floor(corners.Min(corner => corner.X));
            int right = (int)MathF.Ceiling(corners.Max(corner => corner.X));
            for (int row = 0; row < DrawnLevel.HEIGHT; row++)
            {
                Assert.That(IsDark(level.At(left - 2, row)), $"left of it, row {row}");
                Assert.That(IsDark(level.At(right + 2, row)), $"right of it, row {row}");
            }
        }

        // Where a corner is on the picture, by the rules of the spec.
        private static Vector2 OnPicture(int corner, float roll)
        {
            (float sine, float cosine) = (MathF.Sin(roll * MathF.PI / 180f), MathF.Cos(roll * MathF.PI / 180f));
            float a = (corner & 8) != 0 ? 10 : -10;
            var rest = new[]
            {
                (corner & 4) != 0 ? 10f : -10f, (corner & 2) != 0 ? 10f : -10f, (corner & 1) != 0 ? 10f : -10f,
            };
            for (int number = 0; number < rest.Length; number++)
            {
                float old = rest[number];
                rest[number] = (old * cosine) - (a * sine);
                a = (a * cosine) + (old * sine);
            }

            // A thing rolls about the way it looks: what is above it goes to its left.
            float left = (rest[1] * cosine) + (rest[2] * sine);
            float up = (rest[2] * cosine) - (rest[1] * sine);
            float ahead = AHEAD + rest[0];
            return new Vector2(80 - (80 * left / ahead), 60 - (80 * up / ahead));
        }

        private void AssertWhite(Vector2 place, string about) =>
            Assert.That(IsWhiteAt(place), $"no white at ({place.X:0}, {place.Y:0}): {about}");

        // One of the pixels at a place or right beside it is white: a line one pixel wide goes through there.
        private bool IsWhiteAt(Vector2 place)
        {
            int darkest = 0;
            for (int across = -1; across <= 1; across++)
            {
                for (int down = -1; down <= 1; down++)
                {
                    Color32 color = level.At((int)place.X + across, (int)place.Y + down);
                    darkest = Math.Max(darkest, Math.Min(color.r, Math.Min(color.g, color.b)));
                }
            }

            return darkest >= 250;
        }

        private static bool IsDark(Color32 color) => Brightest(color) == 0;

        private static int Brightest(Color32 color) => Math.Max(color.r, Math.Max(color.g, color.b));
    }
}

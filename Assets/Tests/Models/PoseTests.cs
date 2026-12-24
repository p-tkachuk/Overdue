using System;
using System.Linq;
using System.Numerics;
using System.Threading;
using System.Threading.Tasks;
using NUnit.Framework;
using Overdue.Models;

namespace Overdue.Tests
{
    /// <summary>The shape of a model from frame to frame.</summary>
    public sealed class PoseTests
    {
        private const float NEAR = 1e-4f;

        [TestCase(0, 255, 7, 200)]
        [TestCase(1, 2047, 1023, 1500)]
        [TestCase(2, 65535, 40000, 300)]
        public void PlacesAreUnpacked(int packing, int x, int y, int z)
        {
            MadeUpModel made = MadeUpModel.Triangle(new MadeUpFrame("still_a_1", (x, y, z), (1, 2, 3), (0, 0, 0))
            {
                Steps = new Vector3(0.5f, 0.25f, 2f), Corner = new Vector3(-10f, 20f, 30f),
            });
            made.Packing = packing;
            Vector3[] places = MadeUpGame.PlacesOf(new MadeUpGame().Read(made), new Moment(0));

            Near(places[0], new Vector3(x * 0.5f - 10f, y * 0.25f + 20f, z * 2f + 30f), 1e-2f);
            Near(places[1], new Vector3(-9.5f, 20.5f, 36f));
            Near(places[2], new Vector3(-10f, 20f, 30f));
        }

        [TestCase(0)]
        [TestCase(1)]
        [TestCase(2)]
        public void ANormalIsTheOneOfItsNumber(int packing)
        {
            // Bits above the lowest 11 mean nothing.
            MadeUpModel made = MadeUpModel.Triangle(
                new MadeUpFrame("still_a_1", (0, 0, 0), (10, 0, 0), (0, 10, 0))
                    { Normals = new[] { 0, 1234, 2047 | 0xA800 } });
            made.Packing = packing;
            Vector3[] normals = MadeUpGame.NormalsOf(new MadeUpGame().Read(made), new Moment(0));

            Near(normals[0], MadeUpGame.Normal(0));
            Near(normals[1], MadeUpGame.Normal(1234));
            Near(normals[2], MadeUpGame.Normal(2047));
        }

        [Test]
        public void TheOlderVersionHasItsNormalsWorkedOut()
        {
            MadeUpModel made = Roof();
            made.Version = 14;

            IsRoof(MadeUpGame.NormalsOf(new MadeUpGame().Read(made), new Moment(0)));
        }

        [Test]
        public void WithoutTheTableAllNormalsAreWorkedOut()
        {
            var game = new MadeUpGame();
            game.Tables.All.Clear();

            IsRoof(MadeUpGame.NormalsOf(game.Read(Roof()), new Moment(0)));
        }

        [Test]
        public void BetweenTwoFramesAllIsMixed()
        {
            var one = new MadeUpFrame("walk_a_1", (0, 0, 0), (10, 0, 0), (0, 10, 0)) { Normals = new[] { 100, 0, 0 } };
            var two = new MadeUpFrame("walk_a_2", (4, 0, 0), (10, 8, 0), (0, 10, 40))
                { Normals = new[] { 1900, 0, 0 } };
            IModel model = new MadeUpGame().Read(MadeUpModel.Triangle(one, two));
            var moment = new Moment(0, 1, 0.25f);

            Vector3[] places = MadeUpGame.PlacesOf(model, moment);
            Near(places[0], new Vector3(1, 0, 0));
            Near(places[1], new Vector3(10, 2, 0));
            Near(places[2], new Vector3(0, 10, 10));
            // It is not made 1 long again.
            Near(MadeUpGame.NormalsOf(model, moment)[0],
                MadeUpGame.Normal(100) * 0.75f + MadeUpGame.Normal(1900) * 0.25f);
            Near(MadeUpGame.PlacesOf(model, new Moment(1, 0, 0f))[0], new Vector3(4, 0, 0));
            Near(MadeUpGame.PlacesOf(model, new Moment(0, 1, 1f))[0], new Vector3(4, 0, 0));
        }

        [Test]
        public void AFrameThatTheModelDoesNotHaveIsItsFirst()
        {
            var one = new MadeUpFrame("walk_a_1", (1, 0, 0), (10, 0, 0), (0, 10, 0));
            var two = new MadeUpFrame("walk_a_2", (5, 0, 0), (10, 0, 0), (0, 10, 0));
            IModel model = new MadeUpGame().Read(MadeUpModel.Triangle(one, two));

            Near(MadeUpGame.PlacesOf(model, new Moment(2))[0], new Vector3(1, 0, 0));
            Near(MadeUpGame.PlacesOf(model, new Moment(-1))[0], new Vector3(1, 0, 0));
            Near(MadeUpGame.PlacesOf(model, new Moment(1, 7, 0.5f))[0], new Vector3(3, 0, 0));
            Near(model.BoxOf(9).Lowest, new Vector3(0, 0, 0));
        }

        [TestCase(float.NaN)]
        [TestCase(-4.3e8f)]
        [TestCase(float.PositiveInfinity)]
        public void AFrameThatWasNeverFilledIsAPoint(float rubbish)
        {
            var one = new MadeUpFrame("walk_a_1", (1, 0, 0), (10, 0, 0), (0, 10, 0));
            var two = new MadeUpFrame("", (5, 0, 0), (10, 0, 0), (0, 10, 0))
            {
                Steps = Vector3.Zero, Corner = new Vector3(0, rubbish, 0),
            };
            IModel model = new MadeUpGame().Read(MadeUpModel.Triangle(one, two));

            Assert.That(MadeUpGame.PlacesOf(model, new Moment(1)), Is.All.EqualTo(Vector3.Zero));
            Assert.That(MadeUpGame.NormalsOf(model, new Moment(1)), Is.All.EqualTo(Vector3.UnitZ));
            Assert.That(model.BoxOf(1).Highest, Is.EqualTo(Vector3.Zero));
        }

        [Test]
        public void ABoxIsAroundAllPlacesOfItsFrame()
        {
            var one = new MadeUpFrame("walk_a_1", (1, 4, 3), (10, 2, 3), (6, 9, 0)) { Corner = new Vector3(-3, 0, 1) };
            var two = new MadeUpFrame("walk_a_2", (0, 0, 0), (100, 0, 0), (0, 100, 0));
            Box box = new MadeUpGame().Read(MadeUpModel.Triangle(one, two)).BoxOf(0);

            Near(box.Lowest, new Vector3(-2, 2, 1));
            Near(box.Highest, new Vector3(7, 9, 4));
        }

        [TestCase(15)]
        [TestCase(14)]
        public void PosingMakesNoGarbage(int version)
        {
            var one = new MadeUpFrame("walk_a_1", (1, 0, 0), (10, 0, 0), (0, 10, 0));
            var two = new MadeUpFrame("walk_a_2", (5, 0, 0), (10, 0, 0), (0, 10, 0));
            MadeUpModel made = MadeUpModel.Triangle(one, two);
            made.Version = version;
            IModel model = new MadeUpGame().Read(made);
            var places = new Vector3[3];
            var normals = new Vector3[3];
            var stance = new Stance(Vector3.One, Vector3.One, Vector3.One);
            void Round()
            {
                var moment = new Moment(0, 1, 0.5f);
                model.Pose(moment, places, normals);
                model.BoxOf(1);
                Standing standing = model.Stand(stance, moment);
                model.SpotAt(0, moment, standing);
            }

            Round();
            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int round = 0; round < 1000; round++)
            {
                Round();
            }

            Assert.That(GC.GetAllocatedBytesForCurrentThread() - before, Is.LessThan(1000));
        }

        [Test]
        public void SeveralThreadsMayAskAtOnce()
        {
            // The first place is a hundred times the frame along X.
            IModel model = new MadeUpGame().Read(MadeUpModel.Triangle(Enumerable.Range(0, 5)
                .Select(frame => new MadeUpFrame($"walk_a_{frame}", (frame * 50, 0, 0), (0, 0, 0), (0, 10, 0))
                    { Steps = new Vector3(2, 1, 1) })
                .ToArray()));
            int wrong = 0;
            Parallel.For(0, 100000, round =>
            {
                Span<Vector3> places = stackalloc Vector3[3];
                Span<Vector3> normals = stackalloc Vector3[3];
                model.Pose(new Moment(round % 5, round / 5 % 5, 0.5f), places, normals);
                if (Math.Abs(places[0].X - (round % 5 + round / 5 % 5) * 50) > 0.01f)
                {
                    Interlocked.Increment(ref wrong);
                }
            });

            Assert.That(wrong, Is.Zero);
        }

        // A flat square of two triangles, and a triangle that slopes down from one of its sides.
        private static MadeUpModel Roof()
        {
            var model = new MadeUpModel();
            model.Frames.Add(new MadeUpFrame("still_a_1",
                (0, 20, 10), (10, 20, 10), (0, 0, 10), (10, 0, 10), (0, 30, 0))
            {
                Normals = new[] { 5, 5, 5, 5, 5 },
            });
            // Clockwise as seen from the front.
            model.Triangles.Add(new[] { 0, 1, 3 });
            model.Triangles.Add(new[] { 0, 3, 2 });
            model.Triangles.Add(new[] { 0, 4, 1 });
            model.Surfaces.Add(new MadeUpSurface("coat.bmp").Fan((0, 0, 0), (1, 0, 0), (3, 0, 0), (2, 0, 0)));
            return model;
        }

        private static void IsRoof(Vector3[] normals)
        {
            Faces(normals[2], Vector3.UnitZ);
            Faces(normals[3], Vector3.UnitZ);
            Faces(normals[4], Vector3.Normalize(new Vector3(0, 1, 1)));
            // The cross product of a flat triangle is (0, 0, 200) and that of the slope (0, 100, 100).
            Faces(normals[0], Vector3.Normalize(new Vector3(0, 100, 500)));
            Faces(normals[1], Vector3.Normalize(new Vector3(0, 100, 300)));
        }

        // Within four degrees, as far as a direction of the table may be off.
        private static void Faces(Vector3 normal, Vector3 expected) =>
            Assert.That(Vector3.Dot(normal, expected), Is.GreaterThan(0.9975f), $"{normal} and not {expected}");

        private static void Near(Vector3 actual, Vector3 expected, float tolerance = NEAR) =>
            Assert.That(Vector3.Distance(actual, expected), Is.LessThan(tolerance), $"{actual} and not {expected}");
    }
}

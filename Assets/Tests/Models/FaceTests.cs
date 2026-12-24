using System;
using System.IO;
using System.Linq;
using System.Numerics;
using NUnit.Framework;
using Overdue.Models;

namespace Overdue.Tests
{
    /// <summary>Faces that are written in a text.</summary>
    public sealed class FaceTests
    {
        private const float NEAR = 1e-4f;

        [Test]
        public void ATextWithBoneAndShapesHasAFace()
        {
            var face = MadeUpFace.OfShapes(3);

            Assert.That(new MadeUpGame().ReadText(face.ToString()).HasFace, Is.True);
            Assert.That(new MadeUpGame().ReadText(MadeUpFace.LOOK).HasFace, Is.False);
            Assert.That(new MadeUpGame().ReadText(MadeUpFace.LOOK + face.BoneBlock()).HasFace, Is.False);
            Assert.That(new MadeUpGame().ReadText(MadeUpFace.LOOK + face.ShapesBlock()).HasFace, Is.False);
        }

        [Test]
        public void AModelWithoutAFaceStaysAsItIs()
        {
            IModel model = new MadeUpGame().Read(MadeUpModel.Triangle());

            Assert.That(model.HasFace, Is.False);
            Assert.That(MadeUpGame.PlacesOf(model, new Moment(0), (0, 1f)),
                Is.EqualTo(MadeUpGame.PlacesOf(model, new Moment(0))));
        }

        // The shape n moves the place by n + 1.
        [TestCase(0, 2)]
        [TestCase(8, 10)]
        [TestCase(9, 1)]
        [TestCase(10, 12)]
        [TestCase(18, 20)]
        [TestCase(19, 0)]
        [TestCase(24, 0)]
        public void AChannelOpensItsShape(int channel, float by)
        {
            IModel model = new MadeUpGame().ReadText(MadeUpFace.OfShapes(22).ToString());

            Near(MadeUpGame.PlacesOf(model, new Moment(0), (channel, 1f))[0], new Vector3(by, 0, 0));
        }

        [Test]
        public void AChannelWithoutAShapeDoesNothing()
        {
            IModel model = new MadeUpGame().ReadText(MadeUpFace.OfShapes(3).ToString());

            Near(MadeUpGame.PlacesOf(model, new Moment(0), (2, 1f), (12, 1f))[0], Vector3.Zero);
        }

        [Test]
        public void ShapesAreAddedAsFarAsTheyAreOpen()
        {
            IModel model = new MadeUpGame().ReadText(MadeUpFace.OfShapes(5).ToString());
            Vector3[] places = MadeUpGame.PlacesOf(model, new Moment(0), (0, 0.5f), (3, 0.25f), (1, -1f));

            Near(places[0], new Vector3(1f + 1.25f, 0, 0));
            Near(places[1], new Vector3(10, 0, 0));
        }

        [Test]
        public void ChannelsThatAreMissingAreClosed()
        {
            IModel model = new MadeUpGame().ReadText(MadeUpFace.OfShapes(5).ToString());
            Vector3[] places = MadeUpGame.PlacesOf(model, new Moment(0));
            model.MoveFace(new Moment(0), new[] { 1f }, places);
            model.MoveFace(new Moment(0), Span<float>.Empty, places);

            Near(places[0], new Vector3(2, 0, 0));
        }

        [Test]
        public void AMoveIsTurnedWithTheHead()
        {
            var face = new MadeUpFace();
            face.Matrices.Add(new Matrix4x4(0, 1, 0, 9, 0, 0, 1, 9, 2, 0, 0, 9, 7, 8, 9, 1));
            face.Shapes.Add(new[] { (2, new Vector3(1, 10, 100)) });
            IModel model = new MadeUpGame().ReadText(face.ToString());

            Near(MadeUpGame.PlacesOf(model, new Moment(0), (9, 1f))[2], new Vector3(200, 10 + 1, 10));
        }

        [Test]
        public void BetweenTwoFramesTheMoveIsMixed()
        {
            IModel model = Turning(new MadeUpFrame("talk_a_1", (0, 0, 0), (1, 0, 0), (0, 1, 0)),
                new MadeUpFrame("talk_a_2", (0, 0, 8), (1, 0, 0), (0, 1, 0)));

            Near(MadeUpGame.PlacesOf(model, new Moment(0, 1, 0.25f), (9, 1f))[0], new Vector3(3, 1, 2));
        }

        [Test]
        public void InAFrameWithoutAMatrixTheFaceStaysAsItIs()
        {
            var game = new MadeUpGame();
            game.ReadText(MadeUpFace.OfShapes(1).ToString());
            game.Files.All[MadeUpGame.PATH] = MadeUpModel.Triangle(
                new MadeUpFrame("talk_a_1", (0, 0, 0), (1, 0, 0), (0, 1, 0)),
                new MadeUpFrame("talk_a_2", (0, 0, 0), (1, 0, 0), (0, 1, 0))).ToFile();
            IModel model = game.Models.Read(MadeUpGame.TEXT_PATH);

            Near(MadeUpGame.PlacesOf(model, new Moment(1), (9, 1f))[0], Vector3.Zero);
        }

        [TestCase(2, 2)]
        [TestCase(-1, -1)]
        [TestCase(0, 2)]
        public void AFrameThatIsNotThereMovesTheFaceAsTheFirst(int frame, int next)
        {
            IModel model = Turning(new MadeUpFrame("talk_a_1", (0, 0, 0), (1, 0, 0), (0, 1, 0)),
                new MadeUpFrame("talk_a_2", (0, 0, 0), (1, 0, 0), (0, 1, 0)));

            Near(MadeUpGame.PlacesOf(model, new Moment(frame, next, 0.5f), (9, 1f))[0], new Vector3(4, 0, 0));
        }

        [Test]
        public void TheNormalsStay()
        {
            IModel model = new MadeUpGame().ReadText(MadeUpFace.OfShapes(1).ToString());

            Assert.That(MadeUpGame.NormalsOf(model, new Moment(0))[0],
                Is.EqualTo(MadeUpGame.NormalsOf(new MadeUpGame().ReadText(MadeUpFace.LOOK), new Moment(0))[0]));
        }

        [Test]
        public void ABlockThatIsCutShortIsAsIfItWasNotThere()
        {
            string text = MadeUpFace.OfShapes(3).ToString();
            IModel cut = new MadeUpGame().ReadText(text.Substring(0, text.Length - 6));
            IModel other = new MadeUpGame().ReadText(text + "$CLAP:00000009:00000018:11223344\n&Knock.Knock/\n");

            Assert.That(cut.HasFace, Is.False);
            Assert.That(cut.Look(null, null), Is.Not.Null);
            Assert.That(other.HasFace, Is.True);
        }

        [Test]
        public void ADamagedBlockIsReadOrRefusedAndNothingElse()
        {
            byte[] shapes = { 0, 0, 0, 0, 0, 0, 0, 0, 72, 69, 65, 68, 255, 255, 255, 127, 0, 0, 0, 0, 255, 0, 0, 0 };
            string bone = MadeUpFace.OfShapes(1).BoneBlock();
            for (int length = 0; length <= shapes.Length; length++)
            {
                foreach (byte count in new byte[] { 0, 1, 255 })
                {
                    byte[] bytes = shapes.Take(length).ToArray();
                    for (int at = 12; at < Math.Min(16, length); at++)
                    {
                        bytes[at] = at == 12 ? count : (byte)(count == 255 ? 255 : 0);
                    }

                    try
                    {
                        IModel model = new MadeUpGame().ReadText(
                            MadeUpFace.LOOK + bone + MadeUpFace.Block("MRPH", bytes));
                        MadeUpGame.PlacesOf(model, new Moment(0), (9, 1f), (0, 1f));
                    }
                    catch (InvalidDataException)
                    {
                    }
                }
            }
        }

        [Test]
        public void MovingAFaceMakesNoGarbage()
        {
            IModel model = new MadeUpGame().ReadText(MadeUpFace.OfShapes(20).ToString());
            var channels = Enumerable.Repeat(0.5f, FaceChannel.COUNT).ToArray();
            var places = new Vector3[model.PlaceCount];
            model.MoveFace(new Moment(0), channels, places);
            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int round = 0; round < 1000; round++)
            {
                model.MoveFace(new Moment(0), channels, places);
            }

            Assert.That(GC.GetAllocatedBytesForCurrentThread() - before, Is.LessThan(1000));
        }

        // The shape 0 moves the place 0 by (4, 0, 0) in the first frame and by (0, 4, 0) in the second.
        private static IModel Turning(MadeUpFrame one, MadeUpFrame two)
        {
            var face = new MadeUpFace();
            face.Matrices.Add(Matrix4x4.Identity);
            face.Matrices.Add(new Matrix4x4(0, 1, 0, 0, 1, 0, 0, 0, 0, 0, 1, 0, 0, 0, 0, 1));
            face.Shapes.Add(new[] { (0, new Vector3(4, 0, 0)) });
            var game = new MadeUpGame();
            game.ReadText(face.ToString());
            game.Files.All[MadeUpGame.PATH] = MadeUpModel.Triangle(one, two).ToFile();
            return game.Models.Read(MadeUpGame.TEXT_PATH);
        }

        private static void Near(Vector3 actual, Vector3 expected) =>
            Assert.That(Vector3.Distance(actual, expected), Is.LessThan(NEAR), $"{actual} and not {expected}");
    }
}

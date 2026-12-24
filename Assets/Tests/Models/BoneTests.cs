using System;
using System.IO;
using System.Linq;
using System.Numerics;
using System.Threading;
using System.Threading.Tasks;
using NUnit.Framework;
using Overdue.Models;

namespace Overdue.Tests
{
    /// <summary>The shapes of models with bones.</summary>
    public sealed class BoneTests
    {
        private const float NEAR = 1e-3f;

        [Test]
        public void AtRestTheAxesAreExchanged()
        {
            var made = new MadeUpBones();
            made.Places[1] = new MadeUpBonePlace(1, 2, 3);

            Near(PlaceOf(made, 1), new Vector3(-3, 1, 2));
        }

        [Test]
        public void APoseTurnsAboutZThenXThenYAndMovesThen()
        {
            Near(Posed(new Vector3(5, 6, 7), new Vector3(90, 0, 90)), new Vector3(0, 0, 1) + new Vector3(-7, 5, 6));
            Near(Posed(Vector3.Zero, new Vector3(0, 90, 90)), new Vector3(-1, 0, 0));
            Near(Posed(Vector3.Zero, new Vector3(90, 0, 0)), new Vector3(1, 0, 0));
        }

        [Test]
        public void ABoneGoesWithTheOneItHangsOnAndWithTheWhole()
        {
            MadeUpBones made = Chain();
            made.Frames[0] = new[]
            {
                new MadeUpPose(new Vector3(0, 0, 100)),
                // The first bone is the outer one and hangs on the second.
                new MadeUpPose(new Vector3(10, 0, 0)),
                new MadeUpPose(new Vector3(0, 1, 0), new Vector3(0, 0, 90)),
            };
            made.Places[1] = new MadeUpBonePlace(1, 0, 0, 0);

            // Moved to (11, 0, 0), turned to (0, 11, 0), moved to (0, 12, 0) and with the whole to (0, 12, 100).
            Near(PlaceOf(made, 1), new Vector3(-100, 0, 12));
        }

        [Test]
        public void APlaceIsFirstTakenIntoTheSpaceOfItsBone()
        {
            var made = new MadeUpBones();
            made.Bones[0] = (-1, Matrix4x4.CreateRotationZ(MathF.PI / 2) * Matrix4x4.CreateTranslation(0, -10, 0));
            made.Frames[0][1] = new MadeUpPose(Vector3.Zero, new Vector3(0, 0, 90));

            // (10, 0, 0) is turned to (0, 10, 0) and moved to (0, 0, 0). (0, 10, 0) comes to (-10, -10, 0), and the
            // pose turns that to (10, -10, 0).
            Near(PlaceOf(made, 1), Vector3.Zero);
            Near(PlaceOf(made, 2), new Vector3(0, 10, -10));
        }

        [Test]
        public void APlaceFollowsOnlyItsFirstBone()
        {
            MadeUpBones made = Chain();
            made.Bones[0] = (-1, Matrix4x4.Identity);
            made.Frames[0][2] = new MadeUpPose(new Vector3(0, 0, -3));
            made.Places[0] = new MadeUpBonePlace(0, 0, 0, 1, 0);
            made.Places[1] = new MadeUpBonePlace(0, 0, 0, 0, 1);

            Near(PlaceOf(made, 0), new Vector3(3, 0, 0));
            Near(PlaceOf(made, 1), Vector3.Zero);
        }

        [Test]
        public void APlaceWithoutABoneFollowsThatOfTheNextNumber()
        {
            MadeUpBones made = Chain();
            made.Bones[0] = (-1, Matrix4x4.Identity);
            made.Frames[0][2] = new MadeUpPose(new Vector3(0, 0, -3));
            made.Places[0].Bones = Array.Empty<int>();

            // The next place names one bone, so the number behind is 1.
            Near(PlaceOf(made, 0), new Vector3(3, 0, 0));
            Near(PlaceOf(made, 1), new Vector3(0, 10, 0));
        }

        [TestCase]
        [TestCase(1)]
        [TestCase(-1)]
        public void AFileWithABoneThatIsNotThereIsReadOrRefusedAndNothingElse(params int[] bones)
        {
            // Without a bone the place gets the number 1 of the next place, and there is no bone 1.
            var made = new MadeUpBones();
            made.Places[0].Bones = bones;
            try
            {
                Assert.That(PlaceOf(made, 0).Length(), Is.LessThan(2e7f));
            }
            catch (InvalidDataException)
            {
            }
        }

        [Test]
        public void BetweenTwoFramesPlacesAreMixedAndNotPoses()
        {
            var made = new MadeUpBones();
            made.Sequences[0] = ("turn_a", 3, 4);
            made.Frames.Add(new[] { new MadeUpPose(), new MadeUpPose(Vector3.Zero, new Vector3(0, 0, 180)) });

            // From (10, 0, 0) to (-10, 0, 0) through the middle.
            Near(MadeUpGame.PlacesOf(new MadeUpGame().Read(made), new Moment(0, 1, 0.75f))[1], new Vector3(0, -5, 0));
        }

        [Test]
        public void NormalsAreTurnedAndOneLong()
        {
            var made = new MadeUpBones();
            made.Places[1].Normal = new Vector3(0, 3, 4);
            made.Places[2].Normal = Vector3.Zero;
            made.Frames[0][1] = new MadeUpPose(new Vector3(7, 7, 7), new Vector3(0, 90, 0));
            Vector3[] normals = MadeUpGame.NormalsOf(new MadeUpGame().Read(made), new Moment(0));

            // About X from (0, 0.6, 0.8) to (0, -0.8, 0.6).
            Near(normals[1], new Vector3(-0.6f, 0, -0.8f));
            Near(normals[2], Vector3.UnitZ);
        }

        [Test]
        public void BetweenTwoFramesNormalsAreMixed()
        {
            var made = new MadeUpBones();
            made.Sequences[0] = ("turn_a", 0, 1);
            made.Places[1].Normal = Vector3.UnitX;
            made.Frames.Add(new[] { new MadeUpPose(), new MadeUpPose(Vector3.Zero, new Vector3(0, 0, 90)) });

            // From (1, 0, 0) to (0, 1, 0).
            Near(MadeUpGame.NormalsOf(new MadeUpGame().Read(made), new Moment(0, 1, 0.25f))[1],
                new Vector3(0, 0.75f, 0.25f));
        }

        [Test]
        public void TheBoxIsAroundThePosedPlaces()
        {
            var made = new MadeUpBones();
            made.Frames[0][0] = new MadeUpPose(new Vector3(0, 0, -100));
            Box box = new MadeUpGame().Read(made).BoxOf(0);

            Near(box.Lowest, new Vector3(100, 0, 0));
            Near(box.Highest, new Vector3(100, 10, 10));
        }

        [TestCase(3, 3)]
        [TestCase(8, 0)]
        public void EveryFrameHasItsOwnBox(int frame, float across)
        {
            Box box = new MadeUpGame().Read(Waving()).BoxOf(frame);

            Near(box.Lowest, new Vector3(0, across, 0));
            Near(box.Highest, new Vector3(0, across + 10, 10));
        }

        [Test]
        public void SequencesAreListedAndEqualNeighboursAreOne()
        {
            MadeUpBones made = Waving();
            IModel model = new MadeUpGame().Read(made);

            Assert.That(model.FrameCount, Is.EqualTo(8));
            Assert.That(model.Sequences.Select(one => $"{one.Name} {one.First} {one.Count}"),
                Is.EqualTo(new[] { "wave_a 0 5", "bow_a_ 5 1", "wave_a 6 2" }));
        }

        [Test]
        public void AFrameThatIsNotThereIsTheFirst()
        {
            var made = new MadeUpBones();

            Near(MadeUpGame.PlacesOf(new MadeUpGame().Read(made), new Moment(-1, 7, 0.5f))[1], new Vector3(0, 10, 0));
        }

        [Test]
        public void FramesWithoutTheWholePoseAreReadAsIfTheyHadIt()
        {
            var made = new MadeUpBones { SkipsWholePose = true };
            made.Sequences[0] = ("odd_a", 0, 2);
            made.Frames.Clear();
            for (int frame = 0; frame < 3; frame++)
            {
                made.Frames.Add(new[] { null, new MadeUpPose(new Vector3(0, 0, -1 - frame)) });
            }

            made.BehindTheFrames.Add(new MadeUpPose(new Vector3(0, 0, -40)));
            IModel model = new MadeUpGame().Read(made);

            // Each frame takes two poses: the first two of the three, then the third and what is behind it.
            Near(MadeUpGame.PlacesOf(model, new Moment(0))[0], new Vector3(3, 0, 0));
            Near(MadeUpGame.PlacesOf(model, new Moment(1))[0], new Vector3(43, 0, 0));
            // The third is behind the file's end: any place will do that is not too far off.
            Assert.That(MadeUpGame.PlacesOf(model, new Moment(2))[0].Length(), Is.LessThan(2e7f));
        }

        [Test]
        public void AFileWithoutThePosesOfItsBonesIsDamage()
        {
            var made = new MadeUpBones();
            made.Sequences[0] = ("still_a", 0, 9);
            made.Frames.AddRange(Enumerable.Range(0, 9).Select(_ => new MadeUpPose[0]));

            Assert.Throws<InvalidDataException>(() => new MadeUpGame().Read(made));
        }

        [TestCase(float.NaN)]
        [TestCase(float.PositiveInfinity)]
        [TestCase(-1e8f)]
        public void APlaceTooFarOffIsAtTheOrigin(float far)
        {
            var made = new MadeUpBones();
            made.Frames[0][1] = new MadeUpPose(new Vector3(0, far, 0));

            Assert.That(PlaceOf(made, 1), Is.EqualTo(Vector3.Zero));
        }

        [Test]
        public void ADamagedFileIsReadOrRefusedAndNothingElse()
        {
            MadeUpBones made = Waving();
            made.Shapes.Add(new[] { (1, Vector3.One) });
            made.Spots.Add(("hook", 0));
            byte[] whole = made.ToFile();
            var random = new Random(7);
            for (int round = 0; round < 3000; round++)
            {
                byte[] file = whole.Take(round % 3 == 0 ? random.Next(whole.Length) : whole.Length).ToArray();
                for (int change = 0; change < round % 4 && file.Length > 0; change++)
                {
                    int at = random.Next(round % 2 == 0 ? Math.Min(144, file.Length) : file.Length);
                    file[at] = (byte)(random.Next(3) == 0 ? 255 : random.Next(256));
                }

                var game = new MadeUpGame();
                game.Files.All[MadeUpGame.BONES_PATH] = file;
                try
                {
                    IModel model = game.Models.Read(MadeUpGame.BONES_PATH);
                    MadeUpGame.NormalsOf(model, new Moment(0, 1, 0.5f));
                    MadeUpGame.PlacesOf(model, new Moment(0, 1, 0.5f), (0, 1f));
                    model.BoxOf(1);
                    model.Look(null, _ => true);
                }
                catch (InvalidDataException)
                {
                }
            }
        }

        [Test]
        public void BonesInACircleAreDamage()
        {
            MadeUpBones made = Chain();
            made.Bones[1] = (0, Matrix4x4.Identity);

            Assert.Throws<InvalidDataException>(() => new MadeUpGame().Read(made));
        }

        [Test]
        public void ACornerAtAPlaceThatIsNotThereIsDamage()
        {
            var made = new MadeUpBones();
            made.Triangles[0] = new[] { (0, 0f, 0f), (1, 1f, 0f), (3, 0f, 1f) };

            Assert.Throws<InvalidDataException>(() => new MadeUpGame().Read(made));
        }

        [Test]
        public void ANormalThatIsNoNumberDoesNoHarm()
        {
            var made = new MadeUpBones();
            made.Places[1].Normal = new Vector3(float.NaN, float.NaN, float.NaN);
            IModel model = new MadeUpGame().Read(made);

            Near(MadeUpGame.NormalsOf(model, new Moment(0))[2], Vector3.UnitY);
            Near(MadeUpGame.PlacesOf(model, new Moment(0))[1], new Vector3(0, 10, 0));
        }

        [Test]
        public void AnotherVersionIsDamage() =>
            Assert.Throws<InvalidDataException>(() => new MadeUpGame().Read(new MadeUpBones { Version = 10 }));

        [Test]
        public void PosingMakesNoGarbage()
        {
            MadeUpBones made = Waving();
            made.Shapes.Add(new[] { (1, Vector3.One) });
            IModel model = new MadeUpGame().Read(made);
            var standing = new Standing(Vector3.One, Quaternion.Identity, Vector3.Zero);
            var places = new Vector3[model.PlaceCount];
            var normals = new Vector3[model.PlaceCount];
            var channels = new[] { 1f };
            void Round()
            {
                var moment = new Moment(1, 2, 0.5f);
                model.Pose(moment, places, normals);
                model.MoveFace(moment, channels, places);
                model.BoxOf(3);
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
            IModel model = new MadeUpGame().Read(Waving());
            int wrong = 0;
            Parallel.For(0, 100000, round =>
            {
                Span<Vector3> places = stackalloc Vector3[3];
                model.Pose(new Moment(round % 8, round / 8 % 8, 0.5f), places, Span<Vector3>.Empty);
                if (Math.Abs(places[0].Y - (round % 8 + round / 8 % 8) * 0.5f) > 0.01f)
                {
                    Interlocked.Increment(ref wrong);
                }
            });

            Assert.That(wrong, Is.Zero);
        }

        // The place (1, 0, 0) with a pose of its bone.
        private static Vector3 Posed(Vector3 move, Vector3 turns)
        {
            var made = new MadeUpBones();
            made.Places[1] = new MadeUpBonePlace(1, 0, 0);
            made.Frames[0][1] = new MadeUpPose(move, turns);
            return PlaceOf(made, 1);
        }

        // Two bones, of which the first hangs on the second.
        private static MadeUpBones Chain()
        {
            var made = new MadeUpBones();
            made.Bones.Clear();
            made.Bones.Add((1, Matrix4x4.Identity));
            made.Bones.Add((-1, Matrix4x4.Identity));
            made.Frames[0] = new[] { new MadeUpPose(), new MadeUpPose(), new MadeUpPose() };
            return made;
        }

        private static MadeUpBones Waving()
        {
            var made = new MadeUpBones();
            made.Sequences.Clear();
            made.Sequences.Add(("wave_a", 10, 12));
            made.Sequences.Add(("wave_a", 1, 2));
            made.Sequences.Add(("Bow_A_", 7, 7));
            made.Sequences.Add(("wave_a", 0, 1));
            made.Frames.Clear();
            for (int frame = 0; frame < 8; frame++)
            {
                made.Frames.Add(new[] { new MadeUpPose(), new MadeUpPose(new Vector3(frame, 0, 0)) });
            }

            return made;
        }

        private static Vector3 PlaceOf(MadeUpBones made, int place) =>
            MadeUpGame.PlacesOf(new MadeUpGame().Read(made), new Moment(0))[place];

        private static void Near(Vector3 actual, Vector3 expected) =>
            Assert.That(Vector3.Distance(actual, expected), Is.LessThan(NEAR), $"{actual} and not {expected}");
    }
}

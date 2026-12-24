using System.Numerics;
using NUnit.Framework;
using Overdue.Models;

namespace Overdue.Tests
{
    /// <summary>Where a model and the spots on it are in the map.</summary>
    public sealed class StandingTests
    {
        [Test]
        public void AModelStandsAtItsPlaceMovedByTheOffset()
        {
            Standing standing = Stand(
                new Stance(new Vector3(100, 200, 300), Vector3.Zero, Vector3.One, new Vector3(0, 5, -20)));

            Near(standing.InMap(new Vector3(1, 2, 3)), new Vector3(101, 207, 283));
        }

        // Pitch, yaw and roll; what becomes of the front, X, and of the left side, Y.
        [TestCase(0, 90, 0, 0, 1, 0, -1, 0, 0)]
        [TestCase(90, 0, 0, 0, 0, -1, 0, 1, 0)]
        [TestCase(0, 0, 90, 1, 0, 0, 0, 0, -1)]
        [TestCase(90, 90, 0, 0, 0, -1, -1, 0, 0)]
        [TestCase(90, 0, 90, 0, 0, -1, -1, 0, 0)]
        [TestCase(0, 90, 90, 0, 1, 0, 0, 0, -1)]
        public void AModelIsTurned(
            float pitch, float yaw, float roll, float frontX, float frontY, float frontZ, float leftX, float leftY,
            float leftZ)
        {
            Standing standing = Stand(new Stance(Vector3.Zero, new Vector3(pitch, yaw, roll), Vector3.One));

            Near(standing.InMap(Vector3.UnitX), new Vector3(frontX, frontY, frontZ));
            Near(standing.InMap(Vector3.UnitY), new Vector3(leftX, leftY, leftZ));
        }

        [Test]
        public void ScalingKeepsTheCornerOfTheFrame()
        {
            Standing standing = Stand(new Stance(Vector3.Zero, Vector3.Zero, new Vector3(2, 1, 3)));

            Near(standing.InMap(new Vector3(10, 20, 30)), new Vector3(10, 20, 30));
            Near(standing.InMap(new Vector3(14, 21, 40)), new Vector3(18, 21, 60));
        }

        [Test]
        public void TheCornerIsKeptBeforeTheModelIsTurnedAndMoved()
        {
            Standing standing = Stand(new Stance(
                new Vector3(100, 0, 0), new Vector3(0, 90, 0), new Vector3(2, 2, 2), new Vector3(0, 0, 7)));

            Near(standing.InMap(new Vector3(10, 20, 30)), new Vector3(80, 10, 37));
        }

        [Test]
        public void AWholeModelIsScaledAboutItsOrigin()
        {
            Standing standing = Stand(new Stance(
                Vector3.Zero, Vector3.Zero, new Vector3(2, 1, 3), scalesWhole: true));

            Near(standing.InMap(new Vector3(10, 20, 30)), new Vector3(20, 20, 90));
        }

        [Test]
        public void BetweenTwoFramesTheCornerIsMixed()
        {
            Standing standing = Model().Stand(
                new Stance(Vector3.Zero, Vector3.Zero, new Vector3(2, 2, 2)), new Moment(0, 1, 0.25f));

            // A quarter of the way from (10, 20, 30) to (50, 20, 30).
            Near(standing.InMap(new Vector3(20, 20, 30)), new Vector3(20, 20, 30));
        }

        [TestCase(2, 2)]
        [TestCase(-1, -1)]
        [TestCase(0, 7)]
        public void AFrameThatIsNotThereIsTheFirstForStandingAndForSpots(int frame, int next)
        {
            IModel model = Model();
            var moment = new Moment(frame, next, 0.5f);
            Standing standing = model.Stand(new Stance(Vector3.Zero, Vector3.Zero, new Vector3(2, 2, 2)), moment);
            Spot spot = model.SpotAt(0, moment, new Standing(Vector3.One, Quaternion.Identity, Vector3.Zero));

            // The corner of the first frame stays where it is, and the first place is in it.
            Near(standing.InMap(new Vector3(10, 20, 30)), new Vector3(10, 20, 30));
            Near(spot.First, new Vector3(10, 20, 30));
        }

        [Test]
        public void AFrameThatWasNeverFilledHasItsCornerAtTheOrigin()
        {
            var blank = new MadeUpFrame("", (0, 0, 0), (1, 0, 0), (0, 1, 0))
            {
                Steps = new Vector3(float.NaN, 0, 0), Corner = new Vector3(7, 8, 9),
            };
            IModel model = new MadeUpGame().Read(
                MadeUpModel.Triangle(new MadeUpFrame("still_a_1", (0, 0, 0), (1, 0, 0), (0, 1, 0)), blank));
            var stance = new Stance(Vector3.Zero, Vector3.Zero, new Vector3(2, 2, 2));

            Near(model.Stand(stance, new Moment(1)).InMap(Vector3.One), new Vector3(2, 2, 2));
        }

        [TestCase("Hand", 1)]
        [TestCase("hand", 1)]
        [TestCase("shoulder_left", 0)]
        [TestCase("SHOULDER", 0)]
        [TestCase("#0", 0)]
        [TestCase("#2", 2)]
        public void ASpotIsFoundByItsNameOrNumber(string name, int expected)
        {
            Assert.That(Model().TryFindSpot(name, out int spot), Is.True);
            Assert.That(spot, Is.EqualTo(expected));
        }

        [TestCase("foot")]
        [TestCase("hand2")]
        [TestCase("")]
        [TestCase("#3")]
        [TestCase("#-1")]
        [TestCase("#")]
        [TestCase("#hand")]
        public void ASpotThatIsNotThereIsNotFound(string name) =>
            Assert.That(Model().TryFindSpot(name, out _), Is.False);

        [Test]
        public void ASpotIsWhereItsTriangleIs()
        {
            IModel model = Model();
            var moment = new Moment(0, 1, 0.5f);
            Standing standing = model.Stand(
                new Stance(new Vector3(0, 0, 100), new Vector3(0, 90, 0), Vector3.One), moment);
            model.TryFindSpot("hand", out int hand);
            Spot spot = model.SpotAt(hand, moment, standing);

            // The table has the places 1, 3 and 2 for it, which are (30, 23, 33), (30, 26, 36) and (30, 20, 36) then.
            Near(spot.First, new Vector3(-23, 30, 133));
            Near(spot.Second, new Vector3(-26, 30, 136));
            Near(spot.Third, new Vector3(-20, 30, 136));
            Near(spot.Middle, new Vector3(-23, 30, 135));
            Near(spot.Out, new Vector3(0, -1, 0));
        }

        // Its corner is (10, 20, 30), and (50, 20, 30) in the second frame. Its places are all right at X = the
        // corner's.
        private static IModel Model()
        {
            MadeUpModel made = MadeUpModel.Triangle(
                Frame("walk_a_1", new Vector3(10, 20, 30)), Frame("walk_a_2", new Vector3(50, 20, 30)));
            made.Triangles.Add(new[] { 1, 3, 2 });
            made.Triangles.Add(new[] { 0, 1, 3 });
            made.Spots.Add(("shoulder", 0));
            made.Spots.Add(("Hand", 1));
            return new MadeUpGame().Read(made);
        }

        private static MadeUpFrame Frame(string name, Vector3 corner) =>
            new MadeUpFrame(name, (0, 0, 0), (0, 3, 3), (0, 0, 6), (0, 6, 6)) { Corner = corner };

        private static Standing Stand(Stance stance) => Model().Stand(stance, new Moment(0));

        private static void Near(Vector3 actual, Vector3 expected) =>
            Assert.That(Vector3.Distance(actual, expected), Is.LessThan(1e-3f), $"{actual} and not {expected}");
    }
}

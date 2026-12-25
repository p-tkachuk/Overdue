using System.Linq;
using System.Numerics;
using NUnit.Framework;
using Overdue.Levels;

namespace Overdue.Tests
{
    /// <summary>Doors that he walks into.</summary>
    [TestFixture]
    internal sealed class WalkDoorTests
    {
        private static readonly Vector3 UP = new Vector3(0f, 0f, 200f);

        private readonly struct Doorway
        {
            public Doorway(params string[] words)
            {
                Street = new Street();
                Street.AddCorner("far", new Vector3(900f, 0f, 0f), "target", "home");
                Street.AddCorner("home", Vector3.Zero, "target", "far");
                Door = Street.AddBody("func_door", new Vector3(100f, -100f, 0f), new Vector3(108f, 100f, 90f), words);
                Who = Street.AddWalker("far", Vector3.Zero);
                Street.Enter();
            }

            public Street Street { get; }

            public Entity Door { get; }

            public Entity Who { get; }
        }

        [Test]
        public void HeOpensADoorAndWaitsForIt()
        {
            var way = new Doorway("sequence", "9999:9999");
            int before = way.Street.Until(() => way.Street.Movers.Used.Count > 0, 40);
            Assert.That(way.Street.Movers.Used, Is.EqualTo(new[] { (way.Door, way.Who) }));
            Assert.That(before, Is.InRange(9, 13));
            float there = way.Who.Place.X;
            Assert.That(way.Who.Walk.DoorUntil, Is.GreaterThan(way.Street.Level.Ticks));
            way.Street.Pass(4);
            way.Door.PutAt(UP, Vector3.Zero);
            way.Street.Pass(4);
            Assert.That(way.Who.Place.X, Is.EqualTo(there), "He stands for a second, open or not.");
            int more = way.Street.Until(() => way.Who.Place.X != there, 20);
            Assert.That(more + 8, Is.InRange(10, 13));
            way.Street.Pass(20);
            Assert.That(way.Who.Place.X, Is.GreaterThan(200f));
            Assert.That(way.Street.Movers.Used.Count, Is.EqualTo(1));
        }

        [Test]
        public void HeTriesAgainAsLongAsItIsShut()
        {
            var way = new Doorway("sequence", "9999:9999");
            way.Street.Pass(65);
            Assert.That(way.Street.Movers.Used.Count, Is.InRange(4, 6), "About once a second.");
            Assert.That(way.Who.Walk.Refused, Is.Zero, "He never appears behind it.");
        }

        [TestCase(Stage.Home)]
        [TestCase(Stage.Leaving)]
        [TestCase(Stage.Returning)]
        public void HeUsesItAsLongAsItIsNotOpen(Stage stage)
        {
            var way = new Doorway("sequence", "9999:9999");
            way.Door.Mover = new Motion { Stage = stage };
            way.Street.Pass(35);
            Assert.That(way.Street.Movers.Used.Count, Is.InRange(2, 3));
            Assert.That(way.Who.Walk.Refused, Is.Zero);
        }

        [Test]
        public void AnOpenDoorInHisWayIsLikeAWall()
        {
            var way = new Doorway("sequence", "9999:9999");
            way.Door.Mover = new Motion { Stage = Stage.Away };
            way.Street.Pass(18);
            Assert.That(way.Street.Movers.Used, Is.Empty, "It would only stay there longer.");
            Assert.That(way.Who.Walk.DoorUntil, Is.Zero);
            Assert.That(way.Who.Walk.Refused, Is.GreaterThan(3));
        }

        // The doorway is 98 wide, and the end of the open door sticks out 8 into it.
        [TestCase(false)]
        [TestCase(true)]
        public void AnOpenDoorThatSticksOutDoesNotKeepHimForGood(bool isFirstShut)
        {
            var street = new Street();
            var there = new Vector3(-28f, 190f, 20f);
            street.AddCorner("far", there, "target", "home", "wait", "60");
            street.AddCorner("home", Vector3.Zero, "target", "far");
            street.Build(new Vector3(-400f, 100f, 0f), new Vector3(-49f, 108f, 120f));
            street.Build(new Vector3(49f, 100f, 0f), new Vector3(400f, 108f, 120f));
            Entity door = street.AddBody("func_door", new Vector3(-139f, 102f, 0f), new Vector3(-41f, 106f, 110f),
                "sequence", "9999:9999");
            door.Mover = new Motion { Stage = isFirstShut ? Stage.Leaving : Stage.Away };
            Entity who = street.AddWalker("far", new Vector3(-28f, 0f, 0f));
            who.PutAt(who.Place, new Vector3(0f, 90f, 0f));
            street.Pass(15);
            door.Mover.Stage = Stage.Away;
            street.Pass(235);
            Assert.That(Street.Between(who.Place, there), Is.LessThan(20f), "On foot or put there.");
            Assert.That(street.Movers.Used.Count, Is.LessThanOrEqualTo(1));
        }

        [TestCase("5:10", null)]
        [TestCase("9999:9999", "7:10")]
        [TestCase(null, null)]
        public void OtherDoorsStopHim(string sequence, string forSkill)
        {
            string[] words = new[] { ("sequence", sequence), ("wsequence", forSkill) }.Where(one => one.Item2 != null)
                .SelectMany(one => new[] { one.Item1, one.Item2 }).ToArray();
            var way = new Doorway(words);
            way.Street.Pass(18);
            Assert.That(way.Street.Movers.Used, Is.Empty);
            Assert.That(way.Who.Place.X, Is.LessThan(84.1f));
            Assert.That(way.Who.Walk.Refused, Is.GreaterThan(0));
        }

        [Test]
        public void ADoorThatIsNoneInHisWayIsNotUsed()
        {
            var way = new Doorway("sequence", "9999:9999");
            way.Door.PutAt(new Vector3(0f, 130f, 0f), Vector3.Zero);
            way.Street.Pass(40);
            Assert.That(way.Street.Movers.Used, Is.Empty);
            Assert.That(way.Who.Place.X, Is.GreaterThan(250f));
        }
    }
}

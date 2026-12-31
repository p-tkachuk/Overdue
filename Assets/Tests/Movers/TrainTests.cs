using System.Linq;
using System.Numerics;
using NUnit.Framework;
using Overdue.Levels;
using static Overdue.Tests.MoverLevel;

namespace Overdue.Tests
{
    /// <summary>Trains: their way from corner to corner, and what a use does.</summary>
    public sealed class TrainTests
    {
        private const float NEAR = 0.5f;

        // From the lowest corner of the platform's box, which goes to the corner, to its place.
        private static readonly Vector3 TO_PLACE = new Vector3(51f, 51f, 11f);

        private MoverLevel level;

        [SetUp]
        public void SetUp() => level = new MoverLevel();

        [Test]
        public void ItsLowestCornerGoesFromCornerToCorner()
        {
            Entity train = AddWay("0", "0", "0");
            Entity[] corners = Corners();

            level.PassUntil(() => IsAt(train, corners[1]));
            level.PassUntil(() => IsAt(train, corners[2]), 30);
            level.PassUntil(() => IsAt(train, corners[3]), 30);
            level.PassUntil(() => IsAt(train, corners[0]), 30);
            level.PassUntil(() => IsAt(train, corners[1]), 30);
        }

        // The corners are 200 units apart, and there are four.
        [TestCase(null, 80)]
        [TestCase("50", 160)]
        public void ItGoesWithoutAPause(string speed, int ticks)
        {
            Entity train = speed == null ? AddWay("0", "0", "0") : AddWay("0", "0", "0", "speed", speed);
            Entity[] corners = Corners();
            level.PassUntil(() => IsAt(train, corners[1]));
            level.Pass(1);

            Assert.That(level.PassUntil(() => IsAt(train, corners[1])), Is.InRange(ticks - 3, ticks + 3));
        }

        [Test]
        public void ItWaitsAtACorner()
        {
            Entity train = AddWay("0", "2", "0");
            Entity[] corners = Corners();
            level.PassUntil(() => IsAt(train, corners[1]));

            AssertTook(level.PassUntil(() => !IsAt(train, corners[1])), 20);
        }

        [Test]
        public void ItTakesUpItsSpeedInTheTickInWhichItsWaitIsOver()
        {
            Entity train = AddWay("0", "2", "0");
            Entity[] corners = Corners();
            level.PassUntil(() => IsAt(train, corners[1]));

            level.Pass(20);
            Assert.That(IsAt(train, corners[1]), Is.True);

            level.Pass(1);
            AssertNear(train.Place, TO_PLACE + corners[1].Place + new Vector3(0f, 10f, 0f));
        }

        [Test]
        public void ACornerWithoutAWaitTakesItNoTick()
        {
            Entity train = AddWay("0", "0", "0");
            Entity[] corners = Corners();
            level.PassUntil(() => IsAt(train, corners[1]));

            level.Pass(1);

            AssertNear(train.Place, TO_PLACE + corners[1].Place + new Vector3(0f, 10f, 0f));
        }

        [Test]
        public void TheWaitOfTheCornerWhereItBeginsDoesNotCount()
        {
            Entity train = AddWay("20", "-1", "0");

            Assert.That(level.PassUntil(() => IsAt(train, Corners()[1])), Is.InRange(18, 23));
        }

        [Test]
        public void ACornerCanStopItUntilItIsUsed()
        {
            Entity train = AddWay("0", "-1", "0");
            Entity[] corners = Corners();
            level.Pass(100);
            Assert.That(IsAt(train, corners[1]), Is.True);
            Assert.That(train.Mover.IsOn, Is.False);
            Assert.That(train.Mover.Corner, Is.SameAs(corners[2]));

            level.Use(train);

            Assert.That(level.PassUntil(() => IsAt(train, corners[2])), Is.InRange(19, 23));
        }

        [Test]
        public void OneWithANameWaitsForAUse()
        {
            Entity train = AddWay("0", "0", "0", "targetname", "tram");
            level.Pass(50);
            Assert.That(IsAt(train, Corners()[0]), Is.True);

            level.Run.UseNamed("tram");

            Assert.That(level.PassUntil(() => IsAt(train, Corners()[1])), Is.InRange(19, 23));
        }

        [Test]
        public void OneWithANameCanBeUnderWayAtFirst()
        {
            Entity train = AddWay("0", "0", "0", "targetname", "tram", "spawnflags", "1");

            Assert.That(level.PassUntil(() => IsAt(train, Corners()[1])), Is.InRange(18, 23));
        }

        [Test]
        public void AUseOfOneThatIsUnderWayDoesNothing()
        {
            Entity train = AddWay("0", "0", "0");
            level.PassUntil(() => train.Place.X > TO_PLACE.X + 125f);

            level.Use(train);

            Assert.That(level.PassUntil(() => IsAt(train, Corners()[1])), Is.InRange(6, 9));
        }

        [Test]
        public void SomeHaltWithAUseAndGoOnWithTheNext()
        {
            Entity train = AddWay("0", "0", "0", "spawnflags", "2", "noise", "a.wav;b.wav;c.wav");
            level.PassUntil(() => train.Place.X > TO_PLACE.X + 125f);

            level.Use(train);
            level.Pass(1);
            Vector3 place = train.Place;
            level.Pass(20);
            AssertNear(train.Place, place);
            Assert.That(train.Mover.Corner, Is.SameAs(Corners()[1]));

            level.Use(train);
            Assert.That(level.PassUntil(() => IsAt(train, Corners()[1])), Is.InRange(5, 10));
        }

        [Test]
        public void ItStopsAtTheEndOfItsWay()
        {
            Entity first = level.AddCorner("one", Vector3.Zero, "target", "Two");
            Entity last = level.AddCorner("two", new Vector3(0f, 0f, 100f), "wait", "1");
            Entity train = level.AddTrain(first);

            level.Pass(100);
            Assert.That(IsAt(train, last), Is.True);

            level.Use(train);
            level.Pass(20);
            Assert.That(IsAt(train, last), Is.True);
        }

        [Test]
        public void ACornerCanHaveAnEntryForItOnce()
        {
            Entity train = AddWay("0", "-1", "-1");
            Entity[] corners = Corners();

            level.PassUntil(() => IsAt(train, corners[1]));
            level.Pass(50);
            Assert.That(level.Requests.Asked, Is.EqualTo(new[] { "entry 5:20" }));

            level.Use(train);
            level.Pass(50);
            Assert.That(level.Requests.Asked, Is.EqualTo(new[] { "entry 5:20", "entry 5:30" }));
        }

        // The box of the platform is 102 long, and that of a corner 16: they touch after 1,000 - 102 - 8 units.
        [Test]
        public void TheEntryIsForWhenItsBoxTouchesTheCorner()
        {
            Entity first = level.AddCorner("one", Vector3.Zero, "target", "two", "sequence", "5:10");
            level.AddCorner("two", new Vector3(1000f, 0f, 0f), "sequence", "5:20", "wait", "-1");
            Entity train = level.AddTrain(first);

            level.PassUntil(() => level.Requests.Asked.Count > 0);

            Assert.That(train.Place.X - TO_PLACE.X, Is.InRange(880f, 912f));
            level.Pass(100);
            Assert.That(level.Requests.Asked, Is.EqualTo(new[] { "entry 5:20" }));
        }

        [Test]
        public void WhoStandsOnItRidesAlong()
        {
            Entity train = AddWay("0", "0", "0", "targetname", "tram");
            Entity leader = level.AddLeader(TO_PLACE + new Vector3(10f, 5f, OVER), 30f);

            level.Run.UseNamed("tram");
            level.Pass(300);

            AssertNear(leader.Place - train.Place, new Vector3(10f, 5f, OVER), 0.1f);
            Assert.That(leader.Angles.Y, Is.EqualTo(30f).Within(NEARLY));
        }

        // A circle of four corners, each with an entry and the first three with a wait. The words are the train's.
        private Entity AddWay(string firstWait, string secondWait, string thirdWait, params string[] words)
        {
            Entity first = level.AddCorner(
                "one", Vector3.Zero, "target", "two", "wait", firstWait, "sequence", "5:10");
            level.AddCorner(
                "two", new Vector3(200f, 0f, 0f), "target", "three", "wait", secondWait, "sequence", "5:20");
            level.AddCorner(
                "three", new Vector3(200f, 200f, 0f), "target", "four", "wait", thirdWait, "sequence", "5:30");
            level.AddCorner("four", new Vector3(0f, 200f, 0f), "target", "one", "sequence", "5:40");
            return level.AddTrain(first, words);
        }

        private Entity[] Corners() =>
            level.Level.Entities.Where(entity => entity.Words["classname"] == "path_corner").ToArray();

        private static bool IsAt(Entity train, Entity corner) =>
            Vector3.Distance(train.Place - TO_PLACE, corner.Place) < NEAR;
    }
}

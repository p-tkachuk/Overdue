using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using NUnit.Framework;
using Overdue.Levels;

namespace Overdue.Tests
{
    /// <summary>
    /// Somebody who is sent to a place comes there, however others stand or go: questions.md, 1. On an open floor
    /// without a net, everybody 32 wide.
    /// </summary>
    public class ErrandCrowdTests
    {
        // Ten seconds of going round each other, and what may lie between.
        private const int SOON = 100;
        private const int LATE = 700;

        private static readonly Vector3 PLACE = new Vector3(0f, 0f, Street.OVER);

        [TestCase(0f, 200f, 0f)]
        [TestCase(16f, 200f, 0f)]
        [TestCase(16f, -250f, 130f)]
        public void WhoStandsAtThePlaceDoesNotKeepHimForGood(float reach, float x, float y)
        {
            var street = new Street();
            Entity first = street.AddSomebody(null, Vector3.Zero);
            Entity who = street.AddSomebody(null, new Vector3(x, y, 0f));
            street.Run.Send(who, new Errand { Place = PLACE, Reach = reach, IsExact = true, Yaw = 90f });
            Assert.That(street.Until(() => who.Walk.Finished == 1, LATE), Is.GreaterThan(SOON));
            Assert.That(who.Walk.Errand, Is.Null);
            Assert.That(Street.Between(who.Place, PLACE), Is.LessThan(0.01f));
            Assert.That(who.Place.Z, Is.EqualTo(Street.OVER).Within(0.1f));
            Assert.That(Street.Apart(who.Angles.Y, 90f), Is.LessThan(0.01f));
            Assert.That(Street.Between(first.Place, Vector3.Zero), Is.LessThan(0.01f));
        }

        [TestCase(0f)]
        [TestCase(32f)]
        public void TwoWhoGoBesideEachOtherBothGetThere(float reach)
        {
            var street = new Street();
            Entity[] both =
            {
                street.AddSomebody(null, new Vector3(88.9f, 94.4f, 0f), 6f),
                street.AddSomebody(null, new Vector3(124.4f, 132.2f, 0f), 6f),
            };
            foreach (Entity one in both)
            {
                street.Run.Send(one, new Errand { Place = PLACE, Reach = reach });
            }

            street.Until(() => both.All(one => one.Walk.Finished == 1), LATE);
            Assert.That(both.Select(one => Street.Between(one.Place, PLACE)), Is.All.LessThan(33f));
        }

        [Test]
        public void TheTenSecondsBeginAgainWhenHeComesNearer()
        {
            // The one who stands there is wide at first, and 32 wide after seven seconds.
            var street = new Street();
            Entity first = street.AddSomebody(null, Vector3.Zero);
            first.Lowest = new Vector3(-80f, -80f, first.Lowest.Z);
            first.Highest = new Vector3(80f, 80f, first.Highest.Z);
            Entity who = street.AddSomebody(null, new Vector3(110f, 0f, 0f));
            street.Run.Send(who, new Errand { Place = PLACE, Reach = 0f });
            street.Pass(70);
            Assert.That(who.Walk.Errand, Is.Not.Null);

            first.Lowest = new Vector3(-16f, -16f, first.Lowest.Z);
            first.Highest = new Vector3(16f, 16f, first.Highest.Z);
            street.Pass(80);
            Assert.That(who.Walk.Errand, Is.Not.Null);
            street.Until(() => who.Walk.Finished == 1, LATE);
            Assert.That(Street.Between(who.Place, PLACE), Is.LessThan(0.01f));
        }

        [Test]
        public void ALongWayRoundAWallIsNoReasonToPutHimThere()
        {
            // The wall has nobody near it, and he is on his way round it for longer than ten seconds.
            var street = new Street();
            street.Build(new Vector3(90f, -1000f, 0f), new Vector3(110f, 1000f, 100f));
            Entity who = street.AddSomebody(null, new Vector3(200f, 60f, 0f), 6f);
            street.Run.Send(who, new Errand { Place = PLACE, Reach = 16f });
            List<Vector3> places = street.Watch(who, 150);
            Assert.That(places.Zip(places.Skip(1), Street.Between).Max(), Is.LessThan(6.1f));
        }
    }
}

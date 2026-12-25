using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using NUnit.Framework;
using Overdue.Holding;
using Overdue.Levels;

namespace Overdue.Tests
{
    public class FollowTests
    {
        [Test]
        public void HeIsAtOnceBehindTheLeader()
        {
            (Street street, Entity leader) = Led();
            Entity who = street.AddSomebody(null, new Vector3(500f, 500f, 0f), nature: Nature.Member);
            who.PutAt(who.Place, new Vector3(0f, 33f, 0f));
            street.Run.Follow(who, leader, 96f);
            Assert.That(who.Walk.Follows, Is.SameAs(leader));
            Assert.That(who.Walk.Distance, Is.EqualTo(96f));
            Assert.That(who.Driver, Is.EqualTo(Driver.Walk));
            street.Pass();
            Assert.That(Vector3.Distance(who.Place, new Vector3(-96f, 0f, Street.OVER)), Is.LessThan(0.6f));
            Assert.That(who.Angles.Y, Is.EqualTo(33f));
            Assert.That(who.PlaceBefore, Is.EqualTo(new Vector3(500f, 500f, Street.OVER)));
        }

        [Test]
        public void HeGoesOnTheWayThatTheLeaderWent()
        {
            (Street street, Entity leader) = Led();
            Entity who = Follower(street, leader, 96f);
            street.Lead(new Vector3(240f, 0f, 0f));
            Assert.That(who.Place.X, Is.EqualTo(144f).Within(3f));
            var places = new List<Vector3>();
            for (int step = 1; step <= 10; step++)
            {
                street.Lead(new Vector3(240f, step * 24f, 0f));
                places.Add(who.Place);
            }

            Assert.That(who.Place.X, Is.EqualTo(240f).Within(1f));
            Assert.That(who.Place.Y, Is.EqualTo(144f).Within(3f));
            Assert.That(Street.Apart(who.Angles.Y, 90f), Is.LessThan(2f));
            Assert.That(places.All(place => place.Y < 6f || place.X > 234f), Is.True);
        }

        [Test]
        public void HeStandsWhileTheLeaderStands()
        {
            (Street street, Entity leader) = Led();
            Entity who = Follower(street, leader, 96f);
            street.Lead(new Vector3(120f, 0f, 0f));
            Vector3 place = who.Place;
            who.MoveTo(place, new Vector3(0f, 40f, 0f));
            who.Animation.Ask(new Act("talk_a", ActKind.Loop));

            // Somebody has put the leader farther on, so that the follower is not where he belongs.
            leader.PutAt(leader.Place + new Vector3(48f, 0f, 0f), Vector3.Zero);
            street.Pass(10);
            Assert.That(who.Place, Is.EqualTo(place));
            Assert.That(who.Angles.Y, Is.EqualTo(40f));
            Assert.That(who.Velocity, Is.EqualTo(Vector3.Zero));
            Assert.That(who.Animation.Asked.Count, Is.EqualTo(1), "He goes on playing it.");
        }

        [Test]
        public void TheSecondIsTwiceAsFarBehind()
        {
            (Street street, Entity leader) = Led();
            Entity one = Follower(street, leader, 96f);
            Entity other = Follower(street, leader, 192f);
            Assert.That(other.Place.X, Is.EqualTo(-192f).Within(1f));
            street.Lead(new Vector3(480f, 0f, 0f));
            Assert.That(one.Place.X, Is.EqualTo(384f).Within(3f));
            Assert.That(other.Place.X, Is.EqualTo(288f).Within(3f));
        }

        [Test]
        public void HeCatchesUpOnlyALittleFasterAndThroughEverything()
        {
            (Street street, Entity leader) = Led();
            Entity who = Follower(street, leader, 96f);
            street.AddSomebody(null, new Vector3(-250f, 0f, 0f));
            who.PutAt(new Vector3(-400f, 0f, Street.OVER), Vector3.Zero);
            for (int step = 1; step <= 5; step++)
            {
                float before = who.Place.X;
                street.Lead(new Vector3(step * 20f, 0f, 0f), 20f);
                Assert.That(who.Place.X - before, Is.EqualTo(22f).Within(0.1f));
                Assert.That(who.Velocity.X, Is.EqualTo(220f).Within(1f));
            }

            street.Lead(new Vector3(4000f, 0f, 0f), 20f);
            Assert.That(who.Place.X, Is.EqualTo(3904f).Within(3f));
        }

        [Test]
        public void HeIsInNobodysWay()
        {
            (Street street, Entity leader) = Led();
            Entity who = Follower(street, leader, 96f);
            Assert.That(who.Stops, Is.EqualTo(Stops.Nothing));
            street.Run.Send(who, new Errand { Place = new Vector3(-96f, 200f, 0f), Reach = 32f });
            street.Pass();
            Assert.That(who.Stops, Is.EqualTo(Stops.Nothing), "on an errand");
            street.Run.Follow(who, null, 0f);
            Assert.That(who.Stops, Is.EqualTo(Stops.Box), "he follows nobody any more");
            street.Run.Follow(who, leader, 96f);
            street.Run.Stop(who);
            Assert.That(who.Stops, Is.EqualTo(Stops.Box), "he does nothing any more");

            street.Run.Follow(who, leader, 96f);
            street.Pass();
            street.Run.Follow(leader, who, 96f);
            Assert.That(leader.Stops, Is.EqualTo(Stops.Nothing), "they change places");
            Assert.That(who.Stops, Is.EqualTo(Stops.Box));
        }

        [Test]
        public void ATrailIsLaidThoughHeStandsWhereTheLeaderStands()
        {
            (Street street, Entity leader) = Led();
            Entity who = street.AddSomebody(null, new Vector3(4f, 0f, 0f), nature: Nature.Member);
            street.Run.Follow(who, leader, 96f);
            street.Pass();
            Assert.That(who.Place.X, Is.EqualTo(-96f).Within(1f));
        }

        [Test]
        public void HeightsAreOnTheWayToo()
        {
            (Street street, Entity leader) = Led();
            Entity who = Follower(street, leader, 96f);
            street.Lead(new Vector3(100f, 0f, 0f));
            street.Lead(new Vector3(200f, 0f, 100f));
            street.Lead(new Vector3(264f, 0f, 100f));
            Assert.That(who.Place.Z, Is.InRange(55f, 85f));
        }

        [Test]
        public void HeLeavesOffWhatHeWasPlayingAsHeGoes()
        {
            (Street street, Entity leader) = Led();
            Entity who = Follower(street, leader, 96f);
            who.Animation.Ask(new Act("talk_a", ActKind.Loop));
            street.Pass(3);
            Assert.That(who.Animation.Asked.Count, Is.EqualTo(1));
            street.Lead(new Vector3(48f, 0f, 0f));
            Assert.That(who.Animation.Asked, Is.Empty);
        }

        [Test]
        public void ATrailIsLaidWhereThereIsRoom()
        {
            var street = new Street();

            // A wall 100 units behind him, so that the trail has to turn.
            street.Build(new Vector3(-120f, -900f, -10f), new Vector3(-100f, 900f, 200f));
            Entity leader = street.AddLeader(Vector3.Zero);
            Entity who = Follower(street, leader, 192f);
            Assert.That(who.Place.X, Is.GreaterThan(-84.1f));
            Assert.That(Street.Between(who.Place, leader.Place), Is.GreaterThan(90f));
        }

        [Test]
        public void ItGoesDownWithTheGround()
        {
            var street = new Street(false);
            street.Build(new Vector3(-60f, -500f, -10f), new Vector3(500f, 500f, 0f));
            street.Build(new Vector3(-500f, -500f, -20f), new Vector3(-60f, 500f, -12f));
            Entity leader = street.AddLeader(Vector3.Zero);
            Entity who = Follower(street, leader, 160f);
            Assert.That(who.Place.X, Is.EqualTo(-160f).Within(6f));
            Assert.That(who.Place.Z, Is.EqualTo(-12f + Street.OVER).Within(0.5f));
        }

        [TestCase(true, Driver.Nobody, false)]
        [TestCase(false, Driver.Scene, false)]
        [TestCase(false, Driver.Battle, false)]
        [TestCase(false, Driver.Nobody, true)]
        public void HeStandsWhileSomebodyHasOneOfThem(bool isKept, Driver driver, bool isBattle)
        {
            (Street street, Entity leader) = Led();
            Entity who = Follower(street, leader, 96f);
            Vector3 place = who.Place;
            who.Walk.IsKept = isKept;
            leader.Take(driver);
            if (isBattle)
            {
                street.Holds.Take(Holder.Battle, Things.Leader);
            }

            street.Lead(new Vector3(240f, 0f, 0f));
            Assert.That(who.Place, Is.EqualTo(place));
            who.Walk.IsKept = false;
            leader.LetGo(driver);
            street.Holds.Clear();
            street.Lead(new Vector3(264f, 0f, 0f));
            Assert.That(who.Place.X, Is.GreaterThan(place.X + 10f));
        }

        [Test]
        public void AnErrandComesFirstAndThenHeFollowsAgain()
        {
            (Street street, Entity leader) = Led();
            Entity who = Follower(street, leader, 96f);
            street.Run.Send(who, new Errand { Place = new Vector3(-96f, 200f, 0f), Reach = 32f, Yaw = 90f });
            street.Pass(3);
            street.Lead(new Vector3(48f, 0f, 0f));
            Assert.That(who.Walk.Errand, Is.Not.Null);
            street.Until(() => who.Walk.Errand == null);
            Assert.That(who.Place.Y, Is.GreaterThan(160f));
            Assert.That(who.Driver, Is.EqualTo(Driver.Walk));
            street.Lead(new Vector3(4000f, 0f, 0f));
            Assert.That(who.Place.X, Is.EqualTo(3904f).Within(3f));
        }

        [Test]
        public void TwoChangePlacesOnTheSameTrail()
        {
            (Street street, Entity leader) = Led();
            Entity second = Follower(street, leader, 96f);
            Entity third = Follower(street, leader, 192f);
            street.Lead(new Vector3(400f, 0f, 0f));
            street.Lead(new Vector3(400f, 48f, 0f));

            // The second takes the lead where the first stands, who goes behind.
            Vector3 front = leader.Place;
            street.Run.Follow(leader, second, 96f);
            street.Run.Follow(third, second, 192f);
            leader.LetGo(Driver.Keys);
            street.Level.Leader = second;
            second.Take(Driver.Keys);
            second.PutAt(front, new Vector3(0f, 180f, 0f));
            Assert.That(second.Walk.Follows, Is.Null);
            Assert.That(second.Driver, Is.EqualTo(Driver.Keys));
            street.Pass();
            Assert.That(leader.Place.X, Is.EqualTo(352f).Within(4f));
            Assert.That(leader.Place.Y, Is.EqualTo(0f).Within(4f));
            Assert.That(third.Place.X, Is.EqualTo(256f).Within(4f));
        }

        [Test]
        public void HeCanBeToldToStopAndIsLetGo()
        {
            (Street street, Entity leader) = Led();
            Entity who = Follower(street, leader, 96f);
            street.Run.Follow(who, null, 0f);
            Assert.That(who.Walk.Follows, Is.Null);
            Assert.That(who.Driver, Is.EqualTo(Driver.Nobody));
            Vector3 place = who.Place;
            street.Lead(new Vector3(240f, 0f, 0f));
            Assert.That(who.Place, Is.EqualTo(place));

            // Nobody followed any more, so there is a new trail.
            leader.PutAt(leader.Place, new Vector3(0f, 90f, 0f));
            street.Run.Follow(who, leader, 96f);
            street.Pass();
            Assert.That(who.Place.X, Is.EqualTo(240f).Within(1f));
            Assert.That(who.Place.Y, Is.EqualTo(-96f).Within(1f));
        }

        [Test]
        public void WhenTheOtherIsGoneHeStands()
        {
            var street = new Street();
            Entity other = street.AddSomebody(null, Vector3.Zero);
            Entity who = street.AddSomebody(null, new Vector3(300f, 0f, 0f));
            street.Run.Follow(who, other, 80f);
            street.Pass(3);
            street.Level.Remove(other);
            Assert.DoesNotThrow(() => street.Pass(3));
            Assert.That(who.Walk.Follows, Is.Null);
            Assert.That(who.Driver, Is.EqualTo(Driver.Nobody));
            Assert.That(who.Stops, Is.EqualTo(Stops.Box));
        }

        [Test]
        public void AlsoWhoWalksByHimselfIsFollowed()
        {
            var street = new Street();
            street.AddRound(new Vector3(400f, 0f, 20f), new Vector3(400f, 400f, 20f));
            Entity other = street.AddWalker("c0", Vector3.Zero);
            Entity who = street.AddSomebody(null, new Vector3(0f, 300f, 0f));
            street.Run.Follow(who, other, 80f);
            street.Pass(45);
            Assert.That(other.Place.X, Is.GreaterThan(300f));
            Assert.That(Street.Between(who.Place, other.Place), Is.InRange(74f, 82f));
            Assert.That(who.Place.Y, Is.EqualTo(0f).Within(1f));
        }

        [Test]
        public void HeIsNeverFartherBackThanTheTrailIsLong()
        {
            (Street street, Entity leader) = Led();
            Entity who = Follower(street, leader, 5000f);
            Assert.That(who.Place.X, Is.LessThan(-440f));
            Assert.That(who.Place.Y, Is.EqualTo(0f).Within(1f));
        }

        private static (Street Street, Entity Leader) Led()
        {
            var street = new Street();
            return (street, street.AddLeader(Vector3.Zero));
        }

        private static Entity Follower(Street street, Entity leader, float distance)
        {
            Entity who = street.AddSomebody(null, new Vector3(0f, 700f + distance, 0f), nature: Nature.Member);
            street.Run.Follow(who, leader, distance);
            street.Pass();
            return who;
        }
    }
}

using System.Numerics;
using NUnit.Framework;
using Overdue.Levels;

namespace Overdue.Tests
{
    public class ErrandStandTests
    {
        [Test]
        public void HeTurnsAndIsLetGoWhenTheTimeIsOver()
        {
            var street = new Street();
            Entity who = street.AddSomebody(null, Vector3.Zero);
            street.Run.Stand(who, 2f, -100f);
            Assert.That(who.Driver, Is.EqualTo(Driver.Walk));
            street.Pass(2);
            Assert.That(Street.Apart(who.Angles.Y, 0f), Is.InRange(24.9f, 50.1f));
            Assert.That(Street.Apart(who.Angles.Y, -100f), Is.InRange(49.9f, 75.1f));
            who.Animation.Ask(new Act("talk_a", ActKind.Loop));
            int more = street.Until(() => who.Driver == Driver.Nobody);
            Assert.That(more + 2, Is.InRange(19, 22));
            Assert.That(Street.Apart(who.Angles.Y, -100f), Is.LessThan(0.01f));
            Assert.That(who.Walk.Finished, Is.EqualTo(1));
            Assert.That(who.Walk.StandsUntil, Is.EqualTo(0));
            Assert.That(who.Animation.Asked, Is.Empty);
        }

        [Test]
        public void HeStaysAsHeIsWithoutAYaw()
        {
            var street = new Street();
            Entity who = street.AddSomebody(null, Vector3.Zero);
            who.PutAt(who.Place, new Vector3(0f, 77f, 0f));
            street.Run.Stand(who, 1f);
            street.Until(() => who.Driver == Driver.Nobody);
            Assert.That(who.Angles.Y, Is.EqualTo(77f));
            Assert.That(who.Place, Is.EqualTo(new Vector3(0f, 0f, Street.OVER)));
        }

        [Test]
        public void BelowNothingItIsFiveSecondsAndTheEndOfHisPath()
        {
            var street = new Street();
            street.AddRound(new Vector3(300f, 0f, 20f), new Vector3(300f, 300f, 20f));
            Entity who = street.AddWalker("c0", Vector3.Zero);
            street.Pass(5);
            Vector3 place = who.Place;
            street.Run.Stand(who, -1f, 90f);
            Assert.That(who.Walk.Corner, Is.Null);
            int ticks = street.Until(() => who.Driver == Driver.Nobody);
            Assert.That(ticks, Is.InRange(48, 53));
            Assert.That(who.Place, Is.EqualTo(place));
            Assert.That(who.Walk.Finished, Is.EqualTo(1));
        }

        [Test]
        public void WhoHasAPathGoesOnAfterwards()
        {
            var street = new Street();
            street.AddRound(new Vector3(300f, 0f, 20f), new Vector3(300f, 300f, 20f));
            Entity who = street.AddWalker("c0", Vector3.Zero);
            street.Pass(5);
            float before = who.Place.X;
            street.Run.Stand(who, 1f, 180f);
            street.Pass(9);
            Assert.That(who.Place.X, Is.EqualTo(before));
            street.Pass(12);
            Assert.That(who.Place.X, Is.GreaterThan(before + 40f));
        }

        [Test]
        public void ItHoldsUpAnErrandAndDoesNotEndIt()
        {
            var street = new Street();
            Entity who = street.AddSomebody(null, Vector3.Zero);
            street.Run.Send(who, new Errand { Place = new Vector3(200f, 0f, 0f), Reach = 32f, Yaw = 0f });
            street.Pass(5);
            float before = who.Place.X;
            street.Run.Stand(who, -1f, 90f);
            street.Pass(20);
            Assert.That(who.Place.X, Is.EqualTo(before));
            Assert.That(who.Velocity, Is.EqualTo(Vector3.Zero));
            Assert.That(Street.Apart(who.Angles.Y, 90f), Is.LessThan(0.01f));
            street.Until(() => who.Walk.Errand == null);
            Assert.That(who.Place.X, Is.GreaterThan(150f));
            Assert.That(who.Walk.Finished, Is.EqualTo(2));
        }

        [Test]
        public void ANewWaitTakesThePlaceOfTheOld()
        {
            var street = new Street();
            Entity who = street.AddSomebody(null, Vector3.Zero);
            street.Run.Stand(who, 30f, 90f);
            street.Pass(10);
            street.Run.Stand(who, 1f, 0f);
            Assert.That(street.Until(() => who.Driver == Driver.Nobody), Is.InRange(9, 12));
            Assert.That(Street.Apart(who.Angles.Y, 0f), Is.LessThan(0.01f));
            Assert.That(who.Walk.Finished, Is.EqualTo(1));
        }

        [Test]
        public void ForNoTimeItIsOverInTheNextTick()
        {
            var street = new Street();
            Entity who = street.AddSomebody(null, Vector3.Zero);
            street.Run.Stand(who, 0f, 90f);
            Assert.That(street.Until(() => who.Walk.Finished == 1), Is.InRange(1, 2));
        }

        [Test]
        public void StoppingEndsEverything()
        {
            var street = new Street();
            street.AddRound(new Vector3(300f, 0f, 20f), new Vector3(300f, 300f, 20f));
            Entity leader = street.AddLeader(new Vector3(0f, 500f, 0f));
            Entity who = street.AddWalker("c0", Vector3.Zero);
            street.Pass(3);
            street.Run.Follow(who, leader, 96f);
            street.Run.Send(who, new Errand { Place = new Vector3(200f, 0f, 0f), Reach = 32f });
            street.Run.Stand(who, 1f, 90f);
            street.Pass(2);
            Vector3 place = who.Place;
            street.Run.Stop(who);
            Assert.That(who.Driver, Is.EqualTo(Driver.Nobody));
            Assert.That(who.Velocity, Is.EqualTo(Vector3.Zero));
            Assert.That(who.Walk.Corner, Is.Null);
            Assert.That(who.Walk.Errand, Is.Null);
            Assert.That(who.Walk.Follows, Is.Null);
            Assert.That(who.Walk.StandsUntil, Is.EqualTo(0));
            Assert.That(who.Walk.Finished, Is.EqualTo(0));
            street.Run.Send(who, new Errand { Place = place, Reach = 32f });
            street.Until(() => who.Driver == Driver.Nobody, 5);
            Assert.That(who.Place, Is.EqualTo(place));
        }

        [Test]
        public void WhoHasNothingToDoCanBeStopped()
        {
            var street = new Street();
            Entity who = street.AddSomebody(null, Vector3.Zero);
            Assert.DoesNotThrow(() => street.Run.Stop(who));
            Assert.That(who.Driver, Is.EqualTo(Driver.Nobody));
        }

        [TestCase(170f, -170f, 1)]
        [TestCase(0f, 60f, 3)]
        [TestCase(0f, -90f, 4)]
        [TestCase(350f, 30f, 2)]
        [TestCase(20f, 20f, 1)]
        public void AnyoneIsTurnedTheShorterWay(float from, float to, int times)
        {
            var street = new Street();
            Entity who = street.AddSomebody(null, Vector3.Zero);
            who.PutAt(who.Place, new Vector3(5f, from, 0f));
            who.Take(Driver.Talk);
            float before = from;
            for (int time = 1; time <= times; time++)
            {
                street.Level.Ticks++;
                Assert.That(street.Run.Turn(who, to), Is.EqualTo(time == times));
                Assert.That(Street.Apart(who.Angles.Y, before), Is.LessThan(25.01f));
                before = who.Angles.Y;
            }

            Assert.That(Street.Apart(who.Angles.Y, to), Is.LessThan(0.01f));
            Assert.That(who.Angles.X, Is.EqualTo(5f));
            Assert.That(who.Walk, Is.Null);
            Assert.That(who.Driver, Is.EqualTo(Driver.Talk));
        }
    }
}

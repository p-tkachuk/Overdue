using System.Collections.Generic;
using System.Numerics;
using NUnit.Framework;
using Overdue.Levels;

namespace Overdue.Tests
{
    /// <summary>What goes on after a second Enter, as after a save, and what is broken.</summary>
    public class SentRecordTests
    {
        [TestCase(1)]
        [TestCase(12)]
        [TestCase(25)]
        [TestCase(28)]
        public void AnErrandGoesOn(int ticks)
        {
            var street = new Street();
            Entity who = street.AddSomebody(null, Vector3.Zero);
            street.Run.Send(who, To(new Vector3(200f, 0f, 0f), 170f));
            street.Pass(ticks);
            who.LetGo(Driver.Walk);
            street.Enter();
            Assert.That(who.Driver, Is.EqualTo(Driver.Walk));
            int more = street.Until(() => who.Walk.Errand == null);
            Assert.That(ticks + more, Is.InRange(26, 38));
            Assert.That(who.Place.X, Is.EqualTo(200f).Within(0.01f));
            Assert.That(Street.Apart(who.Angles.Y, 170f), Is.LessThan(0.01f));
        }

        [Test]
        public void AWayIsLookedForAnew()
        {
            var street = new Street();
            street.AddNet(new Vector3(0f, 0f, 32f), new Vector3(-128f, -352f, -32f), new Vector3(480f, 352f, 32f));
            street.Build(new Vector3(160f, -500f, -10f), new Vector3(176f, 96f, 200f));
            street.Build(new Vector3(160f, 128f, -10f), new Vector3(176f, 500f, 200f));
            Entity who = street.AddSomebody(null, new Vector3(16f, 16f, 0f));
            street.Run.Send(who, To(new Vector3(304f, 16f, 0f), 0f));
            street.Pass(8);
            Assert.That(who.Walk.IsOnWay, Is.True);
            street.Enter();
            street.Pass();
            Assert.That(who.Walk.IsOnWay, Is.True);
            Assert.That(street.Until(() => who.Walk.Errand == null), Is.LessThan(60));
            Assert.That(who.Place.X, Is.EqualTo(304f).Within(0.01f));
        }

        [Test]
        public void WhoFollowsIsPutOnANewTrail()
        {
            var street = new Street();
            Entity leader = street.AddLeader(Vector3.Zero);
            Entity who = street.AddSomebody(null, new Vector3(0f, 300f, 0f), nature: Nature.Member);
            who.Walk = new WalkState { Follows = leader, Distance = 96f };
            street.Enter();
            Assert.That(who.Driver, Is.EqualTo(Driver.Walk));
            street.Pass();
            Assert.That(who.Place.X, Is.EqualTo(-96f).Within(0.6f));
            street.Lead(new Vector3(240f, 0f, 0f));
            Assert.That(who.Place.X, Is.EqualTo(144f).Within(3f));
        }

        [Test]
        public void SomebodyGoneAfterIsGoneAfterStill()
        {
            var street = new Street();
            Entity who = street.AddSomebody(null, Vector3.Zero);
            Entity other = street.AddSomebody(null, new Vector3(300f, 0f, 0f));
            street.Run.Send(who, new Errand { After = other });
            street.Pass(5);
            street.Enter();
            street.Until(() => who.Walk.Errand == null);
            Assert.That(Street.Between(who.Place, other.Place), Is.InRange(31.9f, 57f));
            Assert.That(who.Walk.Finished, Is.EqualTo(1));
        }

        [TestCase("gridsize", "-5")]
        [TestCase("gridsize", "x")]
        [TestCase("mins", "")]
        [TestCase("mins", "nothing here")]
        [TestCase("maxs", "-9000 0 0")]
        [TestCase("origin", "")]
        public void ABrokenNetDoesNotStopTheGame(string key, string value)
        {
            var street = new Street();
            string[] words = { key, value };

            // The last of two values with one key counts.
            Entity net = street.AddNet(
                Vector3.Zero, new Vector3(-128f, -128f, -32f), new Vector3(128f, 128f, 32f));
            ((IDictionary<string, string>)net.Words)[words[0]] = words[1];
            Entity who = street.AddSomebody(null, Vector3.Zero);
            street.Run.Send(who, To(new Vector3(100f, 0f, 0f), 0f));
            Assert.DoesNotThrow(() => street.Pass(60));
        }

        [Test]
        public void WhatCannotBeDoneNeverThrows()
        {
            var street = new Street();
            street.Build(new Vector3(300f, -50f, -10f), new Vector3(400f, 50f, 200f));
            Entity leader = street.AddLeader(new Vector3(0f, 400f, 0f));
            street.HaveLeader();
            Entity one = street.AddSomebody(null, Vector3.Zero);
            Entity other = street.AddSomebody(null, new Vector3(0f, 100f, 0f));
            Entity third = street.AddSomebody(null, new Vector3(0f, 200f, 0f));
            Vector3[] places = { one.Place, new Vector3(350f, 0f, 50f), new Vector3(90000f, 0f, 0f) };
            Assert.DoesNotThrow(() =>
            {
                foreach (Vector3 place in places)
                {
                    street.Run.Send(one, To(place, 90f));
                    street.Run.Send(leader, To(place, 90f));
                    street.Pass(20);
                }

                street.Run.Send(one, new Errand { After = other });
                street.Run.Send(other, new Errand { After = one });
                street.Pass(40);
                street.Run.Follow(one, other, 96f);
                street.Run.Follow(other, third, 96f);
                street.Run.Follow(third, one, 96f);
                street.Run.Follow(leader, leader, 96f);
                street.Pass(40);
            });
        }

        private static Errand To(Vector3 place, float yaw) =>
            new Errand { Place = place, Reach = 32f, IsExact = true, Yaw = yaw };
    }
}

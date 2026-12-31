using System.Collections.Generic;
using System.Numerics;
using NUnit.Framework;
using Overdue.Levels;

namespace Overdue.Tests
{
    public class ErrandAlongTests
    {
        [Test]
        public void HeGoesToTheCornerAndOnFromThere()
        {
            var street = new Street();
            Entity first = street.AddCorner(
                "Gate1", new Vector3(200f, 0f, 20f), "target", "gate2", "touchconsole", "fog 1");
            Entity second = street.AddCorner("gate2", new Vector3(200f, 200f, 20f), "target", "gate1");
            Entity who = street.AddSomebody(null, Vector3.Zero);
            Assert.That(street.Run.SendAlong(who, "gate1"), Is.True);
            Assert.That(who.Walk.Corner, Is.SameAs(first));
            Assert.That(who.Driver, Is.EqualTo(Driver.Walk));

            street.Until(() => who.Walk.Finished == 1);
            Assert.That(Street.Between(who.Place, first.Place), Is.InRange(20f, 33f));
            street.Until(() => who.Walk.Corner == second, 5);
            Assert.That(street.Requests.Asked, Is.EqualTo(new[] { "line fog 1" }));
            street.Until(() => who.Walk.Corner == first);
            Assert.That(Street.Between(who.Place, second.Place), Is.LessThan(42f));
            Assert.That(who.Walk.Finished, Is.EqualTo(1));
            Assert.That(who.Walk.Errand, Is.Null);
        }

        [Test]
        public void WithoutSuchACornerNothingHappens()
        {
            var street = new Street();
            street.AddCorner("gate1", new Vector3(200f, 0f, 20f));
            Entity who = street.AddSomebody(null, Vector3.Zero);
            Entity walker = street.AddWalker("gate1", new Vector3(0f, 100f, 0f));
            Assert.That(street.Run.SendAlong(who, "gate3"), Is.False);
            Assert.That(street.Run.SendAlong(walker, "gate3"), Is.False);
            Assert.That(who.Walk, Is.Null);
            Assert.That(who.Driver, Is.EqualTo(Driver.Nobody));
            Assert.That(walker.Walk.Corner, Is.Not.Null);
            Assert.That(walker.Walk.Errand, Is.Null);
        }

        [Test]
        public void HeStaysAtTheEndForGood()
        {
            var street = new Street();
            street.AddCorner("gate1", new Vector3(200f, 0f, 20f), "wait", "-1", "angle", "90");
            Entity who = street.AddSomebody(null, Vector3.Zero);
            street.Run.SendAlong(who, "gate1");
            street.Until(() => who.Driver == Driver.Nobody);
            Assert.That(who.Walk.Corner, Is.Null);
            Assert.That(who.Walk.Finished, Is.EqualTo(2));
            Assert.That(Street.Apart(who.Angles.Y, 90f), Is.LessThan(0.1f));
            Assert.That(Street.Between(who.Place, new Vector3(200f, 0f, 0f)), Is.LessThan(33f));
        }

        [Test]
        public void WhoWasKeptIsFreeAndLeavesHisOwnPath()
        {
            var street = new Street();
            street.AddRound(new Vector3(300f, 0f, 20f), new Vector3(300f, 300f, 20f));
            Entity other = street.AddCorner("side", new Vector3(0f, 200f, 20f), "target", "side2");
            Entity second = street.AddCorner("side2", new Vector3(-200f, 200f, 20f), "target", "side");
            Entity who = street.AddWalker("c0", Vector3.Zero);
            street.Pass(3);
            who.Walk.IsKept = true;
            street.Run.SendAlong(who, "side");
            Assert.That(who.Walk.IsKept, Is.False);
            Assert.That(who.Walk.Corner, Is.SameAs(other));
            street.Until(() => who.Walk.Corner == second);
            Assert.That(Street.Between(who.Place, other.Place), Is.LessThan(42f));
        }

        [Test]
        public void AWaitComesFirst()
        {
            var street = new Street();
            street.AddCorner("gate1", new Vector3(200f, 0f, 20f));
            Entity who = street.AddSomebody(null, Vector3.Zero);
            street.Run.Stand(who, 1f);
            street.Run.SendAlong(who, "gate1");
            street.Pass(8);
            Assert.That(who.Place.X, Is.EqualTo(0f).Within(0.01f));
            street.Pass(10);
            Assert.That(who.Place.X, Is.GreaterThan(30f));
        }

        [Test]
        public void WhatHeWasPlayingIsOver()
        {
            var street = new Street();
            street.AddCorner("gate1", new Vector3(200f, 0f, 20f));
            Entity who = street.AddSomebody(null, Vector3.Zero);
            who.Animation.Ask(new Act("talk_a", ActKind.Loop));
            street.Run.SendAlong(who, "gate1");
            var plays = new List<Act>(who.Animation.Asked);
            Assert.That(plays, Is.Empty);
        }

        [Test]
        public void ACornerCanBeMadeWhileTheLevelRuns()
        {
            var street = new Street();
            Entity who = street.AddSomebody(null, Vector3.Zero);
            street.Pass(3);
            Entity first = street.AddCorner("new1", new Vector3(200f, 0f, 20f), "target", "new2");
            Entity second = street.AddCorner("new2", new Vector3(200f, 200f, 20f), "target", "new1");
            Assert.That(street.Run.SendAlong(who, "new1"), Is.True);
            Assert.That(who.Walk.Corner, Is.SameAs(first));
            street.Until(() => who.Walk.Corner == second);
            street.Until(() => who.Walk.Corner == first);
        }

        [Test]
        public void TheLeaderCanBeSentAlongToo()
        {
            var street = new Street();
            street.AddRound(new Vector3(200f, 0f, 20f), new Vector3(200f, 200f, 20f));
            Entity leader = street.AddLeader(Vector3.Zero);
            street.HaveLeader();
            street.Run.SendAlong(leader, "c0");
            street.Until(() => leader.Walk.Finished == 1);
            street.Pass(10);
            Assert.That(leader.Place.Y, Is.GreaterThan(40f));
            street.Run.Stop(leader);
            Assert.That(leader.Driver, Is.EqualTo(Driver.Keys));
        }
    }
}

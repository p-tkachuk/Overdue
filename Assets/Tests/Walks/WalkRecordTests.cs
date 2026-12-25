using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using NUnit.Framework;
using Overdue.Levels;

namespace Overdue.Tests
{
    /// <summary>What he goes on with when a level is taken up again, as after a save.</summary>
    [TestFixture]
    internal sealed class WalkRecordTests
    {
        private static Street Made(out Entity who, bool hasDoor = false)
        {
            var street = new Street();
            street.AddCorner("c0", new Vector3(100f, 0f, 0f), "target", "*c1", "wait", "2", "angle", "200");
            street.AddCorner("*c1", new Vector3(500f, 0f, 0f), "target", "c2");
            street.AddCorner("c2", new Vector3(500f, 300f, 0f), "target", "c0");
            street.AddSomebody(null, new Vector3(300f, 0f, 0f));
            if (hasDoor)
            {
                street.AddBody("func_door", new Vector3(400f, -200f, 0f), new Vector3(408f, 200f, 90f),
                    "sequence", "9999:9999");
            }

            who = street.AddWalker("c0", Vector3.Zero);
            return street;
        }

        // On his way, in his wait, before the wait's end, at the start of running, round somebody, in a curve.
        [TestCase(5)]
        [TestCase(13)]
        [TestCase(29)]
        [TestCase(33)]
        [TestCase(38)]
        [TestCase(52)]
        public void HeGoesOnInTheMiddleOfEverything(int ticks)
        {
            Street one = Made(out Entity first);
            Street other = Made(out Entity second);
            one.Pass(ticks);
            other.Pass(ticks);
            other.Enter();
            Assert.That(second.Place, Is.EqualTo(first.Place), "Nobody is moved.");
            for (int tick = 0; tick < 80; tick++)
            {
                one.Pass();
                other.Pass();
                Assert.That(Vector3.Distance(first.Place, second.Place), Is.LessThan(0.01f), $"tick {tick}");
                Assert.That(second.Angles, Is.EqualTo(first.Angles), $"tick {tick}");
                Assert.That(second.Walk.Finished, Is.EqualTo(first.Walk.Finished), $"tick {tick}");
            }
        }

        [Test]
        public void HeGoesOnStandingBeforeADoor()
        {
            Street street = Made(out Entity who, true);
            street.Enter();
            street.Until(() => street.Movers.Used.Count > 0, 80);
            long until = who.Walk.DoorUntil;
            street.Pass(3);
            street.Enter();
            Assert.That(who.Walk.DoorUntil, Is.EqualTo(until));
            street.Pass(4);
            Assert.That(street.Movers.Used.Count, Is.EqualTo(1));
            street.Pass(6);
            Assert.That(street.Movers.Used.Count, Is.EqualTo(2));
        }

        [Test]
        public void WhoHasNothingToDoIsNotTaken()
        {
            Street street = Made(out Entity who);
            who.Walk = new WalkState();
            street.Enter();
            Assert.That(who.Driver, Is.EqualTo(Driver.Nobody));
            Assert.That(who.Place, Is.EqualTo(new Vector3(0f, 0f, Street.OVER)));
            Assert.That(who.Walk.Corner, Is.Null);
        }

        [Test]
        public void AWaitWithoutACornerIsSomethingToDo()
        {
            Street street = Made(out Entity who);
            street.Level.Ticks = 1000;
            who.Walk = new WalkState { StandsUntil = 1010, TurnsTo = 90f };
            street.Enter();
            Assert.That(who.Driver, Is.EqualTo(Driver.Walk));
            street.Pass(9);
            Assert.That(who.Angles.Y, Is.EqualTo(90f));
            Assert.That(who.Walk.Finished, Is.Zero);
            street.Pass(3);
            Assert.That(who.Walk.Finished, Is.EqualTo(1));
            Assert.That(who.Driver, Is.EqualTo(Driver.Nobody));
        }

        [Test]
        public void WhatIsNotThisPiecesStays()
        {
            Street street = Made(out Entity who);
            street.Enter();
            who.Walk.TurnsBackTo = 12f;
            who.Walk.Distance = 80f;
            street.Pass(60);
            Assert.That(who.Walk.TurnsBackTo, Is.EqualTo(12f));
            Assert.That(who.Walk.Distance, Is.EqualTo(80f));
        }

        [Test]
        public void TwoLevelsKnowNothingOfEachOther()
        {
            Street one = Made(out Entity first);
            Street other = Made(out Entity second);
            one.Pass(40);
            other.Pass(3);
            Assert.That(second.Place.X, Is.LessThan(40f));
            Assert.That(one.Level.Entities, Has.Member(first.Walk.Corner));
        }
    }
}

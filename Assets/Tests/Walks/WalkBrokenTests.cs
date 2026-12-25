using System.Linq;
using System.Numerics;
using NUnit.Framework;
using Overdue.Levels;

namespace Overdue.Tests
{
    /// <summary>What no level may do to the walkers, and what they may cost.</summary>
    [TestFixture]
    internal sealed class WalkBrokenTests
    {
        private static readonly Vector3 HERE = new Vector3(100f, 0f, 20f);

        [TestCase("c0", "0")]
        [TestCase("c0;c0", "0")]
        [TestCase("c1", "0")]
        [TestCase("c1", "-3")]
        [TestCase("c1", "soon")]
        [TestCase("c1", "0.01")]
        [TestCase("c1", "nan")]
        [TestCase(";;", "0")]
        [TestCase("*", "1")]
        [TestCase("clerk", "0")]
        public void CornersMayLeadAnywhere(string target, string wait)
        {
            for (int seed = 0; seed < 8; seed++)
            {
                var street = new Street(seed: seed);
                street.AddCorner("c0", HERE, "target", target, "wait", wait, "angle", "north");
                street.AddCorner("c1", HERE, "target", "c0;c1;", "wait", wait);
                street.AddSomebody("c0", Vector3.Zero);
                street.AddWalker("c1", new Vector3(0f, 100f, 0f), words: new[] { "targetname", "clerk" });
                Assert.That(() => street.Pass(60), Throws.Nothing);
            }
        }

        [Test]
        public void SomebodyMayHaveNoSizeOrNoWords()
        {
            var street = new Street();
            street.AddRound(HERE, new Vector3(500f, 0f, 0f));
            Entity who = street.AddWalker("c0", Vector3.Zero);
            who.Lowest = who.Highest = Vector3.Zero;
            street.Level.Add(null, new EntityKind("clerk", Nature.Character, speed: 8f));
            Assert.That(() => street.Pass(100), Throws.Nothing);
        }

        [TestCase(Nature.Character)]
        [TestCase(Nature.Flyer)]
        public void WithoutAFloorHeStays(Nature nature)
        {
            var street = new Street(false);
            street.AddCorner("c0", HERE, "target", "c1");
            street.AddCorner("c1", HERE + new Vector3(300f, 0f, 0f), "target", "c0");
            Entity who = street.AddSomebody("c0", Vector3.Zero, nature: nature);
            street.Enter();
            Vector3 place = who.Place;
            Assert.That(() => street.Pass(50), Throws.Nothing);
            Assert.That(who.Place, Is.EqualTo(place));
        }

        [Test]
        public void WhatIsGoneIsNoTrouble()
        {
            var street = new Street();
            street.AddRound(HERE, new Vector3(500f, 0f, 0f));
            Entity one = street.AddWalker("c0", Vector3.Zero);
            Entity other = street.AddWalker("c0", new Vector3(0f, 100f, 0f));
            street.Pass(3);
            street.Level.Remove(other);
            street.Level.Remove(one.Walk.Corner);
            Assert.That(() => street.Pass(40), Throws.Nothing);
            Assert.That(one.Place.X, Is.GreaterThan(150f), "He has been at the corner and gone on.");
        }

        [Test]
        public void HeAsksTheSpaceAFewTimesATick()
        {
            var street = new Street();
            street.AddRound(HERE, new Vector3(900f, 0f, 0f));
            street.Build(new Vector3(300f, -30f, 0f), new Vector3(320f, 60f, 100f));
            street.AddWalker("c1", Vector3.Zero);
            street.Enter();
            street.Pass(100);
            Assert.That(street.Space.Moves, Is.LessThan(100 * 15));
        }

        [Test]
        public void WhoStandsCostsNothing()
        {
            var street = new Street();
            street.AddCorner("c0", Vector3.Zero, "target", "c1", "wait", "30");
            street.AddCorner("c1", HERE, "target", "c0");
            street.AddWalker("c0", Vector3.Zero);
            street.Pass(3);
            street.Space.Moves = 0;
            street.Pass(200);
            Assert.That(street.Space.Moves, Is.Zero);
        }
    }
}

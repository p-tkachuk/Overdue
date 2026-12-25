using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using NUnit.Framework;
using Overdue.Chance;
using Overdue.Levels;

namespace Overdue.Tests
{
    /// <summary>Who walks, and where he begins.</summary>
    [TestFixture]
    internal sealed class WalkStartTests
    {
        private static readonly Vector3 HOME = new Vector3(0f, 500f, 0f);

        private static readonly Vector3[] LINE =
            Enumerable.Range(0, 12).Select(index => new Vector3(200f * index, 0f, 20f)).ToArray();

        [TestCase(Nature.Character, 8f, "c0", true)]
        [TestCase(Nature.Member, 8f, "C0", true)]
        [TestCase(Nature.Flyer, 8f, "c0", true)]
        [TestCase(Nature.Scavenger, 8f, "c0", false)]
        [TestCase(Nature.Thing, 8f, "c0", false)]
        [TestCase(Nature.Puppet, 8f, "c0", false)]
        [TestCase(Nature.Character, 0f, "c0", false)]
        [TestCase(Nature.Character, 8f, "elsewhere", false)]
        [TestCase(Nature.Character, 8f, null, false)]
        public void WhoHasAPathWalks(Nature nature, float speed, string target, bool walks)
        {
            var street = new Street();
            street.AddRound(LINE);
            Entity who = street.AddSomebody(target, HOME, speed, nature);
            street.Enter();
            Assert.That(who.Driver, Is.EqualTo(walks ? Driver.Walk : Driver.Nobody));
            Assert.That(who.Walk != null, Is.EqualTo(walks));
            if (!walks)
            {
                Assert.That(Street.Between(who.Place, HOME), Is.Zero);
            }
        }

        [Test]
        public void WhatTheTableDoesNotHaveIsLeftAlone()
        {
            var street = new Street();
            street.AddRound(LINE);
            Entity door = street.AddBody("func_door", new Vector3(-8f, 300f, 0f), new Vector3(8f, 400f, 90f),
                "target", "c0");
            Assert.That(() => street.Enter(), Throws.Nothing);
            Assert.That(door.Walk, Is.Null);
        }

        [Test]
        public void HeBeginsUpToSevenCornersAlongHisWay()
        {
            var begins = new HashSet<int>();
            for (int seed = 0; seed < 150; seed++)
            {
                var street = new Street(seed: seed);
                street.AddRound(LINE);
                Entity who = street.AddSomebody("c1", HOME);
                street.Enter();
                int corner = (int)System.MathF.Round(who.Place.X / 200f);
                Assert.That(Street.Between(who.Place, LINE[corner]), Is.LessThan(0.01f));
                Assert.That(who.Walk.Corner.Words["targetname"], Is.EqualTo("c" + corner));
                begins.Add(corner);
            }

            Assert.That(begins, Is.EquivalentTo(Enumerable.Range(1, 8)));
        }

        [Test]
        public void EachTakesAThrowOfHisOwn()
        {
            var street = new Street(seed: 5);
            street.AddRound(LINE);
            Entity[] all = Enumerable.Range(0, 6)
                .Select(index => street.AddSomebody("c0", HOME + new Vector3(100f * index, 0f, 0f))).ToArray();
            street.Enter();
            Assert.That(all.Select(one => one.Place.X).Distinct().Count(), Is.GreaterThan(2));
        }

        [TestCase("norandom")]
        [TestCase("random")]
        public void SomeStayAndGoToTheFirstCorner(string word)
        {
            for (int seed = 0; seed < 10; seed++)
            {
                var street = new Street(seed: seed);
                street.AddRound(LINE);
                Entity who = street.AddSomebody("c2", HOME, words: new[] { word, "1" });
                street.Enter();
                Assert.That(Street.Between(who.Place, HOME), Is.Zero);
                Assert.That(who.Walk.Corner.Words["targetname"], Is.EqualTo("c2"));
            }
        }

        [Test]
        public void WhereNothingLeadsOnHeStopsForGood()
        {
            for (int seed = 0; seed < 20; seed++)
            {
                // The first who leaves c0 takes the second of its next ones, from which nothing leads on.
                var street = new Street(seed: seed);
                street.AddCorner("c0", LINE[0], "target", "c1;bad");
                street.AddCorner("c1", LINE[1], "target", "c0");
                street.AddCorner("bad", LINE[2], "target", "nowhere");
                Entity who = street.AddSomebody("c0", HOME);
                street.Enter();
                Assert.That(Street.Between(who.Place, LINE[0]), Is.Zero, $"seed {seed}");
            }
        }

        [Test]
        public void NobodyBeginsAtAnEnd()
        {
            for (int seed = 0; seed < 20; seed++)
            {
                var street = new Street(seed: seed);
                street.AddCorner("c0", LINE[0], "target", "c1");
                street.AddCorner("c1", LINE[1], "target", "c2");
                street.AddCorner("c2", LINE[2]);
                Entity who = street.AddSomebody("c0", HOME);
                street.Enter();
                Assert.That(who.Place.X, Is.LessThan(300f));
            }
        }

        [Test]
        public void WhereThereIsNoRoomItIsTheNextCornersTurn()
        {
            for (int seed = 0; seed < 20; seed++)
            {
                var street = new Street(seed: seed);
                street.AddRound(LINE.Take(4).ToArray());
                street.AddSomebody(null, LINE[1]);
                street.Build(LINE[2] - new Vector3(20f, 20f, 20f), LINE[2] + new Vector3(20f, 20f, 50f));
                Entity who = street.AddSomebody("c0", HOME);
                street.Enter();
                Assert.That(who.Place.X, Is.EqualTo(0f).Or.EqualTo(600f));
            }
        }

        [Test]
        public void WhenItComesRoundHeGivesUp()
        {
            // One who is not moved on, so that he begins with c0. The first who leaves c0 comes to c2.
            int seed = 0;
            while (new Dice(seed).Below(8) != 0)
            {
                seed++;
            }

            var street = new Street(seed: seed);
            street.AddCorner("c0", LINE[0], "target", "c1;c2");
            street.AddCorner("c1", LINE[1], "target", "c0");
            street.AddCorner("c2", LINE[2], "target", "c0");
            foreach (Vector3 taken in new[] { LINE[0], LINE[2] })
            {
                street.Build(taken - new Vector3(20f, 20f, 0f), taken + new Vector3(20f, 20f, 50f));
            }

            Entity who = street.AddSomebody("c0", HOME);
            street.Enter();
            Assert.That(Street.Between(who.Place, HOME), Is.Zero, "There is room at c1, but he does not come to it.");
            Assert.That(who.Walk.Corner.Words["targetname"], Is.EqualTo("c0"));
        }

        [Test]
        public void UnderALowCeilingHeIsSetDownToo()
        {
            // The corners are 20 over the floor, and he is 64 high: there is room for him, but not a unit higher.
            var street = new Street();
            street.AddRound(LINE[0], LINE[1]);
            street.Build(new Vector3(-2000f, -2000f, 84.5f), new Vector3(2000f, 2000f, 100f));
            Entity who = street.AddSomebody("c0", HOME);
            street.Enter();
            Assert.That(Street.Between(who.Place, HOME), Is.GreaterThan(1f));
            Assert.That(who.Place.Z, Is.EqualTo(Street.OVER).Within(0.01f));
        }

        [Test]
        public void WithNoRoomAnywhereHeWalksFromWhereHeIs()
        {
            var street = new Street();
            street.AddRound(LINE.Take(3).ToArray());
            foreach (Vector3 place in LINE.Take(3))
            {
                street.AddSomebody(null, place);
            }

            Entity who = street.AddSomebody("c1", HOME);
            street.Enter();
            Assert.That(Street.Between(who.Place, HOME), Is.Zero);
            Assert.That(who.Walk.Corner.Words["targetname"], Is.EqualTo("c1"));
        }

        [TestCase(Nature.Character, 100f, Street.OVER)]
        [TestCase(Nature.Character, 1f, Street.OVER)]
        [TestCase(Nature.Character, 400f, 401f)]
        [TestCase(Nature.Flyer, 100f, 100f)]
        public void HeIsSetDownUnderTheCorner(Nature nature, float height, float expected)
        {
            var street = new Street();
            street.AddCorner("c0", new Vector3(0f, 0f, height), "target", "c1");
            street.AddCorner("c1", new Vector3(0f, 0f, height), "target", "c0");
            Entity who = street.AddSomebody("c0", HOME, nature: nature);
            street.Enter();
            Assert.That(Street.Between(who.Place, LINE[0]), Is.Zero);
            Assert.That(who.Place.Z, Is.EqualTo(expected).Within(0.01f));
            Assert.That(who.PlaceBefore, Is.EqualTo(who.Place), "He is there at once.");
        }

        [Test]
        public void HeComesToTheCornerWhereHeBeginsInHisFirstTick()
        {
            var street = new Street();
            street.AddCorner("c0", LINE[0], "target", "c1", "touchconsole", "bell");
            street.AddCorner("c1", LINE[0], "target", "c0", "touchconsole", "bell");
            street.AddSomebody("c0", HOME);
            street.Enter();
            Assert.That(street.Requests.Asked, Is.Empty);
            Assert.That(street.Pass().Requests.Asked, Is.EqualTo(new[] { "line bell" }));
        }
    }
}

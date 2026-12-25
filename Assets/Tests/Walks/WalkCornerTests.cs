using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using NUnit.Framework;
using Overdue.Levels;

namespace Overdue.Tests
{
    /// <summary>What a corner makes of who comes to it.</summary>
    [TestFixture]
    internal sealed class WalkCornerTests
    {
        private static readonly Vector3 START = new Vector3(-100f, 0f, 0f);
        private static readonly Vector3 HERE = new Vector3(0f, 0f, 0f);
        private static readonly Vector3 NEXT = new Vector3(200f, 0f, 0f);

        private static string CornerOf(Entity who) =>
            who.Walk.Corner == null ? null : who.Walk.Corner.Words["targetname"];

        [Test]
        public void HeGoesFromCornerToCorner()
        {
            var street = new Street();
            street.AddRound(HERE, NEXT, new Vector3(200f, 200f, 0f), new Vector3(0f, 200f, 0f));
            Entity who = street.AddWalker("c0", START);
            var seen = new List<string> { "c0" };
            street.Enter();
            for (int tick = 0; tick < 220; tick++)
            {
                street.Pass();
                if (CornerOf(who) != seen[seen.Count - 1])
                {
                    seen.Add(CornerOf(who));
                }
            }

            Assert.That(seen.Take(6), Is.EqualTo(new[] { "c0", "c1", "c2", "c3", "c0", "c1" }));
        }

        [TestCase("0", "c1", 33f)]
        [TestCase("2", "c1", 25f)]
        [TestCase("-1", "c1", 25f)]
        [TestCase("0", "", 25f)]
        public void HeHasComeWhenHeIsNear(string wait, string target, float near)
        {
            var street = new Street();
            street.AddCorner("before", START, "target", "c0");
            street.AddCorner("c0", HERE, "target", target, "wait", wait, "touchconsole", "bell");
            street.AddCorner("c1", NEXT, "target", "c0");
            Entity who = street.AddWalker("before", START);
            Vector3 before = START;
            street.Enter();
            street.Until(() =>
            {
                if (street.Requests.Asked.Count == 0)
                {
                    before = who.Place;
                }

                return street.Requests.Asked.Count > 0;
            });
            Assert.That(Street.Between(before, HERE), Is.InRange(near - 8.1f, near));
        }

        [Test]
        public void WhereHeDoesNotWaitHeDoesNotStop()
        {
            var street = new Street();
            street.AddRound(HERE, NEXT, new Vector3(400f, 0f, 0f), new Vector3(600f, 0f, 0f));
            Entity who = street.AddWalker("c0", START);
            List<Vector3> places = street.Watch(who, 70);
            for (int tick = 4; tick < places.Count; tick++)
            {
                Assert.That(places[tick].X - places[tick - 1].X, Is.EqualTo(8f).Within(0.1f), $"tick {tick}");
            }
        }

        [Test]
        public void HeWaitsAndTurns()
        {
            var street = new Street();
            Entity corner = street.AddCorner("c0", HERE, "target", "c1", "wait", "3", "angle", "250");
            street.AddCorner("c1", NEXT, "target", "c0");
            Entity who = street.AddWalker("c0", START);
            street.Enter();
            street.Until(() => who.Walk.StandsUntil > 0);
            Assert.That(who.Walk.StandsUntil - street.Level.Ticks, Is.InRange(29, 31));
            Vector3 place = who.Place;
            float yaw = who.Angles.Y;
            street.Pass(2);
            Assert.That(Street.Apart(who.Angles.Y, yaw), Is.EqualTo(50f).Within(1f), "25 degrees a tick.");
            Assert.That(Street.Apart(who.Angles.Y, 250f), Is.LessThan(65f), "The shorter way round.");
            street.Pass(6);
            Assert.That(Street.Apart(who.Angles.Y, 250f), Is.Zero);
            Assert.That(who.Place, Is.EqualTo(place));
            Assert.That(who.Velocity, Is.EqualTo(Vector3.Zero));
            int more = street.Until(() => who.Place != place);
            Assert.That(more + 8, Is.InRange(29, 33), "ticks until he goes on");
            Assert.That(who.Walk.StandsUntil, Is.Zero);
        }

        [Test]
        public void AWaitThatIsOverIsTold()
        {
            var street = new Street();
            street.AddCorner("c0", HERE, "target", "c1", "wait", "1", "pathanim", "gest_b");
            street.AddCorner("c1", NEXT, "target", "c0", "wait", "1");
            Entity who = street.AddWalker("c0", START);
            who.Animation.Clear();
            street.Enter();
            street.Until(() => who.Walk.StandsUntil > 0);
            Assert.That(who.Animation.Asked.Select(act => (act.Sequence, act.Kind, act.IsAtOnce)),
                Is.EqualTo(new[] { ("gest_b", ActKind.Once, true) }));
            Assert.That(who.Walk.Finished, Is.Zero);
            street.Until(() => who.Walk.Finished > 0);
            Assert.That(who.Animation.IsAsked, Is.False, "From now on he shows how he walks.");
            Assert.That(who.Walk.Finished, Is.EqualTo(1));

            who.Animation.TakeAsOwn("talk_a");
            street.Until(() => who.Walk.Finished > 1);
            Assert.That(who.Animation.IsAsked, Is.False, "Also at a corner that asks for nothing.");
        }

        [Test]
        public void OnlyWhoWaitsPlaysWhatTheCornerAsksFor()
        {
            var street = new Street();
            street.AddCorner("c0", HERE, "target", "c1", "pathanim", "gest_b");
            street.AddCorner("c1", NEXT, "target", "c0");
            Entity who = street.AddWalker("c0", START);
            street.Enter();
            street.Until(() => CornerOf(who) == "c1");
            Assert.That(who.Animation.IsAsked, Is.False);
        }

        [Test]
        public void OfTwoAnimationsTheFirstCounts()
        {
            var street = new Street();
            street.AddCorner("c0", HERE, "target", "c1", "wait", "1", "pathanim", "gest_a;talk_a");
            street.AddCorner("c1", NEXT, "target", "c0");
            Entity who = street.AddWalker("c0", START);
            street.Enter();
            street.Until(() => who.Walk.StandsUntil > 0);
            Assert.That(who.Animation.Asked[0].Sequence, Is.EqualTo("gest_a"));
        }

        [Test]
        public void ALineComesBeforeAnEntryAndBothEachTime()
        {
            var street = new Street();
            street.AddCorner("c0", HERE, "target", "c1", "touchconsole", "fog 1", "sequence", "5:10");
            street.AddCorner("c1", new Vector3(100f, 100f, 0f), "target", "c0");
            street.AddWalker("c0", START);
            street.Enter();
            street.Until(() => street.Requests.Asked.Count > 2);
            Assert.That(string.Join(", ", street.Requests.Asked),
                Is.EqualTo("line fog 1, entry 5:10, line fog 1, entry 5:10"));
        }

        [TestCase("", "0")]
        [TestCase("", "3")]
        [TestCase("c1", "-1")]
        public void AtAnEndHeStaysForGood(string target, string wait)
        {
            var street = new Street();
            string[] words = { "target", target, "wait", wait };
            street.AddCorner("c0", HERE, words.Concat(new[] { "angle", "90", "pathanim", "amb_b" }).ToArray());
            street.AddCorner("c1", NEXT, "target", "c0");
            Entity who = street.AddWalker("c0", START);
            street.Enter();
            street.Until(() => who.Walk.StandsUntil > 0);
            Assert.That(who.Walk.Corner, Is.Null);
            Assert.That(who.Animation.IsAsked, Is.True);
            Vector3 place = who.Place;
            int ticks = street.Until(() => who.Walk.Finished > 0);
            Assert.That(ticks, Is.InRange(49, 52), "He has something to do for five seconds.");
            Assert.That(who.Animation.IsAsked, Is.False);
            street.Pass(100);
            Assert.That(who.Place, Is.EqualTo(place));
            Assert.That(who.Angles.Y, Is.EqualTo(90f));
            Assert.That(who.Driver, Is.EqualTo(Driver.Nobody));
            Assert.That(who.Walk, Is.Not.Null);
        }

        [TestCase("c1")]
        [TestCase("")]
        public void WithoutAnAngleHeTurnsToNothing(string target)
        {
            var street = new Street();
            street.AddCorner("c0", new Vector3(0f, 200f, 0f), "target", target, "wait", "2");
            street.AddCorner("c1", NEXT, "target", "c0");
            Entity who = street.AddWalker("c0", Vector3.Zero);
            street.Enter();
            street.Until(() => who.Walk.StandsUntil > 0);
            Assert.That(who.Walk.TurnsTo, Is.Zero);
            street.Pass(5);
            Assert.That(who.Angles.Y, Is.Zero);
        }

        [Test]
        public void SeveralNextCornersAreTakenInTurn()
        {
            var street = new Street();
            street.AddCorner("c0", HERE, "target", "a;b;c");
            street.AddCorner("c", new Vector3(900f, 100f, 0f), "target", "c0");
            street.AddCorner("b", new Vector3(900f, 0f, 0f), "target", "c0");
            street.AddCorner("a", new Vector3(900f, -100f, 0f), "target", "c0");
            Entity third = street.AddWalker("c0", new Vector3(0f, 400f, 0f));
            Entity first = street.AddWalker("c0", START);
            Entity second = street.AddWalker("c0", new Vector3(0f, -250f, 0f));
            street.Enter();
            street.Until(() => new[] { first, second, third }.All(one => CornerOf(one) != "c0"));
            Assert.That(new[] { first, second, third }.Select(CornerOf), Is.EqualTo(new[] { "b", "c", "a" }));
        }

        [Test]
        public void CornersOfOneNameAreAllNext()
        {
            var street = new Street();
            street.AddCorner("c0", HERE, "target", "y");
            Entity one = street.AddCorner("y", new Vector3(900f, 0f, 0f), "target", "c0");
            Entity other = street.AddCorner("Y", new Vector3(900f, 300f, 0f), "target", "c0");
            Entity first = street.AddWalker("c0", START);
            Entity second = street.AddWalker("c0", new Vector3(0f, -250f, 0f));
            street.Enter();
            street.Until(() => CornerOf(first) != "c0" && CornerOf(second) != "c0");
            Assert.That(first.Walk.Corner, Is.EqualTo(other));
            Assert.That(second.Walk.Corner, Is.EqualTo(one));
        }

        [Test]
        public void NobodyGoesToACornerFromWhichNothingLeadsOn()
        {
            var street = new Street();
            street.AddCorner("c0", HERE, "target", "good;bad", "touchconsole", "bell");
            street.AddCorner("good", NEXT, "target", "c0");
            street.AddCorner("bad", new Vector3(0f, 200f, 0f), "target", "nowhere");
            Entity who = street.AddWalker("c0", START);
            street.Enter();
            street.Until(() => CornerOf(who) == "good");
            Assert.That(street.Requests.Asked.Count, Is.EqualTo(2), "He came to it twice.");
        }

        [Test]
        public void WhoCannotGoOnComesToHisCornerAgainAndAgain()
        {
            // Slantwise, so that he does not go over it in quite a straight line.
            var corner = new Vector3(200f, 70f, 0f);
            var street = new Street();
            street.AddCorner("c0", corner, "target", "bad;worse", "touchconsole", "bell");
            street.AddCorner("bad", NEXT, "target", "nowhere");
            street.AddCorner("worse", NEXT, "target", "nowhere");
            Entity who = street.AddWalker("c0", START);
            street.Enter();
            street.Until(() => street.Requests.Asked.Count > 0);
            for (int tick = 0; tick < 60; tick++)
            {
                Vector3 before = who.Place;
                street.Pass();
                Assert.That(CornerOf(who), Is.EqualTo("c0"));
                Assert.That(Street.Between(who.Place, before), Is.InRange(3.9f, 8.1f), "He does not stand.");
                Assert.That(Street.Between(who.Place, corner), Is.LessThan(100f));
            }

            Assert.That(street.Requests.Asked.Count, Is.GreaterThan(10));
        }

        [Test]
        public void ACornerMayLeadToWhatIsNoCorner()
        {
            var street = new Street();
            street.AddCorner("c0", HERE, "target", "bell", "touchconsole", "ding");
            street.AddZone(NEXT, NEXT + Vector3.One, "targetname", "bell");
            Entity who = street.AddWalker("c0", START);
            street.Enter();
            Assert.That(who.Driver, Is.EqualTo(Driver.Walk));
            street.Until(() => street.Requests.Asked.Count > 0);
            street.Pass(60);
            Assert.That(CornerOf(who), Is.EqualTo("c0"));
            Assert.That(street.Requests.Asked.Count, Is.GreaterThan(10));
        }

        [Test]
        public void AStarMakesHimRunToTheNextCorner()
        {
            var street = new Street();
            street.AddCorner("c0", HERE, "target", "*c1");
            street.AddCorner("*c1", new Vector3(800f, 0f, 0f), "target", "c2");
            street.AddCorner("c2", new Vector3(1600f, 0f, 0f), "target", "c0");
            Entity who = street.AddWalker("c0", START);
            street.Enter();
            street.Until(() => CornerOf(who) == "*c1");
            Assert.That(who.Walk.IsRunning, Is.True);
            street.Pass(5);
            Assert.That(who.Velocity.X, Is.EqualTo(240f).Within(1f));
            street.Until(() => CornerOf(who) == "c2");
            Assert.That(who.Walk.IsRunning, Is.False);
            street.Pass(5);
            Assert.That(who.Velocity.X, Is.EqualTo(80f).Within(1f));
        }

        [Test]
        public void ALineMayTakeHimOut()
        {
            var street = new Street();
            street.AddCorner("c0", HERE, "target", "c1", "touchconsole", "away", "sequence", "5:10");
            street.AddCorner("c1", NEXT, "target", "c0");
            Entity who = street.AddWalker("c0", START);
            street.Requests.WhenAsked = _ => street.Level.Remove(who);
            Assert.That(() => street.Pass(60), Throws.Nothing);
            Assert.That(street.Requests.Asked[0], Is.EqualTo("line away"));
        }

        [Test]
        public void ALineMayHaveAnotherTakeHim()
        {
            var street = new Street();
            street.AddCorner("c0", HERE, "target", "c1", "touchconsole", "scene");
            street.AddCorner("c1", NEXT, "target", "c0");
            Entity who = street.AddWalker("c0", START);
            var stage = new Vector3(0f, 600f, 0f);
            street.Requests.WhenAsked = _ =>
            {
                who.Take(Driver.Scene);
                who.PutAt(stage, Vector3.Zero);
            };
            street.Pass(60);
            Assert.That(who.Place, Is.EqualTo(stage));
        }
    }
}

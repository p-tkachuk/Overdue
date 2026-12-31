using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using NUnit.Framework;
using Overdue.Holding;
using Overdue.Levels;

namespace Overdue.Tests
{
    public class ErrandTests
    {
        private static readonly Vector3 PLACE = new Vector3(200f, 0f, Street.OVER);

        [Test]
        public void HeGoesThereIsPutOnThePlaceAndTurns()
        {
            var street = new Street();
            Entity who = street.AddSomebody(null, Vector3.Zero);
            street.Run.Send(who, To(PLACE, 90f));
            Assert.That(who.Driver, Is.EqualTo(Driver.Walk));

            int ticks = street.Until(() => who.Walk.Errand == null);

            Assert.That(ticks, Is.InRange(22, 34));
            Assert.That(who.Place.X, Is.EqualTo(200f).Within(0.01f));
            Assert.That(who.Place.Y, Is.EqualTo(0f).Within(0.01f));
            Assert.That(who.Place.Z, Is.EqualTo(Street.OVER).Within(0.1f));
            Assert.That(Street.Apart(who.Angles.Y, 90f), Is.EqualTo(0f).Within(0.01f));
            Assert.That(who.Walk.Finished, Is.EqualTo(1));
            Assert.That(who.Driver, Is.EqualTo(Driver.Nobody));
            Assert.That(who.Velocity, Is.EqualTo(Vector3.Zero));
        }

        [Test]
        public void HeTurnsAsFastAsOthersAndIsThereMeanwhile()
        {
            var street = new Street();
            Entity who = street.AddSomebody(null, Vector3.Zero);
            Errand errand = To(PLACE, 100f);
            street.Run.Send(who, errand);
            street.Until(() => errand.IsThere);
            float yaw = who.Angles.Y;
            street.Pass(2);
            Assert.That(who.Angles.Y - yaw, Is.InRange(25f, 75.1f));
            Assert.That(who.Walk.Errand, Is.SameAs(errand));
            Assert.That(who.Walk.Finished, Is.EqualTo(0));
            street.Pass(3);
            Assert.That(who.Walk.Errand, Is.Null);
        }

        [TestCase(180f)]
        [TestCase(-120f)]
        public void HeSetsOutFacingThePlace(float yaw)
        {
            var street = new Street();
            Entity who = street.AddSomebody(null, Vector3.Zero);
            who.PutAt(who.Place, new Vector3(0f, yaw, 0f));
            street.Run.Send(who, To(PLACE, 0f));
            street.Pass();
            Assert.That(Street.Apart(who.Angles.Y, 0f), Is.LessThan(2f));
            Assert.That(who.Place.X, Is.GreaterThan(3.5f));
            Assert.That(who.Place.Y, Is.EqualTo(0f).Within(0.5f));
        }

        [Test]
        public void WhoStandsBeforeHimAsHeSetsOutDoesNotTurnHim()
        {
            var street = new Street();
            Entity who = street.AddSomebody(null, Vector3.Zero);
            who.PutAt(who.Place, new Vector3(0f, 180f, 0f));
            street.AddSomebody(null, new Vector3(-50f, 0f, 0f));
            street.Run.Send(who, To(PLACE, 0f));
            street.Pass();
            Assert.That(who.Place.X, Is.GreaterThan(3.5f), "He is behind him now.");
            Assert.That(who.Place.Y, Is.EqualTo(0f).Within(0.5f));
        }

        [Test]
        public void WithoutThatHeIsNotPutOnThePlace()
        {
            var street = new Street();
            Entity who = street.AddSomebody(null, Vector3.Zero);
            street.Run.Send(who, new Errand { Place = PLACE, Reach = 60f, Yaw = 0f });
            street.Until(() => who.Walk.Errand == null);
            Assert.That(who.Place.X, Is.InRange(140f, 148.1f));
        }

        [Test]
        public void WhoIsSentOntoAThingStopsBeforeItWhereThatIsNearEnough()
        {
            var street = new Street();
            street.Build(new Vector3(210f, -150f, 0f), new Vector3(260f, 150f, 48f));
            Entity who = street.AddSomebody(null, new Vector3(0f, -60f, 0f));
            street.Run.Send(who, new Errand { Place = new Vector3(220f, 20f, 50f), Reach = 33f });
            street.Until(() => who.Walk.Errand == null, 60);
            Assert.That(who.Place.Z, Is.EqualTo(Street.OVER).Within(0.01f), "On the floor.");
            Assert.That(who.Place.X, Is.InRange(186f, 194f), "Before it.");
        }

        [Test]
        public void WithoutAYawHeIsDoneAsHeCame()
        {
            var street = new Street();
            Entity who = street.AddSomebody(null, Vector3.Zero);
            street.Run.Send(who, new Errand { Place = new Vector3(0f, 200f, 0f), Reach = 32f });
            street.Until(() => who.Walk.Errand == null);
            Assert.That(who.Place.Y, Is.InRange(168f, 176.1f));
            Assert.That(Street.Apart(who.Angles.Y, 90f), Is.LessThan(3f));
            Assert.That(who.Walk.Finished, Is.EqualTo(1));
        }

        [Test]
        public void AStepIsNearEnoughHoweverSmallTheReachIs()
        {
            var street = new Street();
            Entity who = street.AddSomebody(null, Vector3.Zero, 32f);
            street.Run.Send(who, new Errand { Place = PLACE, Reach = 2f, IsExact = true, Yaw = 0f });
            street.Until(() => who.Walk.Errand == null, 20);
            Assert.That(who.Place.X, Is.EqualTo(200f).Within(0.01f));
        }

        [Test]
        public void HeightsDoNotCount()
        {
            var street = new Street();
            Entity who = street.AddSomebody(null, Vector3.Zero);
            street.Run.Send(who, To(PLACE + new Vector3(0f, 0f, 90f), 0f));
            street.Until(() => who.Walk.Errand == null);
            Assert.That(who.Place.X, Is.EqualTo(200f).Within(0.01f));
            Assert.That(who.Place.Z, Is.EqualTo(Street.OVER).Within(0.1f));
        }

        [TestCase(8f, true, 24f)]
        [TestCase(0f, false, 8f)]
        [TestCase(5f, false, 5f)]
        public void HeGoesAsFastAsHeCan(float speed, bool isRunning, float step)
        {
            var street = new Street();
            Entity who = street.AddSomebody(null, Vector3.Zero, speed);
            Errand errand = To(new Vector3(600f, 0f, 0f), 0f);
            errand.IsRunning = isRunning;
            street.Run.Send(who, errand);
            street.Pass(6);
            float before = who.Place.X;
            street.Pass(10);
            Assert.That(who.Place.X - before, Is.EqualTo(step * 10f).Within(0.5f));
            Assert.That(who.Velocity.X, Is.EqualTo(step * 10f).Within(0.5f));
        }

        [Test]
        public void TheLeaderCanBeSentToo()
        {
            var street = new Street();
            Entity leader = street.AddLeader(Vector3.Zero);
            street.HaveLeader();
            street.Run.Send(leader, To(PLACE, 45f));
            Assert.That(leader.Driver, Is.EqualTo(Driver.Walk));
            street.Until(() => leader.Walk.Errand == null);
            Assert.That(leader.Driver, Is.EqualTo(Driver.Keys));
            Assert.That(Street.Between(leader.Place, PLACE), Is.LessThan(24f));
            Assert.That(Street.Apart(leader.Angles.Y, 45f), Is.LessThan(0.01f));
        }

        [Test]
        public void WhoHasAPathGoesOnAfterwards()
        {
            var street = new Street();
            Entity corner = street.AddCorner("c0", new Vector3(400f, 0f, 20f), "target", "c1");
            street.AddCorner("c1", new Vector3(400f, 400f, 20f), "target", "c0");
            Entity who = street.AddWalker("c0", Vector3.Zero);
            street.Pass(5);
            street.Run.Send(who, To(new Vector3(0f, 200f, 0f), 180f));
            street.Until(() => who.Walk.Errand == null);
            Assert.That(who.Place.Y, Is.EqualTo(200f).Within(0.01f));
            Assert.That(who.Driver, Is.EqualTo(Driver.Walk));
            Assert.That(who.Walk.Corner, Is.SameAs(corner));
            street.Until(() => who.Walk.Corner != corner);
            Assert.That(Street.Between(who.Place, corner.Place), Is.LessThan(45f));
        }

        [Test]
        public void ANewErrandTakesThePlaceOfTheOld()
        {
            var street = new Street();
            Entity who = street.AddSomebody(null, Vector3.Zero);
            street.Run.Send(who, To(PLACE, 0f));
            street.Pass(4);
            street.Run.Send(who, To(new Vector3(0f, -200f, 0f), -90f));
            street.Until(() => who.Walk.Errand == null);
            Assert.That(who.Place.Y, Is.EqualTo(-200f).Within(0.01f));
            Assert.That(who.Walk.Finished, Is.EqualTo(1));
        }

        [TestCase(true)]
        [TestCase(false)]
        public void HeLeavesOffWaitingOnlyIfHeIsToGoAtOnce(bool isAtOnce)
        {
            var street = new Street();
            Entity who = street.AddSomebody(null, Vector3.Zero);
            street.Run.Stand(who, 2f);
            street.Pass(3);
            street.Run.Send(who, new Errand { Place = PLACE, Reach = 32f }, isAtOnce);
            street.Pass(10);
            Assert.That(who.Place.X, isAtOnce ? Is.GreaterThan(60f) : Is.EqualTo(0f).Within(0.01f));
            street.Until(() => who.Walk.Errand == null);
            Assert.That(who.Walk.Finished, Is.EqualTo(isAtOnce ? 1 : 2));
        }

        [Test]
        public void ItGoesOnWhileHeIsKeptAndInABattle()
        {
            var street = new Street();
            Entity who = street.AddSomebody(null, Vector3.Zero);
            street.Run.Send(who, To(PLACE, 0f));
            who.Walk.IsKept = true;
            street.Holds.Take(Holder.Battle, Things.Leader);
            street.Until(() => who.Walk.Errand == null);
            Assert.That(who.Place.X, Is.EqualTo(200f).Within(0.01f));
        }

        [Test]
        public void WhoIsStuckAppearsThere()
        {
            // He stands on the edge of a ditch, which is too deep for him, and the place is on the other side.
            var street = new Street(false);
            street.Build(new Vector3(-500f, -500f, -10f), new Vector3(60f, 500f, 0f));
            street.Build(new Vector3(140f, -500f, -10f), new Vector3(500f, 500f, 0f));
            street.Build(new Vector3(-500f, -500f, -210f), new Vector3(500f, 500f, -200f));
            Entity who = street.AddSomebody(null, Vector3.Zero);
            street.Run.Send(who, To(PLACE + new Vector3(0f, 0f, 10f), 90f));
            Assert.That(street.Until(() => who.Walk.Errand == null), Is.InRange(18, 40));
            Assert.That(Street.Between(who.Place, PLACE), Is.LessThan(1f));
            Assert.That(who.Place.Z, Is.EqualTo(Street.OVER).Within(0.1f));
        }

        [Test]
        public void HeGoesRoundWhoStandsInTheWay()
        {
            var street = new Street();
            Entity who = street.AddSomebody(null, Vector3.Zero);
            street.AddSomebody(null, new Vector3(100f, 0f, 0f));
            street.Run.Send(who, To(PLACE, 0f));
            List<Vector3> places = Watch(street, who);
            Assert.That(places.Min(place => place.Y), Is.LessThan(-25f));
            Assert.That(who.Place.X, Is.EqualTo(200f).Within(0.01f));
        }

        [Test]
        public void NothingStopsWhoIsSentStraight()
        {
            var street = new Street();
            Entity who = street.AddSomebody(null, Vector3.Zero);
            who.Take(Driver.Battle);
            street.AddSomebody(null, new Vector3(70f, 0f, 0f));
            street.AddBody(
                "func_door", new Vector3(120f, -50f, 0f), new Vector3(136f, 50f, 100f), "sequence", "9999:9999");
            street.Build(new Vector3(200f, -50f, -10f), new Vector3(216f, 50f, 100f));
            Errand errand = To(new Vector3(300f, 0f, 0f), 180f);
            errand.IsStraight = true;
            errand.Reach = 16f;
            street.Run.Send(who, errand);
            Assert.That(who.Driver, Is.EqualTo(Driver.Battle));

            var places = new List<Vector3>();
            for (int tick = 0; tick < 60 && who.Walk.Errand != null; tick++)
            {
                // A battle asks for its fighters itself.
                street.Pass();
                street.Run.Tick(who);
                places.Add(who.Place);
            }

            Assert.That(who.Walk.Errand, Is.Null);
            Assert.That(places.Count, Is.InRange(34, 46));
            Assert.That(places.Max(place => MathF.Abs(place.Y)), Is.LessThan(0.5f));
            Assert.That(who.Place.X, Is.EqualTo(300f).Within(0.01f));
            Assert.That(who.Place.Z, Is.EqualTo(Street.OVER).Within(0.1f));
            Assert.That(street.Movers.Used, Is.Empty);
            Assert.That(who.Driver, Is.EqualTo(Driver.Battle));
        }

        [Test]
        public void WhoIsSentStraightGoesOverAnEdge()
        {
            var street = new Street(false);
            street.Build(new Vector3(-100f, -100f, -10f), new Vector3(100f, 100f, 0f));
            street.Build(new Vector3(-100f, -100f, -210f), new Vector3(600f, 100f, -200f));
            Entity who = street.AddSomebody(null, Vector3.Zero);
            street.Run.Send(who, new Errand { Place = new Vector3(400f, 0f, 0f), Reach = 16f, IsStraight = true });
            street.Until(() => who.Walk.Errand == null, 60);
            Assert.That(who.Place.Z, Is.EqualTo(-200f + Street.OVER).Within(0.1f));
        }

        [Test]
        public void ItIsDoneInTheTicksOfThisPartOnly()
        {
            var street = new Street();
            Entity who = street.AddSomebody(null, Vector3.Zero);
            who.Take(Driver.Talk);
            street.Run.Send(who, To(PLACE, 0f));
            street.Pass(10);
            Assert.That(who.Place.X, Is.EqualTo(0f));
            who.LetGo(Driver.Talk);
            street.Until(() => who.Walk.Errand == null);
            Assert.That(who.Place.X, Is.EqualTo(200f).Within(0.01f));
        }

        [Test]
        public void HeUsesDoorsAndTouchesZonesOnHisWay()
        {
            var street = new Street();
            Entity zone = street.AddZone(new Vector3(60f, -50f, 0f), new Vector3(70f, 50f, 50f));
            Entity door = street.AddBody(
                "func_door", new Vector3(120f, -50f, 0f), new Vector3(136f, 50f, 100f), "sequence", "9999:9999");
            street.Movers.WhenUsed = used => used.Stops = Stops.Nothing;
            Entity who = street.AddSomebody(null, Vector3.Zero);
            street.Run.Send(who, To(PLACE, 0f));
            street.Until(() => who.Walk.Errand == null);
            Assert.That(street.Movers.Used, Is.EqualTo(new[] { (door, who) }));
            Assert.That(street.Movers.Touched, Does.Contain((zone, who)));
        }

        // A dialog can let go of him and leave him in what it had him play.
        [TestCase(ActKind.Once)]
        [TestCase(ActKind.Loop)]
        [TestCase(ActKind.Hold)]
        public void TheLeaderGoesByHowHeMovesWhateverHeHasPlayed(ActKind kind)
        {
            var street = new Street();
            Entity leader = street.AddLeader(Vector3.Zero);
            street.HaveLeader();
            leader.Animation.Ask(new Act("talk_a", kind));
            street.Run.Send(leader, To(PLACE, 0f));
            street.Pass();
            Assert.That(leader.Place.X, Is.GreaterThan(0f));
            Assert.That(leader.Animation.IsAsked, Is.False);
        }

        [Test]
        public void WhenAllThatTheLeaderWasAskedToPlayIsOverHeGoesByHowHeMovesToo()
        {
            var street = new Street();
            Entity leader = street.AddLeader(Vector3.Zero);
            street.HaveLeader();
            leader.Animation.Ask(new Act("talk_a", ActKind.Once));
            leader.Animation.Finish();
            street.Run.Send(leader, To(PLACE, 0f));
            street.Pass();
            Assert.That(leader.Animation.IsAsked, Is.False);
        }

        [Test]
        public void WhatTheLeaderIsAskedToPlayOnHisWayHePlays()
        {
            var street = new Street();
            Entity leader = street.AddLeader(Vector3.Zero);
            street.HaveLeader();
            street.Run.Send(leader, To(PLACE, 0f));
            street.Pass(3);
            leader.Animation.Ask(new Act("gest_a", ActKind.Once));
            street.Pass(3);
            Assert.That(leader.Animation.Asked, Has.Count.EqualTo(1));
        }

        [Test]
        public void OthersGoOnWithWhatTheyPlayAsInTheGame()
        {
            var street = new Street();
            Entity who = street.AddSomebody(null, Vector3.Zero);
            who.Animation.Ask(new Act("talk_a", ActKind.Loop));
            street.Run.Send(who, To(PLACE, 0f));
            street.Pass(3);
            Assert.That(who.Animation.Asked, Has.Count.EqualTo(1));
        }

        private static List<Vector3> Watch(Street street, Entity who)
        {
            var places = new List<Vector3>();
            street.Until(() =>
            {
                places.Add(who.Place);
                return who.Walk.Errand == null;
            });
            return places;
        }

        private static Errand To(Vector3 place, float yaw) =>
            new Errand { Place = place, Reach = 32f, IsExact = true, Yaw = yaw };
    }
}

using System.Numerics;
using NUnit.Framework;
using Overdue.Levels;

namespace Overdue.Tests
{
    /// <summary>
    /// Those who walk behind a leader whom a dialog or a talk has walk or turn, or behind somebody else than the leader:
    /// they are in their places at once, however far away those are.
    /// </summary>
    public sealed class FollowLedTests
    {
        private const float BEHIND = 96f;
        private const float NEARLY = 0.6f;

        // Farther than the leader of these tests goes in a tick.
        private const float ONE_STEP = 24f;

        // Far from any place of these tests in which he belongs.
        private static readonly Vector3 ASTRAY = new Vector3(-300f, 700f, Street.OVER);

        private Street street;
        private Entity leader;
        private Entity who;

        // In a tick those with lower numbers come first, so before a leader who has a higher one.
        [TestCase(true, 1)]
        [TestCase(false, 2)]
        public void WhenADialogSendsTheLeaderHeIsInHisPlaceAtOnce(bool isLeaderFirst, int ticks)
        {
            Begin(isLeaderFirst);
            who.PutAt(ASTRAY, Vector3.Zero);
            street.Run.Send(leader, new Errand { Place = new Vector3(400f, 0f, 0f), Reach = 32f });

            street.Pass(ticks);

            AssertInPlace();
            Assert.That(who.Velocity, Is.EqualTo(Vector3.Zero), "It is no speed of his.");
        }

        [Test]
        public void HeStaysInHisPlaceOnTheWholeWay()
        {
            Begin();
            street.Run.Send(leader, new Errand { Place = new Vector3(400f, 0f, 0f), Reach = 32f, IsRunning = true });
            while (leader.Walk.Errand != null)
            {
                street.Pass();
                AssertInPlace();
            }

            Assert.That(who.Place.X, Is.GreaterThan(200f));
        }

        // As after a lift, on which nobody stays with the leader.
        [Test]
        public void HeightsCountToo()
        {
            Begin();
            for (int height = 20; height <= 200; height += 20)
            {
                leader.MoveTo(new Vector3(0f, 0f, height + Street.OVER), Vector3.Zero);
                street.Pass();
            }

            Assert.That(who.Place.Z, Is.EqualTo(Street.OVER).Within(NEARLY), "The leader has not gone by himself.");
            street.Run.Turn(leader, 90f);
            street.Pass();
            Assert.That(who.Place.X, Is.EqualTo(0f).Within(NEARLY));
            Assert.That(who.Place.Z, Is.EqualTo(200f - BEHIND).Within(NEARLY));
        }

        [Test]
        public void ATurnOfTheLeaderInATalkIsEnough()
        {
            Begin();
            who.PutAt(ASTRAY, Vector3.Zero);
            street.Run.Turn(leader, 90f);
            street.Pass();
            AssertInPlace();
        }

        [Test]
        public void ATurnOfTheLeaderAsHeWaitsIsEnough()
        {
            Begin();
            who.PutAt(ASTRAY, Vector3.Zero);
            street.Run.Stand(leader, 3f, 90f);
            street.Pass();
            AssertInPlace();
        }

        [TestCase(false)]
        [TestCase(true)]
        public void ATurnToWhereTheLeaderFacesAlreadyIsEnoughOnce(bool isInWait)
        {
            Begin();
            who.PutAt(ASTRAY, Vector3.Zero);
            if (isInWait)
            {
                street.Run.Stand(leader, 3f, leader.Angles.Y);
            }
            else
            {
                street.Run.Turn(leader, leader.Angles.Y);
            }

            street.Pass();
            AssertInPlace();

            who.PutAt(ASTRAY, Vector3.Zero);
            street.Pass(10);
            Assert.That(who.Place, Is.EqualTo(ASTRAY), "The leader only stands now.");
        }

        [Test]
        public void WhileTheLeaderOnlyStandsHeStandsToo()
        {
            Begin();
            who.PutAt(ASTRAY, Vector3.Zero);
            street.Run.Stand(leader, 3f);
            street.Pass(10);
            Assert.That(who.Place, Is.EqualTo(ASTRAY));
        }

        [Test]
        public void OnceTheTurnIsOverHeStands()
        {
            Begin();
            street.Run.Turn(leader, 20f);
            street.Pass(2);
            who.PutAt(ASTRAY, Vector3.Zero);
            street.Pass(10);
            Assert.That(who.Place, Is.EqualTo(ASTRAY));
        }

        [Test]
        public void HeDoesNotGoAfterWhatTheLeaderDidWhileHeWasBusy()
        {
            Begin();
            street.Run.Stand(who, 3f);
            street.Run.Turn(leader, 90f);
            street.Pass(10);
            who.PutAt(ASTRAY, Vector3.Zero);
            street.Until(() => who.Walk.StandsUntil == 0);
            street.Pass(3);
            Assert.That(who.Place, Is.EqualTo(ASTRAY));
        }

        [Test]
        public void WhenThePlayerHasTheLeaderAgainHeCatchesUpSlowly()
        {
            Begin();
            street.Run.Send(leader, new Errand { Place = new Vector3(100f, 0f, 0f), Reach = 32f });
            street.Until(() => leader.Walk.Errand == null);
            street.Pass(2);
            who.PutAt(ASTRAY, Vector3.Zero);
            street.Lead(leader.Place + new Vector3(24f, 0f, -Street.OVER));
            Assert.That(Vector3.Distance(who.Place, ASTRAY), Is.EqualTo(24f * 1.1f).Within(NEARLY));
        }

        [Test]
        public void WhatADialogHasHimPlayGoesOnBehindALeaderWhomItSends()
        {
            Begin();
            who.Animation.Ask(new Act("talk_a", ActKind.Loop));
            street.Run.Send(leader, new Errand { Place = new Vector3(200f, 0f, 0f), Reach = 32f });
            street.Pass(5);
            Assert.That(who.Animation.Asked.Count, Is.EqualTo(1));
        }

        [Test]
        public void BehindSomebodyElseHeIsAlwaysInHisPlace()
        {
            street = new Street();
            leader = street.AddSomebody(null, Vector3.Zero);
            Follow();
            who.PutAt(ASTRAY, Vector3.Zero);
            street.Pass();
            AssertInPlace();
        }

        private void Begin(bool isLeaderFirst = true)
        {
            street = new Street();
            street.HaveLeader();
            if (isLeaderFirst)
            {
                leader = street.AddLeader(Vector3.Zero);
                Follow();
            }
            else
            {
                who = street.AddSomebody(null, ASTRAY, nature: Nature.Member);
                leader = street.AddLeader(Vector3.Zero);
                street.Run.Follow(who, leader, BEHIND);
                street.Pass();
            }
        }

        private void Follow()
        {
            who = street.AddSomebody(null, ASTRAY, nature: Nature.Member);
            street.Run.Follow(who, leader, BEHIND);
            street.Pass();
        }

        // The ways of these tests are straight. Who comes before the leader in a tick is where he belonged before it.
        private void AssertInPlace()
        {
            float late = who.Number < leader.Number ? ONE_STEP : 0f;
            float place = leader.Place.X - BEHIND;
            Assert.That(who.Place.X, Is.InRange(place - late - NEARLY, place + NEARLY));
            Assert.That(who.Place.Y, Is.EqualTo(0f).Within(NEARLY));
        }
    }
}

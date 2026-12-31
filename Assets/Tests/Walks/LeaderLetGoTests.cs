using System.Numerics;
using NUnit.Framework;
using Overdue.Levels;

namespace Overdue.Tests
{
    /// <summary>
    /// A leader whom a dialog has let go of before he has done what it told him: he is the player's, and what he was
    /// told waits until somebody has him again.
    /// </summary>
    public sealed class LeaderLetGoTests
    {
        // Longer than a wait lasts, and not so long that what he was told counts as done.
        private const int LONG = 70;

        private static readonly Vector3 GATE = new Vector3(400f, 0f, 0f);

        [Test]
        public void ALeaderWhomNobodyHasIsThePlayersAndHisWaitRests()
        {
            var street = new Street();
            Entity leader = street.AddLeader(Vector3.Zero);
            street.HaveLeader();
            street.Run.Stand(leader, -1f, 90f);
            street.Pass(2);
            Assert.That(Street.Apart(leader.Angles.Y, 0f), Is.GreaterThan(24.9f));
            street.LetGoOfLeader();

            float yaw = leader.Angles.Y;
            leader.Velocity = new Vector3(240f, 0f, 0f);
            var plays = new Act("talk_a", ActKind.Loop);
            leader.Animation.Ask(plays);
            street.Pass(LONG);
            Assert.That(leader.Angles.Y, Is.EqualTo(yaw), "He is not turned any more.");
            Assert.That(leader.Velocity.X, Is.EqualTo(240f));
            Assert.That(leader.Animation.Asked, Is.EqualTo(new[] { plays }));
            Assert.That(leader.Walk.Finished, Is.Zero);

            street.HaveLeader();
            street.Pass();
            Assert.That(leader.Walk.Finished, Is.EqualTo(1), "Its time is over.");
            Assert.That(leader.Angles.Y, Is.EqualTo(yaw));
            Assert.That(leader.Driver, Is.EqualTo(Driver.Keys));
        }

        [Test]
        public void ALeaderWhoIsHadAgainBeforeHisWaitIsOverStandsOnUntilThen()
        {
            var street = new Street();
            Entity leader = street.AddLeader(Vector3.Zero);
            street.HaveLeader();
            street.Run.Stand(leader, -1f, 90f);
            street.Pass(2);
            street.LetGoOfLeader();
            street.Pass(20);
            street.HaveLeader();
            int more = street.Until(() => leader.Walk.Finished == 1);
            Assert.That(more + 22, Is.InRange(48, 53));
            Assert.That(Street.Apart(leader.Angles.Y, 90f), Is.LessThan(0.01f));
        }

        [Test]
        public void ALeaderWhomNobodyHasIsNotSentAndIsNotDoneWhereverThePlayerBringsHim()
        {
            var street = new Street();
            Entity leader = street.AddLeader(Vector3.Zero);
            street.HaveLeader();
            street.Run.Send(leader, ToGate());
            street.Pass(3);
            street.LetGoOfLeader();
            Vector3 place = leader.Place;
            street.Pass(LONG);
            Assert.That(leader.Place, Is.EqualTo(place));
            street.Lead(GATE);
            street.Pass(2);
            Assert.That(leader.Walk.Finished, Is.Zero);
            street.HaveLeader();
            Assert.That(street.Until(() => leader.Walk.Finished == 1), Is.LessThan(20));
        }

        [Test]
        public void ALeaderWhoIsHadAgainGoesOnFromWhereThePlayerHasBroughtHim()
        {
            var street = new Street();
            Entity leader = street.AddLeader(Vector3.Zero);
            street.HaveLeader();
            street.Run.Send(leader, ToGate());
            street.Pass(3);
            street.LetGoOfLeader();
            street.Lead(new Vector3(0f, 200f, 0f));
            street.HaveLeader();
            street.Until(() => leader.Walk.Finished == 1);
            Assert.That(Street.Between(leader.Place, GATE), Is.LessThan(24f));
            Assert.That(Street.Apart(leader.Angles.Y, 90f), Is.LessThan(0.01f));
        }

        [Test]
        public void ALeaderWhoHadComeAndOnlyTurnedGoesThereAgainFromWhereThePlayerHasBroughtHim()
        {
            var street = new Street();
            Entity leader = street.AddLeader(Vector3.Zero);
            street.HaveLeader();
            Errand errand = ToGate();
            street.Run.Send(leader, errand);
            street.Until(() => errand.IsThere);
            Assert.That(leader.Walk.Finished, Is.Zero, "He still turns.");

            street.LetGoOfLeader();
            street.Lead(Vector3.Zero);
            street.HaveLeader();
            street.Until(() => leader.Walk.Finished == 1);
            Assert.That(Street.Between(leader.Place, GATE), Is.LessThan(24f));
            Assert.That(Street.Apart(leader.Angles.Y, 90f), Is.LessThan(0.01f));
        }

        // A dialog can let go of him for good only after its window has done so.
        [Test]
        public void ALeaderWhomThePlayerWalksKeepsHisSpeedWhenHeIsStopped()
        {
            var street = new Street();
            Entity leader = street.AddLeader(Vector3.Zero);
            street.HaveLeader();
            street.Run.Send(leader, ToGate());
            street.Pass(3);
            street.LetGoOfLeader();
            street.Pass();

            leader.Velocity = new Vector3(240f, 0f, -300f);
            street.Run.Stop(leader);
            Assert.That(leader.Velocity, Is.EqualTo(new Vector3(240f, 0f, -300f)));
            Assert.That(leader.Driver, Is.EqualTo(Driver.Keys));
        }

        [TestCase(true)]
        [TestCase(false)]
        public void WhoeverWaitsForALeaderWhomNobodyHasAgainDoesNotWaitForGood(bool isSent)
        {
            var street = new Street();
            Entity leader = street.AddLeader(Vector3.Zero);
            if (isSent)
            {
                street.Run.Send(leader, ToGate());
            }
            else
            {
                street.Run.Stand(leader, -1f, 90f);
            }

            Assert.That(street.Until(() => leader.Walk.Finished == 1), Is.InRange(98, 103));
            Assert.That(leader.Place.X, Is.Zero);
            Assert.That(leader.Angles.Y, Is.Zero);
            Assert.That(leader.Driver, Is.EqualTo(Driver.Keys));
            street.Pass(LONG);
            Assert.That(leader.Walk.Finished, Is.EqualTo(1));
        }

        private static Errand ToGate() => new Errand { Place = GATE, Reach = 24f, Yaw = 90f };
    }
}

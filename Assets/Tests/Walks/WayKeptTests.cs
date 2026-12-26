using System.Numerics;
using NUnit.Framework;
using Overdue.Levels;

namespace Overdue.Tests
{
    /// <summary>The way behind somebody is kept for as long as anybody follows him (IWalks.Follow).</summary>
    public sealed class WayKeptTests
    {
        // Told before the way is laid, and then busy with something else, so that he is not on it yet.
        [Test]
        public void TheWayStaysForOneWhoWasToldBeforeItWasLaid()
        {
            var street = new Street();
            Entity leader = street.AddLeader(Vector3.Zero);
            Entity first = street.AddSomebody(null, new Vector3(0f, 700f, 0f), nature: Nature.Member);
            Entity second = street.AddSomebody(null, new Vector3(0f, 800f, 0f), nature: Nature.Member);
            street.Run.Follow(first, leader, 96f);
            street.Run.Follow(second, leader, 192f);
            street.Run.Stand(second, 1000f);
            street.Pass();
            street.Lead(new Vector3(240f, 0f, 0f));
            street.Lead(new Vector3(240f, 48f, 0f));

            street.Run.Stop(first);
            second.Walk.StandsUntil = 0;
            street.Pass();

            // 192 back along the way: 48 down and 144 to the left. A new one would be laid straight behind him.
            Assert.That(second.Place.X, Is.EqualTo(96f).Within(4f));
            Assert.That(second.Place.Y, Is.EqualTo(0f).Within(4f));
        }

        // The same without a wait: nobody has ticked for the second yet.
        [Test]
        public void ItStaysForOneWhoHasNotWalkedYet()
        {
            var street = new Street();
            Entity leader = street.AddLeader(Vector3.Zero);
            Entity first = street.AddSomebody(null, new Vector3(0f, 700f, 0f), nature: Nature.Member);
            Entity second = street.AddSomebody(null, new Vector3(0f, 800f, 0f), nature: Nature.Member);
            street.Run.Follow(first, leader, 96f);
            street.Run.Follow(second, leader, 192f);
            street.Run.Tick(first);
            leader.PutAt(leader.Place, new Vector3(0f, 90f, 0f));
            street.Run.Stop(first);
            street.Run.Tick(second);

            Assert.That(second.Place.X, Is.EqualTo(-192f).Within(4f));
            Assert.That(second.Place.Y, Is.EqualTo(0f).Within(4f));
        }

        [Test]
        public void ItStaysForThoseWhoFollowedTheNewLeaderBefore()
        {
            var street = new Street();
            Entity leader = street.AddLeader(Vector3.Zero);
            Entity second = street.AddSomebody(null, new Vector3(0f, 700f, 0f), nature: Nature.Member);
            Entity third = street.AddSomebody(null, new Vector3(0f, 800f, 0f), nature: Nature.Member);
            street.Run.Follow(second, leader, 96f);
            street.Pass();
            street.Lead(new Vector3(240f, 0f, 0f));
            street.Run.Follow(third, second, 192f);
            street.Pass();
            street.Run.Follow(leader, second, 96f);
            street.Run.Stop(leader);
            leader.PutAt(leader.Place, new Vector3(0f, 90f, 0f));
            second.PutAt(second.Place, new Vector3(0f, 90f, 0f));
            street.Pass(3);

            Assert.That(third.Place.Y, Is.EqualTo(0f).Within(4f));
        }

        [TestCase(true)]
        [TestCase(false)]
        public void TheOthersStayOnTheWayWhoeverIsToldFirst(bool isLastLeaderFirst)
        {
            var street = new Street();
            Entity leader = street.AddLeader(Vector3.Zero);
            Entity second = street.AddSomebody(null, new Vector3(0f, 700f, 0f), nature: Nature.Member);
            Entity third = street.AddSomebody(null, new Vector3(0f, 800f, 0f), nature: Nature.Member);
            street.Run.Follow(second, leader, 96f);
            street.Run.Follow(third, leader, 192f);
            street.Pass();
            street.Lead(new Vector3(400f, 0f, 0f));
            street.Lead(new Vector3(400f, 48f, 0f));
            Vector3 front = leader.Place;
            if (isLastLeaderFirst)
            {
                street.Run.Follow(leader, second, 96f);
                street.Run.Follow(third, second, 192f);
            }
            else
            {
                street.Run.Follow(third, second, 192f);
                street.Run.Follow(leader, second, 96f);
            }

            street.Level.Leader = second;
            second.PutAt(front, new Vector3(0f, 180f, 0f));
            street.Pass();

            Assert.That(leader.Place.X, Is.EqualTo(352f).Within(4f));
            Assert.That(third.Place.X, Is.EqualTo(256f).Within(4f));
            Assert.That(third.Place.Y, Is.EqualTo(0f).Within(4f));
        }
    }
}

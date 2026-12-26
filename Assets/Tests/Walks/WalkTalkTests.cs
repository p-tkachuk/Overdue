using System.Numerics;
using NUnit.Framework;
using Overdue.Levels;

namespace Overdue.Tests
{
    /// <summary>Whose talk is over because he is told to walk (IWalksRun.SendAlong and Follow).</summary>
    public sealed class WalkTalkTests
    {
        private Street street;
        private Entity leader, who;

        [SetUp]
        public void SetUp()
        {
            street = new Street();
            leader = street.AddLeader(Vector3.Zero);
            who = street.AddSomebody(null, new Vector3(0f, 700f, 0f));
            street.AddCorner("gate", new Vector3(300f, 700f, 0f));
            who.Talk = new TalkState { With = leader, WatchesUntil = 1000 };
            who.Take(Driver.Talk);
        }

        [Test]
        public void WhoIsSentAlongAPathTalksNoMore()
        {
            Assert.That(street.Run.SendAlong(who, "gate"), Is.True);

            Assert.That(who.Talk, Is.Null);
            Assert.That(who.Driver, Is.EqualTo(Driver.Walk));
        }

        [Test]
        public void WhoIsToldToFollowTalksNoMore()
        {
            street.Run.Follow(who, leader, 96f);

            Assert.That(who.Talk, Is.Null);
            Assert.That(who.Driver, Is.EqualTo(Driver.Walk));
        }

        [Test]
        public void NothingElseEndsATalk()
        {
            TalkState talk = who.Talk;

            street.Run.SendAlong(who, "nowhere");
            street.Run.Follow(who, null, 0f);
            street.Run.Send(who, new Errand { Place = new Vector3(100f, 700f, 0f) });
            street.Run.Stand(who, 1f);

            Assert.That(who.Talk, Is.SameAs(talk));
            Assert.That(who.Driver, Is.EqualTo(Driver.Talk));
        }
    }
}

using System.Numerics;
using NUnit.Framework;
using Overdue.Levels;

namespace Overdue.Tests
{
    /// <summary>Whom he meets though he does not move.</summary>
    public sealed class LeaderInSomebodyTests
    {
        [Test]
        public void HeMeetsWhoComesIntoHimWhileHeStands()
        {
            var walk = new MadeUpWalk(MadeUpSolids.Floor(0f));
            Entity somebody = walk.AddSomebody(new Vector3(100f, 0f, 0f));
            Assert.That(walk.Go(0.2f).Run.Met, Is.Empty);

            somebody.PutAt(new Vector3(10f, 0f, 0f), Vector3.Zero);
            for (int frame = 0; frame < 3; frame++)
            {
                Assert.That(walk.Frame().Run.Met, Is.EqualTo(new[] { somebody }), "As long as it lasts.");
            }

            somebody.PutAt(new Vector3(-100f, 0f, 0f), Vector3.Zero);
            Assert.That(walk.Frame().Run.Met, Is.Empty);
        }

        [Test]
        public void HeMeetsADoorThatHasShutOnHim()
        {
            var walk = new MadeUpWalk(MadeUpSolids.Floor(0f));
            Entity door = walk.AddBody(
                Vector3.Zero, MadeUpSolids.Block(new Vector3(5f, -50f, 0f), new Vector3(15f, 50f, 100f)));

            Assert.That(walk.Frame().Run.Met, Is.EqualTo(new[] { door }));
            Assert.That(walk.Frame().Run.Met, Is.EqualTo(new[] { door }));
        }
    }
}

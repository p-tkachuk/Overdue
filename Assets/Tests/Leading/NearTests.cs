using System;
using System.Numerics;
using NUnit.Framework;
using Overdue.Holding;
using Overdue.Levels;
using Overdue.Models;

namespace Overdue.Tests
{
    /// <summary>Who is so near to the view that little of him may be seen.</summary>
    public sealed class NearTests
    {
        // From the view to the middle of somebody 24 units wide: 12 of his, 16 around the view, and one more.
        [TestCase(28f, true)]
        [TestCase(30f, false)]
        public void WhoTouchesACubeAroundTheView(float beside, bool isNear)
        {
            var view = new MadeUpView(MadeUpSolids.Floor(0f));
            Entity one = view.AddSomebody(new Vector3(-61.8f, beside, 60f));
            view.AddSomebody(new Vector3(200f, 0f, 60f));
            view.Frame();
            Assert.That(view.Run.Near, isNear ? Is.EqualTo(new[] { one }) : Is.Empty);
        }

        [Test]
        public void HeHimselfWithAWallBehindHim()
        {
            var view = new MadeUpView(MadeUpSolids.Floor(0f), MadeUpSolids.Block(
                new Vector3(-90f, -300f, 0f), new Vector3(-14f, 300f, 300f)));
            view.Frame();
            Assert.That(view.Run.Near, Is.EqualTo(new[] { view.Leader }));
            view.Step(new Vector3(100f, 0f, 0f)).Go(60);
            Assert.That(view.Run.Near, Is.Empty);
        }

        [Test]
        public void OnlyWhoHasABoxAndIsNotSeenThroughAlready()
        {
            var view = new MadeUpView(MadeUpSolids.Floor(0f));
            var there = new Vector3(-61.8f, 0f, 60f);
            view.AddSomebody(there).Stops = Stops.Zone;
            view.AddSomebody(there).Stops = Stops.Nothing;
            view.AddSomebody(there).Look.Blend = Blend.Mixes;
            Entity one = view.AddSomebody(there);
            view.Frame();
            Assert.That(view.Run.Near, Is.EqualTo(new[] { one }));
        }

        [Test]
        public void NobodyWhileAnotherHasTheViewOrOutOfHisOwnEyes()
        {
            var view = new MadeUpView(MadeUpSolids.Floor(0f));
            view.AddSomebody(new Vector3(-61.8f, 0f, 60f));
            view.AddSomebody(new Vector3(20f, 0f, 60f));
            view.TakeView(Holder.Talk, Vector3.Zero, Vector3.Zero);
            Assert.That(view.Frame().Run.Near, Is.Empty);
            view.Holds.LetGo(Holder.Talk, Things.View);
            Assert.That(view.Go(60).Run.Near, Is.Not.Empty);
            view.Run.IsFromHisEyes = true;
            Assert.That(view.Frame().Run.Near, Is.Empty);
        }

        [Test]
        public void AFrameLeavesNoGarbage()
        {
            var view = new MadeUpView(MadeUpSolids.Floor(0f)) { IsLed = true };
            view.AddSomebody(new Vector3(-61.8f, 0f, 60f));
            view.Go(200);
            long before = GC.GetAllocatedBytesForCurrentThread();
            view.Go(1000);
            Assert.That(GC.GetAllocatedBytesForCurrentThread() - before, Is.LessThan(2000));
        }
    }
}

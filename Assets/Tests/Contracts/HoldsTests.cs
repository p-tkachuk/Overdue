using System;
using NUnit.Framework;
using Overdue.Holding;

namespace Overdue.Tests
{
    public sealed class HoldsTests
    {
        [Test]
        public void TheLastHolderInTheListHasAThingUntilItLetsGo()
        {
            var holds = new Holds();
            Assert.That(holds.Of(Things.Keys), Is.EqualTo(Holder.Walking));

            holds.Take(Holder.Menu, Things.Keys | Things.Time);
            holds.Take(Holder.Talk, Things.Keys | Things.Leader);
            Assert.That(holds.Of(Things.Keys), Is.EqualTo(Holder.Menu));
            Assert.That(holds.Of(Things.Leader), Is.EqualTo(Holder.Talk));

            holds.LetGo(Holder.Menu, Things.Keys);
            Assert.That(holds.Of(Things.Keys), Is.EqualTo(Holder.Talk));
            Assert.That(holds.Of(Things.Time), Is.EqualTo(Holder.Menu));

            holds.Clear();
            Assert.That(holds.Of(Things.Time), Is.EqualTo(Holder.Walking));
        }

        [TestCase(Things.None)]
        [TestCase(Things.Keys | Things.View)]
        public void OnlyOneThingCanBeAskedFor(Things things) =>
            Assert.Throws<ArgumentException>(() => new Holds().Of(things));
    }
}

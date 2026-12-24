using System.Linq;
using NUnit.Framework;
using Overdue.Chance;

namespace Overdue.Tests
{
    public sealed class DiceTests
    {
        [Test]
        public void ANumberGivesTheSameRowEachTimeAndWithinItsBounds()
        {
            float[] Shares(int seed)
            {
                var dice = new Dice(seed);
                return Enumerable.Range(0, 1000).Select(_ => dice.Share()).ToArray();
            }

            Assert.That(Shares(7), Is.EqualTo(Shares(7)));
            Assert.That(Shares(7), Is.Not.EqualTo(Shares(8)));
            Assert.That(Shares(7), Is.All.InRange(0f, 0.9999999f));
            var whole = new Dice(7);
            Assert.That(Enumerable.Range(0, 1000).Select(_ => whole.Below(3)).Distinct(),
                Is.EquivalentTo(new[] { 0, 1, 2 }));
        }
    }
}

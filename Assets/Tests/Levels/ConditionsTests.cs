using System;
using NUnit.Framework;
using Overdue.Levels;

namespace Overdue.Tests
{
    public sealed class ConditionsTests
    {
        private readonly IConditions conditions = new Conditions();

        // "one" is 1, "two" is 2. All others are 0.
        [TestCase("one", true)]
        [TestCase("none", false)]
        [TestCase("one==1", true)]
        [TestCase("two==1", false)]
        [TestCase("one && !none", true)]
        [TestCase("(two==1)||(none)", false)]
        [TestCase("1", true)]
        [TestCase("one==", false)]
        [TestCase("", false)]
        [TestCase(" ", false)]
        [TestCase(null, false)]
        public void SaysWhetherOneIsMet(string condition, bool isMet) =>
            Assert.That(conditions.IsMet(condition, Number), Is.EqualTo(isMet));

        [Test]
        public void WithoutVariablesAllAreZero()
        {
            Assert.That(conditions.IsMet("one", null), Is.False);
            Assert.That(conditions.IsMet("one==0", null), Is.True);
        }

        [Test]
        public void EachAnswerIsAboutNow()
        {
            float worn = 0f;
            Func<string, float> variable = name => worn;
            Assert.That(conditions.IsMet("coats_are_worn", variable), Is.False);

            worn = 1f;
            Assert.That(conditions.IsMet("coats_are_worn", variable), Is.True);

            worn = 0f;
            Assert.That(conditions.IsMet("coats_are_worn", variable), Is.False);
        }

        private static float Number(string name) => name switch
        {
            "one" => 1f,
            "two" => 2f,
            _ => 0f,
        };
    }
}

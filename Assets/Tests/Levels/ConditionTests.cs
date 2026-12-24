using System;
using NUnit.Framework;
using Overdue.Levels;

namespace Overdue.Tests
{
    public sealed class ConditionTests
    {
        // The variables of the dialogs here: "one" is 1, "Two" is 2, "half" is 0.5, "less" is 0.4. All others are 0.
        [TestCase("one", true)]
        [TestCase("none", false)]
        [TestCase("Two", true)]
        [TestCase("!one", false)]
        [TestCase("!none", true)]
        [TestCase("one==1", true)]
        [TestCase("Two==1", false)]
        [TestCase("Two!=1", true)]
        [TestCase("Two!=2", false)]
        [TestCase("one<2", true)]
        [TestCase("Two<2", false)]
        [TestCase("Two>1", true)]
        [TestCase("one>1", false)]
        [TestCase("one&&Two", true)]
        [TestCase("one&&none", false)]
        [TestCase("none||one", true)]
        [TestCase("none||nothing", false)]
        [TestCase("one && !none", true)]
        [TestCase("!one && Two", false)]
        [TestCase("one&&(!none)", true)]
        [TestCase("(!none)&&(!nothing)&&(!one)", false)]
        [TestCase("((one==1)&&((Two==1)||(Two==2)))", true)]
        [TestCase("(((none==1)||(one>1))||((Two==2)&&(none==0)))", true)]
        [TestCase("((none)||(one))", true)]
        [TestCase("half", true)]
        [TestCase("half==1", true)]
        [TestCase("less", false)]
        public void SaysWhetherAThingIsThere(string condition, bool isThere) =>
            Assert.That(IsThere(condition, Number), Is.EqualTo(isThere));

        [TestCase("@one")]
        [TestCase("one&&@one")]
        [TestCase("(one")]
        [TestCase("one&&")]
        public void OneThatCannotBeReadIsNotMet(string condition) =>
            Assert.That(IsThere(condition, Number), Is.False);

        [TestCase("one two")]
        [TestCase("one) two")]
        [TestCase("one)")]
        [TestCase("one ==")]
        [TestCase("one = 1")]
        [TestCase("one & two")]
        [TestCase("!")]
        [TestCase("()")]
        public void WhatIsNotReadToItsEndIsNotMet(string condition) =>
            Assert.That(IsThere(condition, _ => 1f), Is.False);

        [Test]
        public void ANameIsAskedForAsItIsWritten()
        {
            string asked = null;
            IsThere("MET_the_2nd_clerk", name =>
            {
                asked = name;
                return 0f;
            });

            Assert.That(asked, Is.EqualTo("MET_the_2nd_clerk").IgnoreCase);
        }

        [Test]
        public void WithoutAStoryAllVariablesAreZero()
        {
            Assert.That(IsThere("one", null), Is.False);
            Assert.That(IsThere("!one", null), Is.True);
        }

        [Test]
        public void WhoComesAfterMovesUp()
        {
            WrittenMap map = new WrittenMap()
                .With("classname", "func_wall", "model", "*1", "spawncondition", "none").With("classname", "coin");

            Level level = LevelsUnderTest.Create(MadeUpTable.Few(), new MadeUpLights())
                .Enter(map, new Arrival { Variable = Number });

            Assert.That(level.Find(2).Words["classname"], Is.EqualTo("coin"));
        }

        private static float Number(string name) => name.ToLowerInvariant() switch
        {
            "one" => 1f,
            "two" => 2f,
            "half" => 0.5f,
            "less" => 0.4f,
            _ => 0f,
        };

        private static bool IsThere(string condition, Func<string, float> variable) =>
            LevelsUnderTest.Create(MadeUpTable.Few(), new MadeUpLights())
                .Enter(
                    new WrittenMap().With("classname", "crate", "spawncondition", condition),
                    new Arrival { Variable = variable })
                .Find(2) != null;
    }
}

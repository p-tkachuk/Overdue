using System;
using System.Numerics;
using NUnit.Framework;
using Overdue.Levels;

namespace Overdue.Tests
{
    /// <summary>What somebody shows who was asked for something.</summary>
    public sealed class AskedTests
    {
        // Two frames of a fiftieth of a second. Nobody sees whether the first one counts, or the last.
        private const float FRAMES = 0.045f;

        private MadeUpStage stage;
        private Entity clerk;

        [SetUp]
        public void SetUp()
        {
            stage = new MadeUpStage();
            clerk = stage.Clerk();
            stage.Pass(0.24f);
        }

        [Test]
        public void OnceIsPlayedToItsEndAndThenHisOwnIsLooped()
        {
            clerk.Animation.Ask(new Act("talk_a", ActKind.Once));
            Assert.That(TimeUntil(() => clerk.Animation.Finished == 1), Is.EqualTo(0.7f).Within(FRAMES));
            Assert.That(clerk.Animation.Asked, Is.Empty);
            Assert.That(clerk.Animation.IsAsked, Is.True);
            stage.Pass(0.12f);
            stage.Pass(2f, () => Assert.That(stage.NameOf(clerk), Is.EqualTo("amb_a")));
        }

        [Test]
        public void ItGoesFromTheFirstFrameToTheLast()
        {
            clerk.Animation.Ask(new Act("talk_a", ActKind.Once));
            stage.Pass(0.1f);
            for (float passed = 0.12f; passed < 0.68f; passed += 0.02f)
            {
                stage.Pass(0.02f);
                Assert.That(stage.NameOf(clerk), Is.EqualTo("talk_a"));
                Assert.That(stage.PlaceIn(clerk), Is.EqualTo(passed * 10f - 1f).Within(0.45f));
            }
        }

        [Test]
        public void HeGoesOverInATenthOfASecond()
        {
            clerk.Animation.Ask(new Act("talk_a", ActKind.Once));
            stage.Pass(0.1f, () =>
            {
                (string name, string next) = stage.NamesOf(clerk);
                Assert.That(name, Is.EqualTo("amb_a").Or.EqualTo("talk_a"));
                Assert.That(next, Is.EqualTo("talk_a"));
                Assert.That(clerk.Look.Moment.Next, Is.LessThanOrEqualTo(stage.ClerksModel["talk_a"].First + 1));
            });
        }

        // At the second rate each of them ends well within a frame of the program.
        [TestCase(37)]
        [TestCase(21)]
        public void SeveralFollowWithoutAPause(int rate)
        {
            stage.Rate = rate;
            clerk.Animation.Ask(new Act("talk_a", ActKind.Once));
            clerk.Animation.Ask(new Act("walk_a", ActKind.Once, false));
            clerk.Animation.Ask(new Act("talk_a", ActKind.Once, false));
            clerk.Animation.Ask(new Act("wave_a", ActKind.Once, false));
            clerk.Animation.Ask(new Act("talk_b", ActKind.Once, false));
            Assert.That(TimeUntil(() => clerk.Animation.Finished == 5), Is.EqualTo(3.1f).Within(0.06f));
        }

        [Test]
        public void ALoopGoesOnForGoodAndWhatWaitsWaits()
        {
            clerk.Animation.Ask(new Act("talk_b", ActKind.Loop));
            clerk.Animation.Ask(new Act("talk_a", ActKind.Once, false));
            stage.Pass(0.5f);
            float start = stage.PlaceIn(clerk);
            stage.Pass(4f, () => Assert.That(stage.NameOf(clerk), Is.EqualTo("talk_b")));
            float off = Math.Abs(stage.PlaceIn(clerk) - start);
            Assert.That(Math.Min(off, 4f - off), Is.LessThan(0.3f), "ten rounds of four frames");
            Assert.That(clerk.Animation.Finished, Is.Zero);
        }

        [Test]
        public void AtOnceBreaksOffWhatIsPlayed()
        {
            clerk.Animation.Ask(new Act("walk_a", ActKind.Once));
            clerk.Animation.Ask(new Act("talk_b", ActKind.Once, false));
            stage.Pass(0.3f);
            clerk.Animation.Ask(new Act("talk_a", ActKind.Loop));
            stage.Pass(0.12f);
            stage.Pass(3f, () => Assert.That(stage.NameOf(clerk), Is.EqualTo("talk_a")));
            Assert.That(clerk.Animation.Finished, Is.EqualTo(1));
        }

        [Test]
        public void WhatIsHeldKeepsItsLastFrame()
        {
            clerk.Animation.Ask(new Act("talk_a", ActKind.Hold));
            clerk.Animation.Ask(new Act("talk_b", ActKind.Once, false));
            stage.Pass(0.4f);
            Assert.That(stage.PlaceIn(clerk), Is.EqualTo(3f).Within(0.45f));
            stage.Pass(0.32f);
            int last = stage.ClerksModel["talk_a"].First + 6;
            stage.Pass(2f, () => Assert.That(stage.ShowsJust(clerk, last), Is.True));
            Assert.That(clerk.Animation.Finished, Is.Zero);
        }

        [TestCase("talk_a", 3)]
        [TestCase("talk_a", 0)]
        [TestCase("talk_a", 8, Description = "The second frame of what comes next in the model")]
        public void AFrameIsShownAtOnceAndKept(string name, int frame)
        {
            clerk.Animation.Ask(new Act(name, ActKind.Frame, frame: frame));
            clerk.Animation.Ask(new Act("walk_a", ActKind.Once, false));
            int shown = stage.ClerksModel[name].First + frame;
            stage.Pass(1f, () => Assert.That(stage.ShowsJust(clerk, shown), Is.True));
        }

        [TestCase(11, 11)]
        [TestCase(1000, 0)]
        public void AFrameOfTheModelIsCountedFromItsFirst(int asked, int shown)
        {
            clerk.Animation.Ask(new Act(null, ActKind.Frame, frame: asked));
            stage.Pass(0.5f, () => Assert.That(stage.ShowsJust(clerk, shown), Is.True));
        }

        [Test]
        public void AfterAFrameSomethingElseCanBePlayed()
        {
            clerk.Animation.Ask(new Act("talk_a", ActKind.Frame, frame: 3));
            stage.Pass(0.5f);
            clerk.Animation.Ask(new Act("walk_a", ActKind.Once));
            Assert.That(TimeUntil(() => clerk.Animation.Finished == 1), Is.EqualTo(1.2f).Within(FRAMES));
        }

        [Test]
        public void TheSameOnceMoreBeginsAnew()
        {
            clerk.Animation.Ask(new Act("talk_a", ActKind.Once));
            stage.Pass(0.5f);
            clerk.Animation.Ask(new Act("talk_a", ActKind.Once));
            Assert.That(TimeUntil(() => clerk.Animation.Finished == 2), Is.EqualTo(0.7f).Within(FRAMES));
        }

        [Test]
        public void OfSeveralAtOnceOnlyTheLastCounts()
        {
            clerk.Animation.Ask(new Act("walk_a", ActKind.Loop));
            clerk.Animation.Ask(new Act("talk_b", ActKind.Once));
            clerk.Animation.Ask(new Act("talk_a", ActKind.Loop));
            stage.Pass(0.12f);
            stage.Pass(1f, () => Assert.That(stage.NameOf(clerk), Is.EqualTo("talk_a")));
        }

        [Test]
        public void HisOwnCanBeAnotherWithoutBeingSeen()
        {
            clerk.Animation.Ask(new Act("talk_a", ActKind.Once));
            stage.Pass(1f);
            clerk.Animation.Own = "talk_b";
            stage.Pass(2f, () => Assert.That(stage.NameOf(clerk), Is.EqualTo("amb_a")));
            clerk.Animation.Ask(new Act("talk_a", ActKind.Once, false));
            stage.Pass(0.12f);
            Assert.That(stage.NameOf(clerk), Is.EqualTo("talk_a"), "nothing has to be waited for");
            stage.Pass(0.75f);
            stage.Pass(1f, () => Assert.That(stage.NameOf(clerk), Is.EqualTo("talk_b")));
        }

        [Test]
        public void WhatTheModelDoesNotHaveIsOverAtOnce()
        {
            clerk.Animation.Ask(new Act("fly_a", ActKind.Loop));
            clerk.Animation.Ask(new Act("sing_a", ActKind.Hold, false));
            clerk.Animation.Ask(new Act("talk_a", ActKind.Once, false));
            stage.Pass(0.12f);
            Assert.That(stage.NameOf(clerk), Is.EqualTo("talk_a"));
            Assert.That(clerk.Animation.Asked, Has.Count.EqualTo(1));
            stage.Pass(1f);
            clerk.Animation.Ask(new Act("fly_a", ActKind.Loop));
            stage.Pass(0.12f);
            stage.Pass(1f, () => Assert.That(stage.NameOf(clerk), Is.EqualTo("amb_a")));
        }

        [Test]
        public void WhoCannotDoHisOwnShowsTheFirstFrame()
        {
            Entity still = stage.Clerk("default_anim", "sing_a");
            stage.Pass(1f, () => Assert.That(stage.ShowsJust(still, 0), Is.True));
        }

        [Test]
        public void HowHeMovesDoesNotMatter()
        {
            clerk.Animation.Ask(new Act("talk_a", ActKind.Loop));
            stage.Move(clerk, new Vector3(50f, 0f, 30f), 200f);
            stage.Pass(0.12f);
            stage.Pass(2f, () => Assert.That(stage.NameOf(clerk), Is.EqualTo("talk_a")));
        }

        [Test]
        public void ClearedHeGoesByHowHeMoves()
        {
            clerk.Animation.Ask(new Act("talk_a", ActKind.Loop));
            stage.Pass(0.5f);
            stage.Move(clerk, new Vector3(50f, 0f, 0f));
            stage.Pass(0.5f);
            clerk.Animation.Clear();
            stage.Pass(0.25f);
            stage.Pass(1f, () => Assert.That(stage.NameOf(clerk), Is.EqualTo("walk_a")));
        }

        [Test]
        public void ClearedHeDoesNotRunForAWayThatHeWasCarried()
        {
            clerk.Animation.Ask(new Act("talk_a", ActKind.Loop));
            stage.Pass(0.5f);
            clerk.PutAt(new Vector3(500f, 0f, 0f), Vector3.Zero);
            stage.Pass(0.1f);
            clerk.Animation.Clear();
            stage.Pass(1f, () => Assert.That(stage.NamesOf(clerk).Next, Is.EqualTo("amb_a")));
            Assert.That(stage.NameOf(clerk), Is.EqualTo("amb_a"));
        }

        // How long it takes from now until something is so.
        private float TimeUntil(Func<bool> isSo)
        {
            for (int frame = 1; frame < 1000; frame++)
            {
                stage.Frame(1f / stage.Rate);
                if (isSo())
                {
                    return (float)frame / stage.Rate;
                }
            }

            throw new AssertionException("That never happens.");
        }
    }
}

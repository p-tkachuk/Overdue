using System;
using System.Numerics;
using NUnit.Framework;
using Overdue.Levels;

namespace Overdue.Tests
{
    /// <summary>What somebody who can walk shows, by how he moves.</summary>
    public sealed class GaitTests
    {
        // How far a place in a sequence may be off, in frames: going over to it takes up to one.
        private const float NEAR = 1.2f;

        private MadeUpStage stage;

        [SetUp]
        public void SetUp() => stage = new MadeUpStage();

        [Test]
        public void WhoStandsGoesRoundByTime()
        {
            Entity clerk = stage.Clerk();
            float passed = 0f;
            stage.Pass(4f, () =>
            {
                passed += 0.02f;
                Assert.That(stage.NameOf(clerk), Is.EqualTo("amb_a"));
                AssertPlace(clerk, passed * 10f, 6, NEAR);
            });
        }

        [TestCase(20)]
        [TestCase(37)]
        [TestCase(144)]
        public void OneTurnOfWalkingIsAsFarAsHisGait(int rate)
        {
            stage.Rate = rate;
            Entity clerk = stage.Clerk();
            stage.Move(clerk, new Vector3(45f, 0f, 0f));
            stage.Pass(0.4f);
            Assert.That(stage.NameOf(clerk), Is.EqualTo("walk_a"));
            float start = stage.PlaceIn(clerk);
            stage.Pass(4f, () => Assert.That(stage.NameOf(clerk), Is.EqualTo("walk_a")));
            // 180 units are three turns of 60.
            AssertPlace(clerk, start, 12, 0.5f);
            stage.Pass(1f / 3f);
            AssertPlace(clerk, start + 3f, 12, 0.6f);
        }

        [Test]
        public void ALargerOneTakesLongerTurns()
        {
            Entity clerk = stage.Clerk();
            clerk.Look.Scale = new Vector3(1f, 2f, 1f);
            stage.Move(clerk, new Vector3(0f, 200f, 0f));
            clerk.PutAt(Vector3.Zero, new Vector3(0f, 90f, 0f));
            stage.Pass(0.4f);
            float start = stage.PlaceIn(clerk);
            // Twice his gait of 120 would be running; a turn is 120 units.
            stage.Pass(0.6f, () => Assert.That(stage.NameOf(clerk), Is.EqualTo("walk_a")));
            AssertPlace(clerk, start, 12, 0.5f);
        }

        [Test]
        public void WhoIsFastRuns()
        {
            Entity clerk = stage.Clerk();
            stage.Move(clerk, new Vector3(160f, 0f, 0f));
            stage.Pass(0.4f);
            float start = stage.PlaceIn(clerk);
            stage.Pass(2.5f, () => Assert.That(stage.NameOf(clerk), Is.EqualTo("run_a")));
            // 400 units are two turns of 200.
            AssertPlace(clerk, start, 7, 0.5f);
        }

        [Test]
        public void WhoHasNoRunningSpeedWalksHoweverFast()
        {
            Entity clerk = stage.Add(MadeUpStage.Kind(Nature.Character, runSpeed: 0f), MadeUpStage.CLERK);
            stage.Move(clerk, new Vector3(300f, 0f, 0f));
            stage.Pass(0.4f);
            stage.Pass(1f, () => Assert.That(stage.NameOf(clerk), Is.EqualTo("walk_a")));
        }

        [TestCase(true, "walk_a")]
        [TestCase(false, "amb_a")]
        public void WhoHasToRunAndHasNoMovementForItWalksIfThePlayerWantsIt(bool isMended, string expected)
        {
            stage.Choices.MendsQuests = isMended;
            (Entity miner, _) = stage.With(MadeUpStage.Kind(Nature.Character), ("amb_a", 6), ("walk_a", 12));
            stage.Move(miner, new Vector3(160f, 0f, 0f));
            stage.Pass(0.4f);
            stage.Pass(1f, () => Assert.That(stage.NameOf(miner), Is.EqualTo(expected)));
        }

        [Test]
        public void WhoHardlyMovesStands()
        {
            Entity clerk = stage.Clerk();
            stage.Move(clerk, new Vector3(5f, 0f, 0f));
            stage.Pass(1f, () => Assert.That(stage.NameOf(clerk), Is.EqualTo("amb_a")));
            AssertPlace(clerk, 10f, 6, NEAR);
        }

        [TestCase(0f, "walk_a")]
        [TestCase(60f, "walk_a")]
        [TestCase(120f, "walk_b")]
        [TestCase(180f, "walk_b")]
        [TestCase(-150f, "walk_b")]
        public void BackwardsIsAnotherWalk(float yaw, string shown)
        {
            Entity clerk = stage.Clerk();
            clerk.PutAt(Vector3.Zero, new Vector3(0f, yaw, 0f));
            stage.Move(clerk, new Vector3(50f, 0f, 0f));
            stage.Pass(0.4f);
            stage.Pass(1f, () => Assert.That(stage.NameOf(clerk), Is.EqualTo(shown)));
        }

        [Test]
        public void TheMapCanNameAnotherWalk()
        {
            Entity clerk = stage.Clerk("default_walk", "c");
            stage.Move(clerk, new Vector3(50f, 0f, 0f));
            stage.Pass(0.4f);
            Assert.That(stage.NameOf(clerk), Is.EqualTo("walk_c"));
        }

        [TestCase(250f, 50)]
        [TestCase(-250f, 50)]
        [TestCase(250f, 200)]
        [TestCase(140f, 20)]
        public void WhoTurnsOnTheSpotShowsOneTurnBothWays(float degrees, int rate)
        {
            stage.Rate = rate;
            Entity clerk = stage.Clerk();
            stage.Move(clerk, Vector3.Zero, degrees);
            stage.Pass(0.35f);
            float start = stage.PlaceIn(clerk);
            stage.Pass(1f, () => Assert.That(stage.NameOf(clerk), Is.EqualTo("turn_l")));
            AssertPlace(clerk, start, 5, 0.5f);
        }

        [Test]
        public void WhoHardlyTurnsStands()
        {
            stage.Rate = 25;
            Entity clerk = stage.Clerk();
            stage.Move(clerk, Vector3.Zero, 12f);
            stage.Pass(1f, () => Assert.That(stage.NameOf(clerk), Is.EqualTo("amb_a")));
        }

        [Test]
        public void ATurnPastTheHalfCircleIsNoLargerOne()
        {
            stage.Rate = 25;
            Entity clerk = stage.Clerk();
            clerk.PutAt(Vector3.Zero, new Vector3(0f, 179f, 0f));
            stage.Pass(0.25f);
            clerk.PutAt(Vector3.Zero, new Vector3(0f, -180.5f, 0f));
            stage.Pass(0.5f, () => Assert.That(stage.NameOf(clerk), Is.EqualTo("amb_a")));
        }

        [Test]
        public void WhoComesToAStopStandsFromTheFirstFrame()
        {
            Entity clerk = stage.Clerk();
            stage.Move(clerk, new Vector3(50f, 0f, 0f));
            stage.Pass(1.5f);
            stage.Move(clerk, Vector3.Zero);
            stage.Pass(0.4f);
            Assert.That(stage.NameOf(clerk), Is.EqualTo("amb_a"));
            AssertPlace(clerk, 2.8f, 6, 1.7f);
        }

        [Test]
        public void AnotherOwnOfOneWhoStandsIsSeenAtOnce()
        {
            Entity clerk = stage.Clerk();
            stage.Pass(0.35f);
            clerk.Animation.Own = "talk_b";
            stage.Pass(0.14f);
            stage.Pass(1f, () => Assert.That(stage.NameOf(clerk), Is.EqualTo("talk_b")));
        }

        [Test]
        public void GoingOverShowsNothingElse()
        {
            Entity clerk = stage.Clerk();
            stage.Pass(0.3f);
            stage.Move(clerk, new Vector3(50f, 0f, 0f));
            int changing = 0;
            stage.Pass(1f, () =>
            {
                (string name, string next) = stage.NamesOf(clerk);
                Assert.That(name, Is.EqualTo("amb_a").Or.EqualTo("walk_a"));
                Assert.That(next, Is.EqualTo("amb_a").Or.EqualTo("walk_a"));
                changing += name != next ? 1 : 0;
            });
            Assert.That(changing, Is.LessThanOrEqualTo(6), "frames of a fiftieth of a second");
            Assert.That(stage.NameOf(clerk), Is.EqualTo("walk_a"));
        }

        [Test]
        public void SomeHaveAWalkThatBeginsAndNeverEnds()
        {
            (Entity suit, _) = stage.With(
                MadeUpStage.Kind(Nature.Character), ("a2w_a", 11), ("amb_a", 5), ("walk_a", 12), ("walk_b", 6));
            stage.Pass(0.4f);
            stage.Move(suit, new Vector3(50f, 0f, 0f));
            stage.Pass(0.4f);
            float start = stage.PlaceIn(suit);
            // 100 units are 5 thirds of a turn of walking, and 10.83 of these turns.
            stage.Pass(2f, () => Assert.That(stage.NameOf(suit), Is.EqualTo("a2w_a")));
            AssertPlace(suit, start + 0.8333f * 11f, 11, 1.5f);
        }

        [Test]
        public void ThatWalkAlsoComesAfterATurnOnTheSpot()
        {
            (Entity suit, _) = stage.With(
                MadeUpStage.Kind(Nature.Character), ("a2w_a", 11), ("amb_a", 5), ("turn_l", 5), ("walk_a", 12));
            stage.Move(suit, Vector3.Zero, 250f);
            stage.Pass(0.4f);
            Assert.That(stage.NameOf(suit), Is.EqualTo("turn_l"));
            stage.Move(suit, new Vector3(50f, 0f, 0f));
            stage.Pass(0.4f);
            stage.Pass(1f, () => Assert.That(stage.NameOf(suit), Is.EqualTo("a2w_a")));
        }

        [Test]
        public void ThatWalkAlsoComesAfterARunThatHisModelHasNot()
        {
            (Entity suit, _) = stage.With(
                MadeUpStage.Kind(Nature.Character), ("a2w_a", 11), ("amb_a", 5), ("walk_a", 12));
            stage.Move(suit, new Vector3(250f, 0f, 0f));
            stage.Pass(1f);
            Assert.That(stage.NameOf(suit), Is.EqualTo("amb_a"));
            stage.Move(suit, new Vector3(50f, 0f, 0f));
            stage.Pass(0.4f);
            stage.Pass(1f, () => Assert.That(stage.NameOf(suit), Is.EqualTo("a2w_a")));
        }

        [Test]
        public void HisOwnBeginsWithItsFirstFrameHoweverFastHeWas()
        {
            // He walks, is much farther on in a single frame, and stands. His model has no run.
            (Entity one, _) = stage.With(MadeUpStage.Kind(Nature.Character), ("amb_a", 40), ("walk_a", 12));
            for (int frame = 0; frame < 50; frame++)
            {
                one.StepTo(one.Place + new Vector3(1f, 0f, 0f), Vector3.Zero);
                stage.Frame(0.02f);
            }

            one.StepTo(one.Place + new Vector3(20f, 0f, 0f), Vector3.Zero);
            stage.Frame(0.02f);
            stage.Pass(0.4f);
            Assert.That(stage.NameOf(one), Is.EqualTo("amb_a"));
            Assert.That(stage.PlaceIn(one), Is.EqualTo(3.4f).Within(1.1f));
        }

        [Test]
        public void ThePlayersCharacterIsPutWhereHeWalks()
        {
            Entity leader = stage.Clerk();
            stage.Pass(0.2f);
            float start = 0f;
            for (int frame = 0; frame < 100; frame++)
            {
                leader.StepTo(leader.Place + new Vector3(1f, 0f, 0f), Vector3.Zero);
                stage.Frame(0.02f);
                if (frame == 20)
                {
                    start = stage.PlaceIn(leader);
                }
                else if (frame > 20)
                {
                    Assert.That(stage.NameOf(leader), Is.EqualTo("walk_a"));
                }

                if (frame == 80)
                {
                    AssertPlace(leader, start, 12, 0.5f);
                }
            }
        }

        [Test]
        public void NothingGoesOnWhileTheTimeStandsStill()
        {
            Entity clerk = stage.Clerk();
            stage.Pass(0.33f);
            Models.Moment before = clerk.Look.Moment;
            for (int frame = 0; frame < 20; frame++)
            {
                stage.Frame(0.02f, true);
            }

            Assert.That(clerk.Look.Moment, Is.EqualTo(before));
        }

        private void AssertPlace(Entity who, float expected, int count, float near)
        {
            float place = stage.PlaceIn(who);
            float off = Math.Abs(place - (expected % count + count) % count);
            Assert.That(Math.Min(off, count - off), Is.LessThanOrEqualTo(near), $"{place}, not {expected}");
        }
    }
}

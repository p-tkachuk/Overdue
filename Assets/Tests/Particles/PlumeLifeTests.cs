using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using NUnit.Framework;
using Overdue.Levels;
using Overdue.Showing;

namespace Overdue.Tests
{
    /// <summary>How plumes begin, go on and end.</summary>
    public sealed class PlumeLifeTests
    {
        // 50 a second, each for half a second: 25 at once.
        private static readonly string[] STEADY = { "generator : a", "flow : 1000 : 0 : 50", "alpha : 500 : 0 : 255" };

        // Three at once, for half a second.
        private static readonly string[] ONCE =
        {
            "generator : a", "genloop : 1", "burst : 0 : 0 : 3", "flow : 100 : 0 : 0", "alpha : 500 : 0 : 255",
        };

        private ParticleStage stage;

        [SetUp]
        public void SetUp()
        {
            stage = new ParticleStage();
            stage.Files.AddScript("once", ONCE);
        }

        [Test]
        public void ItTellsForHowLongItHasStreamed()
        {
            Plume plume = stage.Stream(STEADY).Plumes[0];
            Assert.That(plume.Seconds, Is.Zero);
            stage.Pass(0.75f);
            Assert.That(plume.Seconds, Is.EqualTo(0.75f).Within(0.001f));
        }

        [Test]
        public void OneThatHasEndedByItselfLeavesTheList()
        {
            Entity entity = stage.Stream(ONCE);
            stage.Pass(0.45f);
            Assert.That(stage.Seen.Count, Is.EqualTo(3));
            Assert.That(entity.Plumes.Count, Is.EqualTo(1), "while something flies");
            stage.Pass(0.1f);
            Assert.That(stage.Seen, Is.Empty);
            Assert.That(entity.Plumes, Is.Empty);
        }

        [Test]
        public void WhatIsStoppedLeavesTheListAtOnceAndGoesOnToItsEnd()
        {
            Entity entity = stage.Stream(STEADY);
            stage.Pass(1f);
            Assert.That(stage.Seen.Count, Is.EqualTo(25).Within(1));
            stage.Particles.Stop(entity, 1);
            Assert.That(entity.Plumes, Is.Empty);
            stage.Pass(0.25f);
            Assert.That(stage.Seen.Count, Is.EqualTo(12).Within(2));
            stage.Pass(0.27f);
            Assert.That(stage.Seen, Is.Empty);
        }

        [Test]
        public void WhatIsStoppedStaysWhereItWasAlsoWhenTheEntityMovesOrIsHidden()
        {
            Entity entity = stage.Stream(STEADY.Append("genfollow : 1").ToArray());
            entity.PutAt(new Vector3(0f, 70f, 0f), Vector3.Zero);
            stage.Pass(1f);
            ParticleStage.AssertNear(ParticleStage.MiddleOf(stage.Seen[0]), new Vector3(0f, 70f, 0f));
            stage.Particles.Stop(entity);
            entity.PutAt(new Vector3(500f, 0f, 0f), Vector3.Zero);
            stage.Pass(0.1f);
            ParticleStage.AssertNear(ParticleStage.MiddleOf(stage.Seen[0]), new Vector3(0f, 70f, 0f));
            Assert.That(stage.Seen[0].At, Is.EqualTo(new Vector3(0f, 70f, 0f)));
            entity.Look.IsHidden = true;
            stage.Pass(0.15f);
            Assert.That(stage.Seen.Count, Is.EqualTo(12).Within(2));
        }

        [Test]
        public void WhatIsStoppedWhileItIsHiddenGoesOnWhereItWasLastSeen()
        {
            Entity entity = stage.Stream(STEADY.Append("genfollow : 1").ToArray());
            entity.PutAt(new Vector3(0f, 70f, 0f), Vector3.Zero);
            stage.Pass(1f);
            entity.Look.IsHidden = true;
            stage.Pass(0.3f);
            entity.PutAt(new Vector3(500f, 0f, 0f), Vector3.Zero);
            stage.Pass(0.3f);
            Assert.That(stage.Seen, Is.Empty);
            stage.Particles.Stop(entity);
            stage.Pass(0.01f);
            Assert.That(stage.Seen.Count, Is.EqualTo(24).Within(1), "it stood still for so long");
            ParticleStage.AssertNear(ParticleStage.MiddleOf(stage.Seen[0]), new Vector3(0f, 70f, 0f));
            Assert.That(stage.Seen[0].At, Is.EqualTo(new Vector3(0f, 70f, 0f)));
            stage.Pass(0.24f);
            Assert.That(stage.Seen.Count, Is.EqualTo(12).Within(2));
        }

        [Test]
        public void WhatIsStoppedIsGoneOnceItsFlickerHidesAllOfIt()
        {
            Entity entity = stage.Stream(STEADY.Append("genflicker : 50 : 1").ToArray());
            stage.Pass(1f);
            stage.Particles.Stop(entity);
            var seen = new List<bool>();
            stage.Pass(0.4f, 0.01f, () => seen.Add(stage.Seen.Count > 0));
            Assert.That(seen.SkipWhile(isSeen => isSeen), Is.Not.Empty.And.All.False);
        }

        [TestCase("flow : 1000 : 0 : 50")]
        [TestCase("alpha : 500 : 0 : 255")]
        public void AGeneratorWithoutALifeOrACycleHasFinished(string only)
        {
            Entity entity = stage.Stream(ONCE.Concat(new[] { "generator : b", only }).ToArray());
            stage.Pass(0.45f);
            Assert.That(stage.Seen.Count, Is.EqualTo(3));
            stage.Pass(0.1f);
            Assert.That(entity.Plumes, Is.Empty);
        }

        [Test]
        public void ANumberStopsAllThatHaveItAndNoOther()
        {
            Entity entity = stage.Stream(STEADY);
            Entity other = stage.Add("prop_chimney", Vector3.Zero);
            stage.Particles.Start(entity, new Plume("smoke", null, 2));
            stage.Particles.Start(entity, new Plume("smoke", null, 1));
            stage.Particles.Start(other, new Plume("smoke", null, 1));
            stage.Particles.Stop(entity, 1);
            Assert.That(entity.Plumes.Single().Number, Is.EqualTo(2));
            Assert.That(other.Plumes.Count, Is.EqualTo(1));
            stage.Particles.Stop(entity, 7);
            Assert.That(entity.Plumes.Count, Is.EqualTo(1));
            stage.Particles.Start(entity, new Plume("smoke", null, 3));
            stage.Particles.Stop(entity);
            Assert.That(entity.Plumes, Is.Empty);
        }

        [Test]
        public void HurryLetsTimePassAtOnce()
        {
            Entity entity = stage.Stream(STEADY);
            stage.Particles.Start(entity, new Plume("smoke", null, 2));
            stage.Frame(0.001f);
            Assert.That(stage.Seen, Is.Empty);
            stage.Particles.Hurry(entity, 2, 60f);
            stage.Frame(0.001f);
            Assert.That(stage.Seen.Count, Is.EqualTo(25).Within(1));
            Assert.That(entity.Plumes[0].Seconds, Is.LessThan(1f));
            Assert.That(entity.Plumes[1].Seconds, Is.EqualTo(60f).Within(0.01f));
            stage.Particles.Hurry(entity, 0, 1f);
            stage.Frame(0.001f);
            Assert.That(stage.Seen.Count, Is.EqualTo(50).Within(2), "0 is all of them");
        }

        [Test]
        public void OneOfASaveLooksAsIfItHadStreamedAllTheTime()
        {
            stage.Files.AddScript("smoke", STEADY);
            Entity entity = stage.Add("prop_chimney", Vector3.Zero);
            var plume = new Plume("smoke", null, 4) { Seconds = 12.3f };
            entity.Plumes = new List<Plume> { plume };
            stage.Frame(0.001f);
            Assert.That(stage.Seen.Count, Is.EqualTo(25).Within(1));
            Assert.That(plume.Seconds, Is.EqualTo(12.301f).Within(0.001f));
        }

        [Test]
        public void AFrameWithoutTimeShowsTheSame()
        {
            stage.Stream(STEADY.Append("initvel : 0 : 0 : 10 : 50").Append("genflicker : 50 : 0").ToArray());
            stage.Pass(1f);
            Patch[] before = stage.Seen.ToArray();
            Assert.That(before.Length, Is.GreaterThan(5));
            stage.Pass(0f);
            Patch[] after = stage.Frame().ToArray();
            Assert.That(after.Select(PlaceOf), Is.EqualTo(before.Select(PlaceOf)));
            stage.Eye = new Eye(new Vector3(0f, -500f, 0f), new Vector3(0f, 90f, 0f), 90f);
            stage.Frame();
            Assert.That(stage.Seen.Count, Is.EqualTo(before.Length));
            ParticleStage.AssertNear(ParticleStage.RightOf(stage.Seen[0]), Vector3.UnitX);
        }

        [Test]
        public void AHiddenOneStandsStillAndIsNotSeen()
        {
            Entity entity = stage.Stream(ONCE);
            stage.Pass(0.3f);
            entity.Look.IsHidden = true;
            stage.Pass(2f);
            Assert.That(stage.Seen, Is.Empty);
            Assert.That(entity.Plumes[0].Seconds, Is.EqualTo(0.3f).Within(0.001f));
            entity.Look.IsHidden = false;
            stage.Pass(0.15f);
            Assert.That(stage.Seen.Count, Is.EqualTo(3));
            stage.Pass(0.1f);
            Assert.That(stage.Seen, Is.Empty);
        }

        [Test]
        public void OfOneWhoHasLeftWhatFliesGoesOnToItsEnd()
        {
            Entity entity = stage.Stream(STEADY);
            entity.PutAt(new Vector3(0f, 70f, 0f), Vector3.Zero);
            stage.Pass(1f);
            stage.Level.Remove(entity);
            stage.Pass(0.25f);
            Assert.That(stage.Seen.Count, Is.EqualTo(12).Within(2));
            ParticleStage.AssertNear(ParticleStage.MiddleOf(stage.Seen[0]), new Vector3(0f, 70f, 0f));
            stage.Pass(0.27f);
            Assert.That(stage.Seen, Is.Empty);
        }

        [Test]
        public void NothingIsLeftOfTheLevelBefore()
        {
            stage.Stream(STEADY);
            stage.Pass(0.5f);
            stage.Particles.Leave();
            stage.Frame(0.01f);
            Assert.That(stage.Seen, Is.Empty);
            stage.BeginLevel();
            stage.Pass(0.1f);
            Assert.That(stage.Seen, Is.Empty);
        }

        [Test]
        public void NothingIsLeftOfTheSpraysBefore()
        {
            for (int level = 0; level < 2; level++)
            {
                stage.Frame(0.01f);
                Assert.That(stage.Seen, Is.Empty);
                stage.Spray(new SprayDigits { Pause = 0, Loss = 1, Number = 10 });
                stage.Spray(new SprayDigits { Pause = 0, Loss = 1, Number = 10 });
                stage.Pass(1.5f);
                Assert.That(stage.Seen.Count, Is.EqualTo(1024), "each level has all the room");
                stage.BeginLevel();
            }
        }

        [Test]
        public void WhatIsThereAlreadyStaysInTheList()
        {
            stage.Stream(STEADY);
            stage.Pass(0.5f);
            var patches = new List<Patch> { default };
            stage.Clock.Advance(0f, false, false);
            stage.Particles.Frame(stage.Eye, patches);
            Assert.That(patches[0].Paint, Is.Null);
            Assert.That(patches.Count, Is.EqualTo(stage.Seen.Count + 1));
        }

        private static Vector3 PlaceOf(Patch patch) => ParticleStage.MiddleOf(patch);
    }
}

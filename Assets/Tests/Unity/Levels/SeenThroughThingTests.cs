using NUnit.Framework;
using Overdue.Levels;
using Overdue.Models;
using UnityEngine;
using Vector3 = System.Numerics.Vector3;

namespace Overdue.Tests
{
    /// <summary>Things that are seen through, fade and glow: spec.md, 5.</summary>
    public sealed class SeenThroughThingTests
    {
        private static readonly Vector3 PLACE = new Vector3(50, 0, 0);
        private static readonly Vector3 BEHIND = new Vector3(60, 0, 0);

        private DrawnLevel level;

        [SetUp]
        public void Begin()
        {
            level = new DrawnLevel();
            level.Paint("red", 200, 0, 0);
            level.Paint("half red", 200, 0, 0, 128);
            level.Paint("green", 0, 200, 0);
            level.Paint("dark green", 0, 100, 0);
        }

        [TearDown]
        public void End() => level.Dispose();

        [TestCase(Blend.Mixes, 0.25f, 50, 75)]
        [TestCase(Blend.Mixes, 1f, 200, 0)]
        [TestCase(Blend.Mixes, 7f, 200, 0)]
        [TestCase(Blend.Mixes, 0f, 0, 100)]
        [TestCase(Blend.Mixes, -1f, 0, 100)]
        [TestCase(Blend.Adds, 0.25f, 50, 100)]
        [TestCase(Blend.Adds, 7f, 200, 100)]
        public void AWholeThingCanBeSeenThrough(Blend blend, float alpha, int red, int green)
        {
            level.AddThing(MadeUpModel.Showing("dark green"), BEHIND);
            Set(level.AddThing(MadeUpModel.Showing("red"), PLACE), blend, alpha);
            AssertMiddle(red, green, 0);
        }

        [Test]
        public void ItsAlphaGoesOverThatOfThePictureAndTheCorners()
        {
            var model = new MadeUpModel().Add(
                new Skin(new[] { new Pass("half red") }, false), alphas: new[] { 0.5f, 0.5f, 0.5f, 0.5f });
            Set(level.AddThing(model, PLACE), Blend.Mixes, 0.5f);
            AssertMiddle(25, 0, 0);
        }

        [Test]
        public void TheAlphaTestSeesTheAlphaOfTheThing()
        {
            Entity thing = level.AddThing(
                MadeUpModel.With(new Pass("red", alphaTest: AlphaTest.HalfOrMore)), PLACE);
            Set(thing, Blend.Mixes, 0.6f);
            AssertMiddle(120, 0, 0);
            thing.Look.Alpha = 0.4f;
            AssertMiddle(0, 0, 0);
        }

        [Test]
        public void ItHidesNothingWhateverItsPassesSay()
        {
            Entity first = level.AddThing(MadeUpModel.Showing("red"), PLACE);
            Set(first, Blend.Adds, 0.5f);

            // Glass that is drawn later, as it counts as nearer.
            level.AddThing(new MadeUpModel().Add(new Skin(
                new[] { new Pass("green", Blend.Adds, writesDepth: false) }, true), ahead: 30), new Vector3(40, 0, 0));
            AssertMiddle(100, 200, 0);
        }

        [Test]
        public void AllItsPassesAreBlendedAndDrawnWhereNothingIsNearer()
        {
            level.AddThing(MadeUpModel.Showing("dark green"), BEHIND);
            Entity thing = level.AddThing(new MadeUpModel().Add(new Skin(new[]
            {
                new Pass("red"), new Pass("green", Blend.Multiplies, depthTest: DepthTest.Same, writesDepth: false),
                new Pass("red", depthTest: DepthTest.InFront),
            }, false)), PLACE);
            Set(thing, Blend.Adds, 0.25f);
            AssertMiddle(100, 150, 0);
        }

        [Test]
        public void OfASolidThingTheAlphaDoesNotCount()
        {
            Entity thing = level.AddThing(MadeUpModel.Showing("red"), PLACE);
            thing.Look.Alpha = 0f;
            AssertMiddle(200, 0, 0);
        }

        [TestCase(0f, 0)]
        [TestCase(0.5f, 100)]
        [TestCase(1f, 200)]
        public void APassCanAskForTheAlphaOfASolidThing(float alpha, int red)
        {
            Entity thing = level.AddThing(MadeUpModel.With(
                new Pass("red", Blend.Mixes, writesDepth: false, takesThingsAlpha: true), true), PLACE);
            thing.Look.Alpha = alpha;
            AssertMiddle(red, 0, 0);
        }

        [Test]
        public void ItFadesFromFrameToFrame()
        {
            Entity thing = level.AddThing(MadeUpModel.Showing("red"), PLACE);
            Set(thing, Blend.Mixes, 1f);
            for (int step = 0; step <= 100; step += 10)
            {
                thing.Look.Alpha = step / 100f;
                AssertMiddle(2 * step, 0, 0);
            }

            thing.Look.Blend = Blend.Covers;
            AssertMiddle(200, 0, 0);
        }

        [Test]
        public void WhoIsTooNearIsSeenThrough()
        {
            level.AddThing(MadeUpModel.Showing("dark green"), BEHIND);
            Entity thing = level.AddThing(MadeUpModel.Showing("red"), PLACE);
            for (int round = 0; round < 3; round++)
            {
                level.Shown.Near = new Entity[0];
                AssertMiddle(200, 0, 0);
                level.Shown.Near = new[] { thing };
                AssertMiddle(20, 90, 0);
            }

            Assert.That(thing.Look.Blend, Is.EqualTo(Blend.Covers));
            Assert.That(thing.Look.Alpha, Is.EqualTo(new Look().Alpha));

            // Seen through already, it is never seen more than before.
            Set(thing, Blend.Adds, 0.5f);
            AssertMiddle(20, 90, 0);
            thing.Look.Alpha = 0.05f;
            AssertMiddle(10, 95, 0);
        }

        [Test]
        public void WhoIsUnseenIsLeftOutOfThisPictureAlone()
        {
            level.AddThing(MadeUpModel.Showing("dark green"), BEHIND);
            Entity thing = level.AddThing(MadeUpModel.Showing("red"), PLACE);
            level.Level.Leader = thing;
            level.Shown.Unseen = thing;
            AssertMiddle(0, 100, 0);
            Entity held = level.AddThing(MadeUpModel.Showing("green"), PLACE);
            held.Look.SeenWith = thing;
            AssertMiddle(0, 200, 0);
            held.Look.IsHidden = true;
            level.Shown.Unseen = null;
            AssertMiddle(200, 0, 0);
            Assert.That(thing.Look.IsHidden, Is.False);
        }

        // ---- A skin that is drawn a second time

        [Test]
        public void ASkinIsDrawnAgainWithWhatIsSorted()
        {
            level.AddThing(Twice(), PLACE).Look.Alpha = 1f;

            // Between the two drawings comes what is solid behind it: the first writes depth, so it is not seen.
            level.AddThing(MadeUpModel.Showing("green"), BEHIND);
            AssertMiddle(150, 0, 0);
        }

        [Test]
        public void TheFirstDrawingStaysSolidWhenTheThingIsSeenThrough()
        {
            Set(level.AddThing(Twice(), PLACE), Blend.Adds, 0.5f);

            // The first adds its half without depth, then what is solid behind covers it, and then the second adds.
            level.AddThing(MadeUpModel.Showing("dark green"), BEHIND);
            AssertMiddle(50, 100, 0);
        }

        // ---- What glows

        [Test]
        public void ASeenThroughThingGlowsByBeingDrawnOnceMore()
        {
            Entity thing = level.AddThing(MadeUpModel.Showing("red"), PLACE);
            Set(thing, Blend.Adds, 0.25f);
            thing.Look.Glow = 0.5f;
            AssertMiddle(150, 0, 0);
            thing.Look.Alpha = 0f;
            AssertMiddle(100, 0, 0);
            thing.Look.Glow = 0f;
            AssertMiddle(0, 0, 0);
        }

        [Test]
        public void ASolidThingDoesNotGlow()
        {
            level.AddThing(MadeUpModel.Showing("red"), PLACE).Look.Glow = 0.5f;
            AssertMiddle(200, 0, 0);
        }

        [Test]
        public void ASkinThatIsDrawnAgainGlowsWithoutItsPicture()
        {
            level.Map.LightOn = place => new Vector3(0, 0.4f, 0.8f);
            Entity thing = level.AddThing(Twice(PassLight.Whole), PLACE);
            thing.Look.Glow = 0.5f;

            // What it is itself has no red light, so only the glow is seen: half of the light.
            AssertMiddle(0, 51, 102);
            thing.Look.Glow = 0.25f;
            AssertMiddle(0, 25, 51);
            thing.Look.Glow = 0f;
            AssertMiddle(0, 0, 0);
        }

        // Its first drawing mixes its half and writes depth, and the second does the same by the thing's alpha.
        private static MadeUpModel Twice(PassLight light = PassLight.None) => new MadeUpModel().Add(new Skin(
            new[] { new Pass("half red", Blend.Mixes, light: light) }, false,
            new Skin(new[]
            {
                new Pass("half red", Blend.Mixes, writesDepth: false, light: light, takesThingsAlpha: true),
            }, true)));

        private static void Set(Entity thing, Blend blend, float alpha)
        {
            thing.Look.Blend = blend;
            thing.Look.Alpha = alpha;
        }

        private void AssertMiddle(int red, int green, int blue)
        {
            level.Draw();
            DrawnLevel.AssertColor(level.Middle, red, green, blue);
        }
    }
}

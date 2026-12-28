using System.Numerics;
using NUnit.Framework;
using Overdue.Battles;
using Overdue.Showing;

namespace Overdue.Tests
{
    public class MarkRingTests
    {
        private static readonly Vector3 RED = new Vector3(1f, 0f, 0f);
        private static readonly Vector3 GREEN = new Vector3(0f, 1f, 0f);

        private MarkStage stage;

        [SetUp]
        public void Prepare()
        {
            stage = new MarkStage();
            stage.Choice.Who = stage.Oda;
            stage.Choice.AtIcon(0);
            stage.Settle();
        }

        private Vector3 Middle => MarkStage.Middle(stage.Gnaw);

        private MarkSight Outside(double degrees, float up, float further = 0f) =>
            stage.SeeOutside(Middle, degrees, MarkStage.TO_SIDE + further, up);

        [TestCase(1f, 0.75f)]
        [TestCase(-1f, 0.75f)]
        [TestCase(3f, 0.25f)]
        [TestCase(-3f, 0.25f)]
        [TestCase(5f, 0f)]
        [TestCase(-5f, 0f)]
        public void FromOutsideItIsInOneColourAndFadesToItsRims(float up, float share) =>
            MarkStage.Hold(Outside(9.0, up), RED, MarkStage.ALPHA * share);

        [TestCase(1f, 0.75f)]
        [TestCase(-1f, 0.75f)]
        [TestCase(2f, 0.5f)]
        [TestCase(-3f, 0.25f)]
        public void FromInsideItIsDarkerInTheMiddle(float up, float share) => MarkStage.Hold(
            stage.SeeInside(Middle, 189.0, MarkStage.TO_SIDE, up), RED * (1f - share / 2f), MarkStage.ALPHA * share);

        // From here the line meets the wall lower or higher when it is nearer or farther.
        [TestCase(27.0)]
        [TestCase(99.0)]
        [TestCase(261.0)]
        public void ItHasTwentyFlatSides(double degrees) =>
            MarkStage.Hold(Outside(degrees, 2f), RED, MarkStage.ALPHA * 0.5f);

        [Test]
        public void ACornerIsAtTheAngleOfZero() =>
            MarkStage.Hold(Outside(0.5, 2f, 0.4f), RED, MarkStage.ALPHA * 0.5f);

        // The line goes through the nearer side, on over the middle, and through the farther one.
        [Test]
        public void TheNearerSideLiesOverTheFartherOne()
        {
            Vector3 near = MarkStage.Off(Middle, 9.0, MarkStage.TO_SIDE, 1f);
            Vector3 way = MarkStage.Off(Vector3.Zero, 9.0, 1f);
            float far = MarkStage.ALPHA * 0.75f;
            MarkSight seen = stage.See(near, way * 50f);
            Assert.That(seen.Color.X, Is.EqualTo((1f - 0.75f / 2f) * far * (1f - far) + far).Within(0.004f));
        }

        [Test]
        public void WhatDoesGoodIsMarkedGreen()
        {
            stage.Choice.IsKind = true;
            MarkStage.Hold(Outside(9.0, 1f), GREEN, MarkStage.ALPHA * 0.75f);
        }

        [TestCase(0.1570796, 0.5f)]
        [TestCase(0.3141593, 0.7f)]
        [TestCase(0.6283185, 0.3f)]
        public void ItsAlphaComesAndGoes(double seconds, float alpha)
        {
            stage.Wait(seconds);
            MarkStage.Hold(Outside(9.0, 2f), RED, alpha * 0.5f);
        }

        [Test]
        public void ItStandsStillInAPause()
        {
            stage.Clock.Advance(0.3f, true, true);
            MarkStage.Hold(Outside(9.0, 2f), RED, MarkStage.ALPHA * 0.5f);
        }

        [TestCase(Phase.Opening, false)]
        [TestCase(Phase.Arriving, true)]
        [TestCase(Phase.Fighting, true)]
        [TestCase(Phase.Closing, false)]
        public void ItIsThereWhileItIsFoughtOrTheyWalkThere(Phase phase, bool isThere)
        {
            stage.Battle.Phase = phase;
            MarkStage.Hold(Outside(9.0, 2f), RED, isThere ? MarkStage.ALPHA * 0.5f : 0f);
        }

        [Test]
        public void WithoutAnAimThereIsNone()
        {
            stage.Choice.AimedIcon = -1;
            stage.Choice.Aimed = Aimed.Nowhere;
            MarkStage.HoldNothing(Outside(9.0, 2f));
        }

        [Test]
        public void EveryPieceMixesAndComesBehindAllElse()
        {
            stage.Lay(Vector3.Zero, 2);
            stage.Lay(new Vector3(200f, 0f, 0f), 1);
            stage.Marks.IsNetShown = true;
            stage.Battle.StepClicks = 1;
            stage.Settle();
            Assert.That(stage.Shown.Patches, Is.Not.Empty);
            foreach (Patch patch in stage.Shown.Patches)
            {
                Assert.That(patch.At, Is.EqualTo((Vector3?)stage.Shown.Eye.Place));
                Assert.That(patch.Paint.Blend, Is.EqualTo(PatchBlend.Mixes));
                Assert.That(patch.Paint.Depth, Is.EqualTo(PatchDepth.Before));
                Assert.That(patch.Paint.IsRepeated, Is.False);
                Assert.That(patch.Paint.IsInFog, Is.False);
            }
        }

        [Test]
        public void WhatOthersShowStays()
        {
            stage.Shown.Patches.Clear();
            stage.Shown.Patches.Add(default);
            stage.Marks.Show(stage.Battle, stage.Shown);
            Assert.That(stage.Shown.Patches[0].Paint, Is.Null);
            Assert.That(stage.Shown.Patches.Count, Is.GreaterThan(1));
        }
    }
}

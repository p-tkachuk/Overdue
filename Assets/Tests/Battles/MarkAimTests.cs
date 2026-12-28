using System.Numerics;
using NUnit.Framework;
using Overdue.Battles;

namespace Overdue.Tests
{
    /// <summary>Round whom the marks are, and how one glides from somebody to somebody else.</summary>
    public class MarkAimTests
    {
        private static readonly Vector3 RED = new Vector3(1f, 0f, 0f);

        private MarkStage stage;

        [SetUp]
        public void Prepare()
        {
            stage = new MarkStage();
            stage.Choice.Who = stage.Oda;
        }

        private static Vector3 Middle(Fighter one) => MarkStage.Middle(one);

        // One frame further, and there is a ring round this middle.
        private void HoldRing(Vector3 middle, bool isThere = true)
        {
            MarkSight seen = stage.SeeOutside(middle, 9.0, MarkStage.TO_SIDE, 2f);
            MarkStage.Hold(seen, RED, isThere ? MarkStage.ALPHA * 0.5f : 0f);
        }

        private void HoldCross(Vector3 middle)
        {
            MarkSight seen = stage.See(
                MarkStage.Off(middle, 45.0, 30f, 2f), MarkStage.Off(Vector3.Zero, 135.0, 40f, 90f));
            MarkStage.Hold(seen, RED, MarkStage.ALPHA * 0.5f);
        }

        // It begins at 0, 0 with its top at 0. Gnaw stands at 100, 200 and his top is at 60, the middle 40 lower.
        [Test]
        public void ItGoesSixTenthsOfTheWayInEachFrame()
        {
            stage.Choice.AtIcon(0);
            HoldRing(new Vector3(55f, 125f, -4f));
            HoldRing(new Vector3(79f, 173f, 10.4f));
        }

        [TestCase(Phase.Opening)]
        [TestCase(Phase.Closing)]
        public void ItGlidesOnlyWhileMarksAreThere(Phase phase)
        {
            stage.Choice.AtIcon(0);
            stage.Battle.Phase = phase;
            stage.Settle();
            stage.Battle.Phase = Phase.Fighting;
            HoldRing(new Vector3(55f, 125f, -4f));
        }

        [Test]
        public void TheLengthOfAFrameDoesNotCount()
        {
            stage.Choice.AtIcon(0);
            stage.Frame(0.1f);
            stage.Wait(0.5283185);
            HoldRing(new Vector3(79f, 173f, 10.4f));
        }

        [Test]
        public void ItIsRoundTheOneOfAFaceToo()
        {
            stage.Choice.AtFace(1);
            stage.Settle();
            HoldRing(Middle(stage.Vex));
        }

        [Test]
        public void ItsTopGlidesAndItsSizeDoesNot()
        {
            stage.Nib.Body.Lowest = new Vector3(-10f, -10f, 0f);
            stage.Nib.Body.Highest = new Vector3(10f, 10f, 20f);
            stage.Nib.Body.PutAt(stage.Gnaw.Body.Place, Vector3.Zero);
            stage.Choice.AtIcon(0);
            stage.Settle();
            stage.Choice.AtIcon(1);
            stage.Frame();

            // From 60 its top has gone to 42 and then to 34.8, and the middle is 10 lower.
            Vector3 middle = stage.Gnaw.Body.Place + new Vector3(0f, 0f, 14.8f);
            MarkSight seen = stage.SeeOutside(middle, 9.0, MarkStage.TO_SIDE * 0.565685f, 2f);
            MarkStage.Hold(seen, RED, MarkStage.ALPHA * 0.5f);
        }

        [Test]
        public void ToAnIconItGlidesOnlyWhileSomebodyIsAsked()
        {
            stage.Choice.AtIcon(0);
            stage.Settle();
            stage.Choice.Who = null;
            stage.Choice.AtIcon(1, Aimed.Refused);
            stage.Settle();
            HoldCross(Middle(stage.Gnaw));
        }

        [Test]
        public void ToAFaceItGlidesInAnyCase()
        {
            stage.Choice.Who = null;
            stage.Choice.AtFace(0);
            stage.Settle();
            HoldRing(Middle(stage.Oda));
        }

        [Test]
        public void ItStaysWhereItWasWhenNobodyHasTheIcon()
        {
            stage.Choice.AtIcon(0);
            stage.Settle();
            stage.Choice.AtIcon(2, Aimed.Refused);
            HoldCross(Middle(stage.Gnaw));
        }

        [Test]
        public void ItStaysForOneWithoutABody()
        {
            stage.Choice.AtIcon(0);
            stage.Settle();
            stage.Nib.Body = null;
            stage.Choice.AtIcon(1);
            HoldRing(Middle(stage.Gnaw));
        }

        [Test]
        public void ItGlidesOverFromTheLastOneAlsoFromTheBattleBefore()
        {
            stage.Choice.AtIcon(0);
            stage.Settle();
            stage.Choice.AimedIcon = -1;
            stage.BeginAnother();
            stage.Settle();
            stage.Choice.AtIcon(1);
            HoldRing(Vector3.Lerp(Middle(stage.Gnaw), Middle(stage.Nib), 0.6f));
        }

        [Test]
        public void AWholeSideHasMarksAtOnce()
        {
            stage.Choice.IsWholeSide = true;
            stage.Battle.AimedAt.Add(stage.Gnaw);
            stage.Battle.AimedAt.Add(stage.Nib);
            HoldRing(Middle(stage.Gnaw));
            HoldRing(Middle(stage.Nib));
            HoldRing(Middle(stage.Oda), false);
        }

        [Test]
        public void OneOfAWholeSideWithoutABodyHasNone()
        {
            stage.Choice.IsWholeSide = true;
            stage.Battle.AimedAt.Add(stage.Gnaw);
            stage.Battle.AimedAt.Add(stage.Nib);
            stage.Gnaw.Body = null;
            HoldRing(Middle(stage.Nib));
        }

        [Test]
        public void AWholeSideIsRefusedWithOneOfIt()
        {
            stage.Choice.IsWholeSide = true;
            stage.Battle.AimedAt.Add(stage.Gnaw);
            stage.Battle.AimedAt.Add(stage.Nib);
            stage.Choice.AtIcon(0, Aimed.Refused);
            HoldCross(Middle(stage.Nib));
            stage.Choice.AtFace(0, Aimed.Refused);
            HoldRing(Middle(stage.Nib));
        }

        [Test]
        public void SoIsThePartyWithAFace()
        {
            stage.Choice.IsWholeSide = true;
            stage.Battle.AimedAt.Add(stage.Oda);
            stage.Battle.AimedAt.Add(stage.Vex);
            stage.Choice.AtFace(0, Aimed.Refused);
            HoldCross(Middle(stage.Vex));
            stage.Choice.AtIcon(0, Aimed.Refused);
            HoldRing(Middle(stage.Vex));
        }

        [Test]
        public void AWholeSideOfNobodyHidesTheAimAtOne()
        {
            stage.Choice.AtIcon(0);
            stage.Settle();
            stage.Choice.IsWholeSide = true;
            HoldRing(Middle(stage.Gnaw), false);
        }

        [Test]
        public void UnderAWholeSideItGlidesOn()
        {
            stage.Choice.AtIcon(1);
            stage.Choice.IsWholeSide = true;
            stage.Settle();
            stage.Choice.IsWholeSide = false;
            HoldRing(Middle(stage.Nib));
        }
    }
}

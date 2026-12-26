using System.Collections.Generic;
using System.Numerics;
using NUnit.Framework;
using Overdue.Levels;
using Overdue.Maps;

namespace Overdue.Tests
{
    /// <summary>Whom a name means, and who is near.</summary>
    public sealed class OrderFindTests
    {
        private OrderStage stage;

        [SetUp]
        public void Begin() => stage = new OrderStage();

        private double Answer(string line)
        {
            stage.Say(line);
            return stage.Numbers["found"];
        }

        private static EntityKind Member(string name) => new EntityKind(name, Nature.Member);

        [Test]
        public void ATargetnameComesBeforeASequenceAndTheFirstOfTwoCounts()
        {
            stage.Add("other", Vector3.Zero, "sequence", "Guard");
            Entity guard = stage.Add("guard", Vector3.Zero);
            stage.Add("guard", Vector3.Zero);

            Assert.That(Answer("AI_GetEdictNumber GUARD found"), Is.EqualTo(guard.Number));
        }

        [Test]
        public void ASequenceFindsSomebodyAndTheLeaderToo()
        {
            Entity clerk = stage.Add("clerk", Vector3.Zero, "sequence", "12:0100");

            Assert.That(Answer("AI_GetEdictNumber 12:0100 found"), Is.EqualTo(clerk.Number));
            Assert.That(Answer("AI_GetEdictNumber 7:1 found"), Is.EqualTo(1));
        }

        [TestCase("AI_GetEdictNumber npc found")]
        [TestCase("AI_GetEdictNumber \"\" found")]
        [TestCase("AI_GetEdictNumber 1:1 found")]
        [TestCase("AI_FindEntity found somebody")]
        [TestCase("AI_FindEntity found worldspawn")]
        [TestCase("FindEntBySeq found clerk")]
        [TestCase("FindEntBySeq found \"\"")]
        [TestCase("AI_GrabEntity npc found")]
        public void NobodyIsMinusOne(string line)
        {
            stage.Add("clerk", Vector3.Zero, "sequence", "");
            stage.Add("", Vector3.Zero);

            Assert.That(Answer(line), Is.EqualTo(-1));
        }

        [Test]
        public void AClassIsFoundLastAndOnlyByTheOneCommand()
        {
            Entity npc = stage.Add("clerk", Vector3.Zero);
            Entity named = stage.Add("NPC2", Vector3.Zero, "classname", "npc2");

            Assert.That(Answer("AI_FindEntity found Npc"), Is.EqualTo(npc.Number));
            Assert.That(Answer("AI_FindEntity found npc2"), Is.EqualTo(named.Number));
        }

        [Test]
        public void ANameCanBeAText()
        {
            Entity clerk = stage.Add("clerk", Vector3.Zero, "sequence", "12:0100");
            stage.Texts["which$"] = "12:0100";

            Assert.That(Answer("FindEntBySeq found which$"), Is.EqualTo(clerk.Number));
        }

        [Test]
        public void AMembersShortNameComesFirst()
        {
            stage.Add("ann", Vector3.Zero);
            stage.Add("bob", Vector3.Zero, "classname", "character_bob");
            var words = new Dictionary<string, string> { ["classname"] = "Character_Ann" };
            Entity ann = stage.Add("member", Vector3.Zero, words, Member("character_ann"));

            Assert.That(Answer("AI_GetEdictNumber Ann found"), Is.EqualTo(ann.Number));
            Assert.That(Answer("AI_GetEdictNumber Hero found"), Is.EqualTo(1));
        }

        [Test]
        public void AShortNameIsOneOfMembersAloneAndElseANameLikeAnother()
        {
            Entity crate = stage.Add("ann", Vector3.Zero);
            stage.Add("other", Vector3.Zero, "classname", "character_ann");

            Assert.That(Answer("AI_GetEdictNumber ann found"), Is.EqualTo(crate.Number));
        }

        [Test]
        public void ThePartyIsKnownByItsPlaces()
        {
            Entity first = stage.Add("first", Vector3.Zero, "sequence", "PlayerChar3");
            Entity second = stage.Add("second", Vector3.Zero, "sequence", "PlayerChar2");
            stage.Level.Companions[0] = first;

            Assert.That(Answer("AI_GetEdictNumber PLAYERCHAR0 found"), Is.EqualTo(1));
            Assert.That(Answer("AI_GetEdictNumber PlayerChar1 found"), Is.EqualTo(first.Number));
            Assert.That(Answer("AI_GetEdictNumber PlayerChar2 found"), Is.EqualTo(-1));
            Assert.That(Answer("AI_GetEdictNumber PlayerChar3 found"), Is.EqualTo(-1));
            stage.Level.Companions[1] = second;
            Assert.That(Answer("FindEntBySeq found PlayerChar2"), Is.EqualTo(second.Number));
        }

        [Test]
        public void TheNearestOfAClassIsMeasuredOverTheGroundAndNearerThanTheRadius()
        {
            Entity boat = stage.Add("boat", Vector3.Zero, "classname", "boat");
            stage.Add("far", new Vector3(30f, 0f, 0f), "classname", "crate");
            Entity high = stage.Add("high", new Vector3(0f, 20f, 900f), "classname", "crate");
            stage.Add("same", new Vector3(20f, 0f, 0f), "classname", "crate");

            Assert.That(Answer("AI_GetClosestEntity boat Crate 21 found"), Is.EqualTo(high.Number));
            Assert.That(Answer("AI_GetClosestEntity boat crate 20 found"), Is.EqualTo(-1));
            Assert.That(Answer("AI_GetClosestEntity boat boat 20 found"), Is.EqualTo(boat.Number));
        }

        [Test]
        public void TheNearestToAPointIsMeasuredInSpaceAndAClassCountsAsItIsWritten()
        {
            stage.Add("below", new Vector3(0f, 0f, -50f), "classname", "crate");
            Entity beside = stage.Add("beside", new Vector3(40f, 0f, 0f), "classname", "crate");
            stage.Add("other", Vector3.Zero, "classname", "Crate");

            Assert.That(Answer("Ent_GetSpecificClosestToPoint crate 0 0 0 found"), Is.EqualTo(beside.Number));
            Assert.That(Answer("Ent_GetSpecificClosestToPoint crate 4136 0 0 found"), Is.EqualTo(-1));
            Assert.That(Answer("Ent_GetSpecificClosestToPoint crate 4135 0 0 found"), Is.EqualTo(beside.Number));
        }

        [TestCase(Stops.Zone, true)]
        [TestCase(Stops.Body, true)]
        [TestCase(Stops.Box, false)]
        public void OfAZoneAndABodyTheMiddleOfItsBoxIsNear(Stops stops, bool isMiddle)
        {
            Entity wide = stage.Add("wide", Vector3.Zero, "classname", "zone");
            wide.Lowest = new Vector3(100f, 0f, 0f);
            wide.Highest = new Vector3(300f, 0f, 0f);
            wide.Stops = stops;
            Entity small = stage.Add("small", new Vector3(120f, 0f, 0f), "classname", "zone");

            Assert.That(
                Answer("Ent_GetSpecificClosestToPoint zone 190 0 0 found"),
                Is.EqualTo(isMiddle ? wide.Number : small.Number));
        }

        [Test]
        public void AHandleIsCutToAWholeNumber()
        {
            Entity guard = stage.Add("guard", Vector3.Zero);
            stage.Numbers["half"] = guard.Number + 0.75;

            stage.Say("AI_SetXYZ half 1 2 3");

            Assert.That(guard.Place, Is.EqualTo(new Vector3(1f, 2f, 3f)));
        }

        [TestCase("AI_GetClosestEntity guard worldspawn 9999 found")]
        [TestCase("Ent_GetSpecificClosestToPoint worldspawn 0 0 0 found")]
        public void TheWorldIsNearNobody(string line)
        {
            stage.Add("guard", Vector3.Zero);

            Assert.That(Answer(line), Is.EqualTo(-1));
        }
    }
}

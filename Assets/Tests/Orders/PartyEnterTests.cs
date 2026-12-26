using System.Linq;
using System.Numerics;
using NUnit.Framework;
using Overdue.Levels;
using Overdue.Stories;

namespace Overdue.Tests
{
    /// <summary>Who of the party is there as a level is entered, and where.</summary>
    public sealed class PartyEnterTests
    {
        private static readonly Vector3 BEHIND = new Vector3(96f, 0f, 0f);
        private static readonly Vector3 CORNER = new Vector3(-50f, 60f, 70f);

        [Test]
        public void TheOthersStandBehindTheLeaderFromTheBeginning()
        {
            PartyStage stage = new PartyStage("Boots", "Rho", "PAL").Enter();
            Entity rho = stage.Level.Companions[0], pal = stage.Level.Companions[1];

            Assert.That(stage.InTheLevel, Is.EqualTo("boots rho pal"));
            Assert.That(rho.Place, Is.EqualTo(PartyStage.HOME - BEHIND));
            Assert.That(pal.Place, Is.EqualTo(PartyStage.HOME - BEHIND * 2f));
            Assert.That(rho.PlaceBefore, Is.EqualTo(rho.Place));
            Assert.That(new[] { rho.Stops, pal.Stops }, Is.All.EqualTo(Stops.Nothing));
            Assert.That(stage.Following("rho"), Is.EqualTo("boots 96"));
            Assert.That(stage.Following("pal"), Is.EqualTo("boots 192"));
        }

        [Test]
        public void TheyComeInTheOrderInWhichTheyJoined()
        {
            var stage = new PartyStage("Boots", "Rho", "PAL");
            stage.Members.Lead(stage.Party, "Rho");
            stage.Prepare();

            stage.Enter();

            Assert.That(stage.InTheLevel, Is.EqualTo("rho boots pal"));
            Assert.That(stage.Following("boots"), Is.EqualTo("rho 96"));
            Assert.That(stage.Following("pal"), Is.EqualTo("rho 192"));
        }

        [Test]
        public void InANewLevelTheyAreNotThoseOfTheMap()
        {
            var stage = new PartyStage("Boots", "Rho");
            Entity ofMap = stage.Add("character_rho", CORNER);

            stage.Enter();

            Entity rho = stage.Level.Companions[0];
            Assert.That(rho, Is.Not.SameAs(ofMap));
            Assert.That(stage.Level.Find(ofMap.Number), Is.SameAs(ofMap));
            Assert.That(ofMap.Place, Is.EqualTo(CORNER));
            Assert.That(rho.Words["classname"], Is.EqualTo("character_rho"));
            Assert.That(rho.Words["newscaling"], Is.EqualTo("1"));
            Assert.That(rho.Words["sequence"], Is.EqualTo(PartyMakers.OWN_ENTRY));
        }

        [TestCase("7:77", "7:77")]
        [TestCase(null, "")]
        public void WhoeverIsNotInThePartyWaitsAtHisStart(string entry, string his)
        {
            var stage = new PartyStage("Boots");
            stage.Members.Meet(stage.Party, "Paco");
            Entity start = entry == null
                ? stage.Add("info_party_start", CORNER, "target", "PACO")
                : stage.Add("info_party_start", CORNER, "target", "PACO", "sequence", entry);
            start.PutAt(CORNER, new Vector3(0f, 45f, 0f));

            stage.Enter();

            Entity paco = stage.Who("paco");
            Assert.That(paco.Place, Is.EqualTo(CORNER));
            Assert.That(paco.Angles, Is.EqualTo(new Vector3(0f, 45f, 0f)));
            Assert.That(paco.Words["sequence"], Is.EqualTo(his));
            Assert.That(paco.Words["newscaling"], Is.EqualTo("1"));
            Assert.That(stage.Following("paco"), Is.EqualTo("-"));
            Assert.That(stage.Level.Entities, Has.No.Member(start));
            Assert.That(stage.InTheLevel, Is.EqualTo("boots - -"));
        }

        [Test]
        public void OnlyTheFirstStartOfHisCounts()
        {
            var stage = new PartyStage("Boots", "Rho");
            stage.Members.Meet(stage.Party, "Paco");
            stage.Members.Meet(stage.Party, "Grumpos");
            stage.Add("trigger_multiple", Vector3.Zero, "target", "grumpos");
            stage.Add("info_party_start", CORNER, "target", "paco");
            stage.Add("info_party_start", Vector3.One, "target", "paco");
            stage.Add("info_party_start", Vector3.One, "target", "rho");
            stage.Add("info_party_start", Vector3.One, "target", "stiletto");

            stage.Enter();

            Assert.That(stage.Who("paco").Place, Is.EqualTo(CORNER));
            Assert.That(stage.Who("grumpos"), Is.Null);
            Assert.That(stage.Who("stiletto"), Is.Null);
            Assert.That(stage.Who("rho").Place, Is.EqualTo(PartyStage.HOME - BEHIND));
            Assert.That(
                stage.Level.Entities.Count(one => one.Words["classname"] == "info_party_start"), Is.EqualTo(3));
        }

        [Test]
        public void InALevelOfASaveTheyAreThoseWhoAreThere()
        {
            var stage = new PartyStage("Boots", "Rho", "PAL");
            stage.Prepare(500);
            stage.Add("character_rho", Vector3.One);
            Entity rho = stage.Add("character_rho", CORNER), pal = stage.Add("character_pal", CORNER);
            stage.Add("character_pal", Vector3.One);
            stage.Level.Companions[0] = rho;
            int count = stage.Level.Entities.Count;

            stage.Enter(isNew: false);

            Assert.That(stage.Level.Companions, Is.EqualTo(new[] { rho, pal }));
            Assert.That(stage.Level.Entities.Count, Is.EqualTo(count));
            Assert.That(rho.Place, Is.EqualTo(PartyStage.HOME - BEHIND));
            Assert.That(pal.Place, Is.EqualTo(PartyStage.HOME - BEHIND * 2f));
        }

        [Test]
        public void InALevelOfASaveWhoeverIsMissingIsMadeAndNobodyIsPutAtAStart()
        {
            var stage = new PartyStage("Boots", "Rho");
            stage.Members.Meet(stage.Party, "Paco");
            stage.Prepare(500);
            stage.Add("info_party_start", CORNER, "target", "paco");

            stage.Enter(isNew: false);

            Assert.That(stage.InTheLevel, Is.EqualTo("boots rho -"));
            Assert.That(stage.Who("paco"), Is.Null);
        }

        [Test]
        public void InALevelOfASaveTheLeaderIsNobodyElse()
        {
            var stage = new PartyStage("Rho", "PAL");
            stage.Prepare(500);
            stage.Level.Remove(stage.Level.Leader);
            stage.Level.Leader = stage.Add("character_boots", CORNER);
            stage.Level.Leader.PutAt(CORNER, new Vector3(0f, 90f, 0f));

            stage.Enter(isNew: false);

            Assert.That(stage.InTheLevel, Is.EqualTo("rho pal -"));
            Assert.That(stage.Level.Leader.Place, Is.EqualTo(CORNER));
            Assert.That(stage.Level.Leader.Angles.Y, Is.EqualTo(90f));
            Assert.That(stage.Following("pal"), Is.EqualTo("rho 96"));
            Assert.That(stage.Who("boots"), Is.Null);
        }

        [Test]
        public void ThePartiesThatWaitInASaveAreThereToo()
        {
            var stage = new PartyStage("Boots");
            var here = new WaitingParty(1) { Leader = "Rho", Place = Vector3.One, Yaw = 90f };
            here.Members.Add("PAL");
            here.Members.Add("Rho");
            var missing = new WaitingParty(2) { Leader = "Paco", Place = CORNER, Yaw = 90f };
            missing.Members.Add("Paco");
            stage.Party.Waiting.Add(here);
            stage.Party.Waiting.Add(missing);
            foreach (string name in new[] { "PAL", "Rho", "Paco" })
            {
                stage.Members.Meet(stage.Party, name);
            }

            stage.Prepare(500);
            Entity rho = stage.Add("character_rho", CORNER), pal = stage.Add("character_pal", CORNER);
            stage.Walks.Follow(pal, stage.Level.Leader, 96f);

            stage.Enter(isNew: false);

            Assert.That(rho.Place, Is.EqualTo(CORNER));
            Assert.That(rho.Stops, Is.EqualTo(Stops.Nothing));
            Assert.That(stage.Following("pal"), Is.EqualTo("rho 96"));
            Assert.That(pal.Place, Is.EqualTo(CORNER - BEHIND));
            Assert.That(stage.Who("paco").Place, Is.EqualTo(CORNER));
            Assert.That(stage.Who("paco").Angles.Y, Is.EqualTo(90f));
            Assert.That(stage.Who("paco").Stops, Is.EqualTo(Stops.Nothing));
            Assert.That(stage.InTheLevel, Is.EqualTo("boots - -"));
        }

        [Test]
        public void WithoutALeaderInTheLevelOnlyTheRecordsChange()
        {
            var stage = new PartyStage("Boots", "Rho");
            stage.Level.Leader = null;
            int count = stage.Level.Entities.Count;

            stage.Enter().Say("add_npc_to_party paco", "set_party_leader rho", "remove_npc_from_party boots");
            stage.Frame();
            stage.LineUp();

            Assert.That(stage.InTheParty, Is.EqualTo("Rho* Paco"));
            Assert.That(stage.InTheLevel, Is.EqualTo("- - -"));
            Assert.That(stage.Level.Entities.Count, Is.EqualTo(count));
        }
    }
}

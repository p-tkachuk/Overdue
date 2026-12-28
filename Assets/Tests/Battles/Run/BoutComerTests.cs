using System.Linq;
using NUnit.Framework;
using Overdue.Battles;
using Overdue.Parties;

namespace Overdue.Tests
{
    /// <summary>Who comes into a battle that goes on, and who leaves it for another.</summary>
    public sealed class BoutComerTests
    {
        private const string CORNER = "corner", SCRIPT = "dive";

        [Test]
        public void SomebodyComesByAScript()
        {
            var bout = new BoutBattle();
            bout.Fight();
            Fighter came = null;
            Assert.That(bout.While(() => came = bout.Asks.Bring(bout.Know("Wisp"), CORNER, SCRIPT, null)),
                Is.EqualTo(new[]
                {
                    "drop turns to 31", "monster Wisp 128 without a block", "gauge Wisp True", "Wisp comes by dive",
                }));
            Assert.That(came, Is.SameAs(bout.Battle.Fighters.Last()));
            Assert.That(came.Spot, Is.SameAs(bout.Spot(BoutBattle.FREE)));
            Assert.That(bout.Battle.Stops, Is.EqualTo(1));

            came.Member.Health = 12f;
            Assert.That(bout.While(() => bout.Course.HasCome()),
                Is.EqualTo(new[] { "bring Wisp 128", "drop turns to 31", "go on" }));
            Assert.That(bout.Battle.Stops, Is.Zero);
            Assert.That(came.ToldHealth, Is.EqualTo(12f));
        }

        [Test]
        public void WhoWaitsForHimIsToldInsteadOfTheTurn()
        {
            var bout = new BoutBattle();
            bout.Fight();
            bout.Course.ComesAtOnce = true;
            bout.Battle.Stops = 2;
            Assert.That(bout.While(() => bout.Asks.Bring(
                bout.Know("Wisp"), "31st", SCRIPT, () => bout.Diary.Add($"then {bout.Battle.Stops}"))),
                Does.Contain("then 2").And.Not.Contain("go on"));
            Assert.That(bout.Who("Wisp").Spot, Is.SameAs(bout.Spot(BoutBattle.FREE)));
        }

        [TestCase("nowhere", SCRIPT)]
        [TestCase("Corner", SCRIPT)]
        [TestCase("", SCRIPT)]
        [TestCase("32", SCRIPT)]
        [TestCase("monster1", SCRIPT)]
        [TestCase("monster2", SCRIPT)]
        [TestCase(CORNER, null)]
        [TestCase(CORNER, "")]
        public void NobodyComesToASpotThatIsTakenOrNotThere(string spot, string script)
        {
            var bout = new BoutBattle();
            bout.Words(BoutBattle.START3).Remove("message");
            bout.Fight();
            bout.Who("Blot").Member.Health = 0f;
            int count = bout.Battle.Fighters.Count;
            Assert.That(bout.While(() => Assert.That(
                bout.Asks.Bring(bout.Know("Wisp"), spot, script, () => bout.Diary.Add("then")), Is.Null)).Last(),
                Is.EqualTo("then"));
            Assert.That(bout.Asks.Bring(bout.Know("Wisp"), spot, script, null), Is.Null);
            Assert.That(bout.Asks.Bring(null, CORNER, SCRIPT, null), Is.Null);
            Assert.That(bout.Battle.Fighters, Has.Count.EqualTo(count));
            Assert.That(bout.Battle.Stops, Is.Zero);
        }

        [Test]
        public void TheTurnsToASpotAreOffEvenIfItIsTaken()
        {
            var bout = new BoutBattle();
            bout.Fight();
            Assert.That(bout.While(() => bout.Asks.Bring(bout.Know("Wisp"), "monster1", SCRIPT, null)),
                Is.EqualTo(new[] { "drop turns to 21" }));
        }

        [Test]
        public void WhomTheScriptHasNotMadeIsGoneAgain()
        {
            var bout = new BoutBattle();
            bout.Fight();
            bout.Stage.Bodiless.Add("Wisp");
            Fighter came = bout.Asks.Bring(bout.Know("Wisp"), CORNER, SCRIPT, null);
            bout.Course.HasCome();
            Assert.That(bout.Names, Does.Not.Contain("Wisp"));
            Assert.That(came.Spot, Is.Null);
            Assert.That(bout.Battle.Stops, Is.Zero);
            Assert.That(bout.Diary.Last(), Is.EqualTo("go on"));
        }

        [Test]
        public void NobodyComesBeforeOrBehindTheBattle()
        {
            var bout = new BoutBattle("event_globalintroboth=1:1");
            bout.Begin();
            Assert.That(bout.Asks.Bring(bout.Know("Wisp"), CORNER, SCRIPT, null), Is.Null);

            bout = new BoutBattle();
            bout.Fight();
            bout.Asks.Bring(bout.Know("Wisp"), CORNER, SCRIPT, () => bout.Diary.Add("then"));
            bout.Asks.End(Outcome.Won);
            Assert.That(bout.While(() => bout.Course.HasCome()), Is.Empty);
            Assert.That(bout.While(() => Assert.That(bout.Asks.Bring(
                bout.Know("Wisp"), "elsewhere", SCRIPT, () => bout.Diary.Add("then")), Is.Null)),
                Is.EqualTo(new[] { "then" }));
        }

        [Test]
        public void OneOfThePartyLeavesForAnother()
        {
            BoutBattle bout = WithARoomFor("Quill the main_target");
            Fighter vex = bout.Who("Vex");
            bout.Battle.Turn = Turn.Own(vex);
            bout.Battle.Stops = 3;
            bout.Battle.Choosing = vex;
            bout.Battle.News.Enqueue("old");
            bout.Battle.Barred.Add(Deed.Item);

            Assert.That(bout.While(() => bout.Asks.Swap("VEX", "Quill")), Is.EqualTo(new[]
            {
                "leaves Vex", "joins Quill", "member Quill 503", "bring Quill 503", "gauge Quill True",
                "drop turns of Vex", "hide Vex", "remove Vex", "release Vex", "screen begins", "view lets go",
                "look at 31", "arm Quill", "send Quill to 31",
            }));
            Assert.That(bout.Names, Is.EqualTo(new[] { "Gnaw", "Blot", "Pim", "Ora", "Quill" }));
            Assert.That(bout.Stage.LookedAt.Entity, Is.SameAs(bout.Who("Quill").Body));
            Assert.That(bout.Who("Quill").Spot, Is.SameAs(bout.Spot(BoutBattle.FREE)));
            Assert.That(vex.Spot, Is.Null);
            Assert.That(bout.Battle.Turn, Is.Null);
            Assert.That(bout.Battle.Stops, Is.EqualTo(1));
            Assert.That(bout.Battle.Choosing, Is.Null);
            Assert.That(bout.Battle.News, Is.Empty);
            Assert.That(bout.Battle.Barred, Is.Empty);

            bout.Words(BoutBattle.FREE)["event_partyarrive"] = "3:9";
            Assert.That(bout.While(() => bout.Stage.Arrive("Quill")),
                Is.EqualTo(new[] { "run 3:9", "reveal Quill", "back Quill", "end turn" }));
        }

        [Test]
        public void ASpotIsForHimWhoseNameItHas()
        {
            var bout = new BoutBattle();
            bout.Words(BoutBattle.FREE)["main_target"] = "quill";
            bout.Add(BlockKind.Spot, 32, "message=other", "aux_target=Pim Quill Ora");
            bout.Fight();
            bout.Asks.Swap("Vex", "Quill");
            Assert.That(bout.Who("Quill").Spot.Block.Number, Is.EqualTo(32));

            bout = new BoutBattle();
            bout.Words(BoutBattle.FREE)["aux_target"] = "Quill";
            bout.Add(BlockKind.Spot, 33, "message=other", "main_target=Quill");
            bout.Fight();
            bout.Asks.Swap("Vex", "Quill");
            Assert.That(bout.Who("Quill").Spot.Block.Number, Is.EqualTo(33));

            bout = WithARoomFor("Quill");
            bout.Words(BoutBattle.START1)["main_target"] = "Quill";
            bout.Asks.Swap("Vex", "Quill");
            Assert.That(bout.Who("Quill").Spot.Block.Number, Is.EqualTo(BoutBattle.FREE));
        }

        [TestCase(null)]
        [TestCase("Rook")]
        [TestCase("Quill")]
        [TestCase("Ora")]
        public void WhenNobodyComesTheOtherLeavesAllTheSame(string with)
        {
            BoutBattle bout = WithARoomFor("Rook Ora");
            bout.Who("Pim").Gauge = 1f;
            bout.Who("Ora").Gauge = 0.4f;
            bout.Who("Gnaw").Gauge = 1f;
            Turn hers = bout.Battle.Turn = Turn.Own(bout.Who("Ora"));
            Assert.That(bout.While(() => bout.Asks.Swap("Vex", with)), Is.EqualTo(new[]
            {
                "leaves Vex", "drop turns of Vex", "hide Vex", "remove Vex", "release Vex", "screen begins",
            }));
            Assert.That(bout.Names, Is.EqualTo(new[] { "Gnaw", "Blot", "Pim", "Ora" }));
            Assert.That(bout.Battle.Turn, Is.SameAs(hers));
            Assert.That(new[] { "Pim", "Ora", "Gnaw" }.Select(name => bout.Who(name).Gauge),
                Is.EqualTo(new[] { 0.95f, 0.4f, 1f }));
            Assert.That(bout.Battle.Stops, Is.EqualTo(1));
            Assert.That(bout.Party.Members.Select(one => one.Name), Is.EqualTo(new[] { "Ora", "Pim" }));
        }

        [Test]
        public void WhoCannotJoinOrIsNotThereDoesNotCome()
        {
            foreach (string why in new[] { "refused", "unmade", "bodiless" })
            {
                BoutBattle bout = WithARoomFor("Quill");
                (why == "refused" ? bout.Theatre.Refused : why == "unmade" ? bout.Stage.Unmade : bout.Stage.Bodiless)
                    .Add("Quill");
                bout.Who("Pim").Gauge = 1f;
                bout.Asks.Swap("Vex", "Quill");
                Assert.That(bout.Names, Is.EqualTo(new[] { "Gnaw", "Blot", "Pim", "Ora" }), why);
                Assert.That(bout.Who("Pim").Gauge, Is.EqualTo(0.95f), why);
                Assert.That(bout.Diary.Last(), Is.EqualTo("screen begins"), why);
            }
        }

        [Test]
        public void TheLastOneDoesNotLeaveNorOneWhoIsNotInIt()
        {
            BoutBattle bout = WithARoomFor("Quill");
            Assert.That(bout.While(() => bout.Asks.Swap("Quill", "Vex")), Is.Empty);
            Assert.That(bout.While(() => bout.Asks.Swap("Gnaw", null)), Is.Empty);
            bout.Asks.Swap("Vex", null);
            bout.Asks.Swap("Ora", null);
            Assert.That(bout.While(() => bout.Asks.Swap("Pim", "Quill")), Is.Empty);

            bout = new BoutBattle("event_globalintroboth=1:1");
            bout.Begin();
            bout.Asks.EndOpening();
            Assert.That(bout.While(() => bout.Asks.Swap("Vex", null)), Is.Empty);
        }

        [Test]
        public void WhoArrivesWhenTheBattleIsOverDoesNothing()
        {
            BoutBattle bout = WithARoomFor("Quill");
            bout.Words(BoutBattle.FREE)["event_partyarrive"] = "3:9";
            bout.Asks.Swap("Vex", "Quill");
            bout.Asks.End(Outcome.Won);
            Assert.That(bout.While(() => bout.Stage.Arrive("Quill")), Is.Empty);

            // Or when he has been taken out of it on his way.
            bout = WithARoomFor("Quill");
            bout.Asks.Swap("Vex", "Quill");
            bout.Battle.Fighters.Remove(bout.Who("Quill"));
            Assert.That(bout.While(() => bout.Stage.Arrive("Quill")), Is.Empty);

            // Or when that ends it.
            bout = WithARoomFor("Quill");
            bout.Words(BoutBattle.FREE)["event_partyarrive"] = "3:9";
            bout.Talk.Doing["3:9"] = () => bout.Asks.End(Outcome.Ended);
            bout.Asks.Swap("Vex", "Quill");
            Assert.That(bout.While(() => bout.Stage.Arrive("Quill")),
                Does.Contain("line up").And.Not.Contain("reveal Quill").And.Not.Contain("end turn"));
        }

        private static BoutBattle WithARoomFor(string names)
        {
            var bout = new BoutBattle();
            bout.Words(BoutBattle.FREE)["main_target"] = names;
            bout.Fight();
            return bout;
        }
    }
}

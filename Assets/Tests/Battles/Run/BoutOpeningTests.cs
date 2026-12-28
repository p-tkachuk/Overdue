using System.Linq;
using NUnit.Framework;
using Overdue.Battles;
using Overdue.Holding;
using Overdue.Stories;

namespace Overdue.Tests
{
    /// <summary>From the end of the opening until all are there.</summary>
    public sealed class BoutOpeningTests
    {
        private const string INTRO = "event_globalintroboth=1:1";
        private const string ARRIVES = "event_partyarrive", START = "event_start";

        [Test]
        public void TheOpeningEndsInOrder()
        {
            var bout = new BoutBattle(INTRO, "event_start=2:1");
            bout.Words(42)[START] = "2:2";
            bout.Words(BoutBattle.FREE)[START] = "2:3";
            bout.Words(BoutBattle.START1)[ARRIVES] = "3:1";
            bout.Words(BoutBattle.START3)[ARRIVES] = "3:3";
            bout.Words(BoutBattle.HERS)["event_monsterarrive"] = "3:4";
            bout.Words(BoutBattle.HERS)[ARRIVES] = "3:5";
            bout.Begin();
            bout.Battle.Barred.Add(Deed.Item);
            bout.Talk.Doing["2:2"] = () => bout.Battle.Barred.Add(Deed.Move);

            Assert.That(bout.While(() => bout.Asks.EndOpening()), Is.EqualTo(new[]
            {
                "view begins", "level's music pauses",
                "battle's music plays music/mp3/bricks/bricks_combat_2_0.mp3 again and again", "member Vex 500",
                "bring Vex 500", "member Ora 501", "bring Ora 501", "member Pim 502", "bring Pim 502", "arm Gnaw",
                "arm Blot", "arm Vex", "arm Ora", "arm Pim", "send Vex to 11", "send Ora to 12", "send Pim to 13",
                "send Gnaw to 21", "send Blot to 22", "run 2:1", "run 2:2", "run 2:3",
                "gauges None: Gnaw Blot Vex Ora Pim", "screen begins", "run 3:3", "run 3:1", "run 3:4",
            }));
            Assert.That(bout.Names, Is.EqualTo(new[] { "Gnaw", "Blot", "Pim", "Vex", "Ora" }));
            Assert.That(bout.Battle.Barred, Is.EquivalentTo(new[] { Deed.Item, Deed.Move }));
            Assert.That(bout.Battle.Phase, Is.EqualTo(Phase.Arriving));
            Assert.That(bout.Battle.Stops, Is.EqualTo(1));
            Assert.That(bout.Held, Is.EqualTo(Things.Keys | Things.Leader | Things.Pointer | Things.View));
            Assert.That(bout.While(() => bout.Asks.EndOpening()), Is.Empty);
        }

        [Test]
        public void TheFightBeginsWhenAllHaveArrived()
        {
            var bout = new BoutBattle(INTRO, "event_globalbattlestart=4:1");
            bout.Words(BoutBattle.START2)[ARRIVES] = "3:2";
            bout.Words(BoutBattle.HERS)["event_monsterarrive"] = "3:4";
            bout.Talk.Doing["1:1"] = () => bout.Battle.Stops++;
            bout.Talk.Doing["4:1"] = () =>
            {
                Assert.That(bout.Battle.Phase, Is.EqualTo(Phase.Arriving));
                Assert.That(bout.Battle.Stops, Is.EqualTo(1));
            };
            bout.Begin();
            bout.Asks.EndOpening();

            Assert.That(bout.While(() => bout.Stage.Arrive("Ora")), Is.EqualTo(new[] { "run 3:2" }));
            Assert.That(bout.While(() => bout.Stage.Arrive("Gnaw")), Is.Empty);
            bout.Stage.Arrive("Vex");
            bout.Stage.Arrive("Pim");
            Assert.That(bout.Battle.Phase, Is.EqualTo(Phase.Arriving));
            Assert.That(bout.While(() => bout.Stage.Arrive("Blot")), Is.EqualTo(new[] { "run 4:1" }));
            Assert.That(bout.Battle.Phase, Is.EqualTo(Phase.Fighting));
            Assert.That(bout.Battle.Stops, Is.EqualTo(1));
        }

        [Test]
        public void ThoseWhoAreThereAtOnceDoNotBeginItTooSoon()
        {
            var bout = new BoutBattle("event_globalbattlestart=4:1", "event_start=2:1");
            bout.Words(BoutBattle.START1)[ARRIVES] = "3:1";
            bout.Stage.Near.UnionWith(new[] { "Vex", "Ora", "Pim", "Gnaw", "Blot" });
            bout.Begin();

            Assert.That(bout.Diary.Where(line => line.StartsWith("run ") || line.StartsWith("screen")),
                Is.EqualTo(new[] { "run 3:1", "run 2:1", "screen begins", "run 3:1", "run 4:1" }));
            Assert.That(bout.Battle.Phase, Is.EqualTo(Phase.Fighting));
            Assert.That(bout.Battle.Stops, Is.Zero);
        }

        [Test]
        public void AStopThatADialogHasTakenAwayStaysAway()
        {
            var bout = new BoutBattle(INTRO);
            bout.Talk.Doing["1:1"] = () => bout.Battle.Stops = 0;
            bout.Begin();
            Assert.That(bout.Battle.Phase, Is.EqualTo(Phase.Opening));
            bout.Asks.EndOpening();
            bout.AllArrive();

            Assert.That(bout.Battle.Phase, Is.EqualTo(Phase.Fighting));
            Assert.That(bout.Battle.Stops, Is.Zero);
        }

        [TestCase("event_start=2:1", "2:1", "screen begins")]
        [TestCase("event_globalbattlestart=4:1", "4:1", "nothing")]
        public void NothingGoesOnWhenAnEntryEndsTheBattle(string word, string entry, string missing)
        {
            var bout = new BoutBattle(word);
            bout.Words(BoutBattle.FREE)[START] = "2:2";
            bout.Stage.Near.UnionWith(new[] { "Vex", "Ora", "Pim", "Gnaw", "Blot" });
            bout.Talk.Doing[entry] = () => bout.Asks.End(Outcome.Ended);
            bout.Begin();
            Assert.That(bout.Run.Current, Is.Null);
            Assert.That(bout.Battle.Phase, Is.EqualTo(Phase.Closing));
            Assert.That(bout.Diary, Does.Not.Contain(missing));
            Assert.That(bout.Diary.Contains("run 2:2"), Is.EqualTo(entry == "4:1"));
        }

        [Test]
        public void NobodyIsSentOffAnyMoreWhenAnArrivalEndsTheBattle()
        {
            var bout = new BoutBattle();
            bout.Words(BoutBattle.START1)[ARRIVES] = "3:1";
            bout.Stage.Near.Add("Vex");
            bout.Talk.Doing["3:1"] = () => bout.Asks.End(Outcome.Ended);
            bout.Begin();
            Assert.That(bout.Diary, Does.Contain("send Vex to 11").And.Not.Contain("send Ora to 12"));
        }

        [TestCase("music=cave.wav", "Drums.MP3", "cave.wav")]
        [TestCase("none=1", "../music/Drums.MP3", "../music/Drums.MP3")]
        [TestCase("none=1", "drums", "music/mp3/bricks/bricks_combat_2_0.mp3")]
        public void TheMusicIsTheArenasOrTheLevels(string word, string levels, string played)
        {
            var bout = new BoutBattle(word);
            bout.Talk.Texts["BattleMusicOverride$"] = levels;
            bout.Begin();
            Assert.That(bout.Diary, Does.Contain($"battle's music plays {played} again and again"));
        }

        [TestCase(Holder.Walking, Holder.Walking)]
        [TestCase(Holder.Talk, Holder.Talk)]
        [TestCase(Holder.Scene, Holder.Walking)]
        public void TheViewGlidesFromWhereOneLooked(Holder last, Holder from)
        {
            var bout = new BoutBattle();
            bout.Holds.Take(last, Things.View);
            bout.Holds.Take(Holder.Talk, Things.Keys);
            bout.Begin();
            Assert.That(bout.Stage.From.Place, Is.EqualTo(bout.Views[from].Place));
        }

        [Test]
        public void ANumberIsMovedOnWhileSomebodyHasIt()
        {
            var bout = new BoutBattle();
            bout.Add(BlockKind.Spot, 500, "message=there");
            bout.Add(BlockKind.Spot, 128, "message=here");
            bout.Level.Remove(bout.Level.Companions[1]);
            bout.Begin();
            Assert.That(bout.Diary.Where(line => line.StartsWith("member ")),
                Is.EqualTo(new[] { "member Vex 501", "member Ora 502", "member Pim 129" }));
        }

        [Test]
        public void AnEntityIsLookedForAmongTheLeaderAndTheCompanionsFirst()
        {
            var bout = new BoutBattle();
            bout.Level.Companions[0] = bout.Level.Add(600, bout.Level.Companions[0].Words);
            bout.Begin();
            Assert.That(bout.Diary, Does.Contain("member Ora 600"));
        }

        [Test]
        public void WhoCannotComeTakesNoPart()
        {
            var bout = new BoutBattle();
            bout.Words(BoutBattle.START2)["message"] = "elsewhere";
            bout.Stage.Bodiless.Add("Pim");
            bout.Begin();
            Assert.That(bout.Names, Is.EqualTo(new[] { "Gnaw", "Blot", "Vex" }));
            Assert.That(bout.Diary, Does.Not.Contain("member Ora 501").And.Not.Contain("arm Pim"));
            Assert.That(bout.Log, Has.Count.EqualTo(2));

            bout = new BoutBattle();
            bout.Stage.Unmade.Add("Vex");
            bout.Begin();
            Assert.That(bout.Names, Is.EqualTo(new[] { "Gnaw", "Blot", "Pim", "Ora" }));
        }

        [Test]
        public void OfSeveralSpotsWithANameTheFirstCounts()
        {
            var bout = new BoutBattle();
            bout.Add(BlockKind.Spot, 51, "message=Monster1");
            bout.Add(BlockKind.Spot, 52, "message=start1");
            bout.Begin();
            Assert.That(bout.Diary, Does.Contain("send Gnaw to 21").And.Contain("send Vex to 11"));
        }

        [Test]
        public void WhereNobodyIsNothingIsRun()
        {
            var bout = new BoutBattle();
            bout.Words(BoutBattle.FREE)[ARRIVES] = "3:1";
            bout.Words(BoutBattle.FREE)["event_monsterarrive"] = "3:2";
            bout.Party.Members.Remove(bout.Party.Find("Pim"));
            bout.Words(BoutBattle.START3)[ARRIVES] = "3:3";
            bout.Begin();
            Assert.That(bout.Diary.Where(line => line.StartsWith("run ")), Is.Empty);
            Assert.That(bout.Log, Is.Empty);
        }
    }
}

using System.Linq;
using NUnit.Framework;
using Overdue.Battles;
using Overdue.Parties;
using Overdue.Stories;

namespace Overdue.Tests
{
    /// <summary>How a turn begins, goes on and ends, and when the time goes on.</summary>
    public sealed class TurnCourseTests
    {
        private TurnBattle on;

        [SetUp]
        public void SetUp() => on = new TurnBattle();

        [Test]
        public void ATurnBeginsInTheNextTickAndStopsTheTime()
        {
            on.Vex.Gauge = 1f;
            on.Turns.Choose(Turn.Strike(on.Vex, on.Gnaw));
            Assert.That((on.Waiting, on.Vex.Gauge, on.Battle.Turn), Is.EqualTo(("Vex Attack Gnaw", 0f, (Turn)null)));

            on.Vex.Gauge = 0.3f;
            on.Tick();

            Assert.That(string.Join(", ", on.Diary), Is.EqualTo(
                "tick deeds, let go, hide Vex, hide Gnaw, Vex Attack Gnaw, tick spells"));
            Assert.That((on.Waiting, on.Vex.Gauge, on.Battle.Turn.Who), Is.EqualTo(("", 0f, on.Vex)));
            Assert.That(on.Battle.Stops, Is.EqualTo(1));
        }

        [Test]
        public void TheNewsSayWhoDoesWhatKindOfThing()
        {
            on.Turns.Choose(Turn.Strike(on.Vex, on.Gnaw));
            on.Turns.Choose(Turn.Step(on.Vex, on.Battle.SpotOf(5)));
            on.Turns.Choose(Turn.Item(on.Vex, on.Vex, TurnBattle.Thing("Bun")));
            on.Turns.Choose(Turn.Spell(on.Vex, on.Gnaw, 0, 1));
            on.Turns.Choose(Turn.Skill(on.Vex, on.Gnaw, TurnBattle.Thing("Glare")));
            on.Turns.Choose(Turn.Use(on.Vex, on.Battle.SpotOf(1)));
            on.Turns.Choose(Turn.Own(on.Vex));
            for (int turn = 0; turn < 7; turn++)
            {
                on.Battle.Stops = 0;
                on.Tick();
            }

            Assert.That(on.Battle.News, Is.EqualTo(
                Enumerable.Range(0, 7).Select(at => $"TurnMessage(Vex, TurnName{at})")));
        }

        [Test]
        public void SpellsAreCastAndTheRestIsDone()
        {
            on.Start(Turn.Spell(on.Vex, on.Gnaw, 2, 1));
            Assert.That(on.Doings.Open, Is.EqualTo("cast Vex Mystech Gnaw"));
            on.Doings.End("cast Vex Mystech Gnaw");
            on.Tick();
            Assert.That(on.Told(), Is.EqualTo("reveal Vex, back Vex"));
        }

        [Test]
        public void ATurnIsOverInTheTickAfterItsDeedAndTheTimeGoesOnInTheNext()
        {
            on.Start(Turn.Strike(on.Vex, on.Gnaw));
            on.Tick(3);
            Assert.That(on.Told(), Is.Empty);

            on.Doings.End("Vex Attack Gnaw");
            Assert.That((on.Told(), on.Battle.Stops), Is.EqualTo(("", 1)));

            on.Tick();
            Assert.That(string.Join(", ", on.Diary), Is.EqualTo("tick deeds, reveal Vex, back Vex, tick spells"));
            Assert.That((on.Battle.Stops, on.Battle.Turn.Who), Is.EqualTo((0, on.Vex)));

            on.Diary.Clear();
            on.Tick();
            Assert.That(string.Join(", ", on.Diary), Is.EqualTo(
                "tick deeds, let go, run event_ambient@0, run event_ambient@1, run event_ambient@2, "
                + "run event_ambient@3, run event_ambient@4, run event_ambient@6, tick spells"));
            Assert.That(on.Battle.Turn, Is.Null);
        }

        [Test]
        public void ADeedThatIsOverAtOnceTakesOneTick()
        {
            on.Doings.AtOnce.Add("Vex Attack Gnaw");
            on.Turns.Choose(Turn.Strike(on.Vex, on.Gnaw));
            on.Tick();
            Assert.That(on.Told(), Does.Contain("Vex Attack Gnaw, reveal Vex, back Vex, run event_ambient@0"));
            Assert.That((on.Battle.Stops, on.Battle.Turn), Is.EqualTo((0, (Turn)null)));
        }

        [Test]
        public void TheNextTurnWaitsUntilTheFirstIsOver()
        {
            on.Turns.Choose(Turn.Strike(on.Vex, on.Gnaw));
            on.Turns.Choose(Turn.Strike(on.Ora, on.Nib));
            on.Tick(2);
            Assert.That((on.Doings.Open, on.Waiting), Is.EqualTo(("Vex Attack Gnaw", "Ora Attack Nib")));

            on.Doings.End("Vex Attack Gnaw");
            on.Tick();
            Assert.That(on.Doings.Open, Is.Empty);
            on.Diary.Clear();
            on.Tick();
            Assert.That((on.Told(), on.Battle.Turn.Who), Is.EqualTo(("hide Ora, hide Nib, Ora Attack Nib", on.Ora)));
        }

        [Test]
        public void AStopOfAScriptHoldsBackTurnsButNotTheEndOfOne()
        {
            on.Start(Turn.Strike(on.Vex, on.Gnaw));
            on.Battle.Stops++;
            on.Turns.Choose(Turn.Strike(on.Ora, on.Nib));
            on.Doings.End("Vex Attack Gnaw");
            on.Tick(3);
            Assert.That((on.Told(), on.Battle.Stops), Is.EqualTo(("reveal Vex, back Vex", 1)));
            Assert.That((on.Battle.Turn.Who, on.Waiting), Is.EqualTo((on.Vex, "Ora Attack Nib")));
        }

        [Test]
        public void WhenATurnsStopIsTakenAwayTheNextBeginsBesideIt()
        {
            on.Start(Turn.Strike(on.Vex, on.Gnaw));
            on.Battle.Stops = 0;
            on.Turns.Choose(Turn.Strike(on.Ora, on.Nib));
            on.Tick();
            Assert.That(on.Doings.Open, Is.EqualTo("Vex Attack Gnaw, Ora Attack Nib"));

            // What Vex did is over, and that counts for what Ora does. Her own end comes behind it, and is the turn's.
            on.Diary.Clear();
            on.Doings.End("Vex Attack Gnaw");
            Assert.That((on.Told(), on.Battle.Stops), Is.EqualTo(("", 1)));
            on.Doings.End("Ora Attack Nib");
            Assert.That((on.Told(), on.Battle.Stops), Is.EqualTo(("reveal Ora, back Ora", 0)));
        }

        [Test]
        public void ALateEndIsForHimWhoHadBegunIt()
        {
            on.Start(Turn.Strike(on.Vex, on.Gnaw));
            on.Turns.EndTurn();
            on.Tick();
            Assert.That((on.Told(), on.Battle.Stops), Is.EqualTo(("reveal Vex, back Vex", 0)));

            on.Start(Turn.Strike(on.Ora, on.Nib));
            on.Turns.EndTurn();
            on.Doings.End("Vex Attack Gnaw");
            Assert.That((on.Told(), on.Battle.Stops), Is.EqualTo(("reveal Vex, back Vex", 0)));
        }

        [Test]
        public void ToldWhileNobodyActsTheEndLetsTheTimeGoOn()
        {
            on.Battle.Stops = 2;
            on.Turns.EndTurn();
            Assert.That((on.Told(), on.Battle.Stops), Is.EqualTo(("", 1)));
            on.Turns.EndTurn();
            on.Turns.EndTurn();
            Assert.That(on.Battle.Stops, Is.Zero);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void WhoIsDeadOrGoneDoesNotGoBack(bool isDead)
        {
            on.Start(Turn.Strike(on.Vex, on.Gnaw));
            if (isDead)
            {
                on.Vex.HasFallen = true;
                on.Kill(on.Vex);
            }
            else
            {
                on.Battle.Fighters.Remove(on.Vex);
            }

            on.Doings.End("Vex Attack Gnaw");
            on.Tick();
            Assert.That((on.Told(), on.Battle.Stops), Is.EqualTo(("", 0)));
        }

        [Test]
        public void ADeadOnesTurnIsCarriedOut()
        {
            on.Vex.HasFallen = true;
            on.Kill(on.Vex);
            on.Turns.Choose(Turn.Strike(on.Vex, on.Gnaw));
            on.Tick();
            Assert.That(on.Doings.Open, Is.EqualTo("Vex Attack Gnaw"));
        }

        [Test]
        public void GoingOnMakesWhatHeDoesOver()
        {
            on.Start(Turn.Strike(on.Vex, on.Gnaw));
            on.Turns.GoOn();
            on.Turns.GoOn();
            Assert.That(on.Told(), Is.Empty);
            on.Tick();
            Assert.That((on.Told(), on.Battle.Stops), Is.EqualTo(("reveal Vex, back Vex", 0)));

            // Nobody's turn: nothing is over, and the time is not touched.
            on.Tick();
            on.Battle.Stops = 1;
            on.Turns.GoOn();
            on.Diary.Clear();
            on.Tick();
            Assert.That((on.Told(), on.Battle.Stops), Is.EqualTo(("", 1)));
        }

        [Test]
        public void WhoHasArrivedRunsTheEntryOfHisSpot()
        {
            on.Start(Turn.Step(on.Vex, on.Battle.SpotOf(5)));
            on.Vex.Spot = on.Battle.SpotOf(5);
            on.Turns.EndStep();
            on.Tick();
            Assert.That(on.Told(), Is.EqualTo("run event_partyarrive@5, reveal Vex, back Vex"));

            on.Tick();
            on.Diary.Clear();
            on.Turns.EndStep();
            Assert.That(on.Told(), Is.Empty);
        }

        [Test]
        public void OneOfTheOthersWhoArrivesCanBeTakenAwayByTheEntry()
        {
            on.Start(Turn.Step(on.Gnaw, on.Battle.SpotOf(5)));
            on.Talk.Doing["event_monsterarrive@3"] = () => on.Turns.Remove(on.Gnaw);
            on.Turns.EndStep();
            on.Diary.Clear();
            on.Tick();
            Assert.That((on.Told(), on.Battle.Stops), Is.EqualTo(("", 0)));
        }

        [TestCase("Vex", "point", 4)]
        [TestCase("Vex", "All", 4)]
        [TestCase("Vex", "setup", 4)]
        [TestCase("Vex", "unique", 5)]
        [TestCase("Pal", "UNIQUE", 4)]
        [TestCase("Rho", "point", 4)]
        [TestCase("rho", "setup", 5)]
        [TestCase("RHO", "unique", 5)]
        public void MostSkillsLetTheTimeGoOnOnceMore(string name, string type, int stops)
        {
            Fighter user = on.Add(name, Side.Party, 5);
            on.Start(Turn.Skill(user, on.Gnaw, TurnBattle.Thing("Glare", "attack_type", type)));
            on.Battle.Stops = 5;
            on.Doings.End($"{name} Skill Gnaw");
            Assert.That((on.Told(), on.Battle.Stops), Is.EqualTo(($"reveal {name}, reveal Gnaw", stops)));
        }

        [Test]
        public void ASkillTellsItsEndFirst()
        {
            on.Start(Turn.Skill(on.Vex, null, TurnBattle.Thing("Glare", "attack_type", "all")));
            on.Turns.EndTurn();
            on.Battle.Stops = 5;
            on.Doings.End("Vex Skill");
            Assert.That((on.Told(), on.Battle.Stops), Is.EqualTo(("reveal Vex, back Vex, reveal Vex", 3)));
        }

        [Test]
        public void AnItemsTargetIsHiddenBeforeTheEnd()
        {
            GameRecord bun = TurnBattle.Thing("Bun");
            on.Start(Turn.Item(on.Vex, on.Ora, bun));
            on.Turns.EndTurn();
            on.Doings.End("Vex Item Ora");
            Assert.That(on.Told(), Is.EqualTo("hide Ora, reveal Vex, back Vex"));

            on.Start(Turn.Item(on.Vex, on.Vex, bun));
            on.Doings.End("Vex Item Vex");
            Assert.That(on.Told(), Is.Empty);
        }

        [TestCase(3, "Ora Item Ora, Nib Attack Vex, Ora Item Nib")]
        [TestCase(2, "Nib Attack Vex, Ora Item Nib")]
        public void TheLastButOneOfAThingTakesItFromTheOthers(int had, string left)
        {
            on.Story.Party.Things.Add(new Thing("BUN", had));
            on.Doings.Doing = name => on.Story.Party.Things[0].Count--;
            on.Turns.Choose(Turn.Item(on.Vex, on.Vex, TurnBattle.Thing("Bun")));
            on.Turns.Choose(Turn.Item(on.Ora, on.Ora, TurnBattle.Thing("bun")));
            on.Turns.Choose(Turn.Strike(on.Nib, on.Vex));
            on.Turns.Choose(Turn.Item(on.Ora, on.Nib, TurnBattle.Thing("Salve")));
            on.Tick();
            Assert.That((on.Waiting, on.Ora.Gauge), Is.EqualTo((left, had == 2 ? 1f : 0f)));
            Assert.That(on.Told("ready", "Vex"), Is.EqualTo(had == 2 ? "Vex Item Vex, ready Ora" : "Vex Item Vex"));
        }
    }
}

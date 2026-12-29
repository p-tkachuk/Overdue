using NUnit.Framework;
using Overdue.Battles;

namespace Overdue.Tests
{
    /// <summary>The player's choice, the frames, and the small things that others ask for.</summary>
    public sealed class TurnChoiceTests
    {
        private TurnBattle on;

        [SetUp]
        public void SetUp() => on = new TurnBattle();

        [Test]
        public void WhoLivesAndHasAFullGaugeCanBeChosenFor()
        {
            Assert.That(on.Turns.CanChoose(on.Vex), Is.False);
            on.Vex.Gauge = 1f;
            on.Battle.Stops = 2;
            Assert.That(on.Turns.CanChoose(on.Vex), Is.True);
            on.Kill(on.Vex);
            Assert.That(on.Turns.CanChoose(on.Vex), Is.False);
        }

        [Test]
        public void AChoiceStopsTheTimeUntilItIsGivenUp()
        {
            on.Turns.ChooseFor(on.Vex);
            Assert.That((on.Battle.Choosing, on.Battle.Stops, on.Told()), Is.EqualTo((on.Vex, 1, "hide Vex")));
            on.Turns.ChooseFor(null);
            Assert.That((on.Battle.Choosing, on.Battle.Stops, on.Told()), Is.EqualTo(((Fighter)null, 0, "reveal Vex")));

            // None is open any more.
            on.Battle.Stops = 1;
            on.Turns.ChooseFor(null);
            Assert.That((on.Battle.Stops, on.Told()), Is.EqualTo((1, "")));
        }

        [Test]
        public void TwoChoicesAreOne()
        {
            on.Turns.ChooseFor(on.Vex);
            on.Turns.ChooseFor(on.Ora);
            Assert.That((on.Battle.Choosing, on.Battle.Stops), Is.EqualTo((on.Ora, 2)));
            on.Turns.ChooseFor(null);
            on.Turns.ChooseFor(null);
            Assert.That((on.Battle.Stops, on.Told()), Is.EqualTo((1, "hide Vex, hide Ora, reveal Ora")));
        }

        [Test]
        public void ATurnClosesTheChoiceButNotWhenSomethingIsUsed()
        {
            on.Vex.Gauge = 1f;
            on.Turns.ChooseFor(on.Vex);
            on.Turns.Choose(Turn.Use(on.Vex, on.Battle.SpotOf(1)));
            Assert.That((on.Battle.Choosing, on.Battle.Stops, on.Vex.Gauge), Is.EqualTo((on.Vex, 1, 0f)));

            on.Turns.Choose(Turn.Strike(on.Vex, on.Gnaw));
            Assert.That((on.Battle.Choosing, on.Battle.Stops, on.Told()), Is.EqualTo(((Fighter)null, 0, "hide Vex")));
            Assert.That(on.Waiting, Is.EqualTo("Vex Use 1, Vex Attack Gnaw"));
        }

        [Test]
        public void AChoiceIsStillOpenInTheNextBattle()
        {
            on.Turns.ChooseFor(on.Vex);
            on.Begin();
            on.Battle.Stops = 3;
            on.Turns.ChooseFor(null);
            on.Turns.ChooseFor(null);
            Assert.That((on.Battle.Stops, on.Told()), Is.EqualTo((2, "")));
        }

        [Test]
        public void ANewBattleBeginsWithNothingOfTheLast()
        {
            on.Others.Moves = new[] { TurnBattle.Move(MoveKind.Beat), TurnBattle.Move(MoveKind.Shoot) };
            on.Start(Turn.Own(on.Gnaw));
            on.Begin();

            // Nothing is being done, so that the end is one of a turn.
            on.Battle.Stops = 1;
            on.Turns.EndTurn();
            Assert.That(on.Battle.Stops, Is.Zero);
        }

        [Test]
        public void AFrameLetsTheEffectsWorkAndLooksForTheDeadBehindEach()
        {
            on.Others.Ticks.Add(new EffectTick(on.Gnaw, "poison", 7));
            on.Others.Ticks.Add(new EffectTick(on.Nib, "burn", 3));
            on.Doings.Doing = _ => on.Battle.Stops++;
            on.Kill(on.Gnaw);
            on.Turns.Frame(0.25f);
            Assert.That(on.Told(), Is.EqualTo("advance 0.25, show Gnaw poison 7, show Nib burn 3"));
            on.Doings.End("show Gnaw poison 7");
            Assert.That(on.Told("fall"), Is.EqualTo("fall Gnaw"));
        }

        [TestCase(Phase.Fighting, 1)]
        [TestCase(Phase.Arriving, 0)]
        [TestCase(Phase.Closing, 0)]
        public void AFrameDoesNothingWhileTheTimeStandsStill(Phase phase, int stops)
        {
            on.Battle.Phase = phase;
            on.Battle.Stops = stops;
            on.Turns.Frame(0.25f);
            Assert.That(on.Told(), Is.Empty);
            Assert.That(on.Others.TimesLimited, Is.EqualTo(1), "Only the bouge is limited then too");
        }

        [Test]
        public void TwoSpotsAreExchangedAlsoWhenOneIsFree()
        {
            on.Turns.Exchange(on.Battle.SpotOf(4), on.Battle.SpotOf(1));
            Assert.That(on.Told(), Is.EqualTo("settle Nib1 Vex4"));
            on.Turns.Exchange(on.Battle.SpotOf(6), on.Battle.SpotOf(1));
            Assert.That(on.Told(), Is.EqualTo("settle Nib6"));
            on.Turns.Exchange(on.Battle.SpotOf(6), on.Battle.SpotOf(5));
            Assert.That(on.Told(), Is.EqualTo("settle Nib5"));
            on.Turns.Exchange(on.Battle.SpotOf(6), on.Battle.SpotOf(1));
            Assert.That(on.Told(), Is.EqualTo("settle "));
        }

        [Test]
        public void EntriesAreRunInEveryPhaseWhenTheyAreThere()
        {
            on.Battle.Phase = Phase.Closing;
            on.Turns.Tell(on.Battle.Layout.Arena, "event_partydie");
            on.Turns.Tell(on.Battle.Layout.Arena, "event_globalwin");
            on.Turns.Tell(null, "event_partydie");
            Assert.That(on.Told(), Is.EqualTo("run event_partydie@0"));
        }

        [Test]
        public void WhenTheBattleHasEndedOnlyThatIsLeft()
        {
            on.Start(Turn.Strike(on.Vex, on.Gnaw));
            on.Kill(on.Gnaw);
            on.Battle.Phase = Phase.Closing;
            on.Battle.Stops = 2;
            on.Doings.End("Vex Attack Gnaw");
            on.Turns.EndTurn();
            on.Turns.EndTurn();
            on.Turns.EndStep();
            on.Turns.Remove(on.Nib);
            Assert.That((on.Told(), on.Battle.Stops), Is.EqualTo(("", 2)));
        }

        [Test]
        public void AnEntryOfAnIdleTickCanEndTheBattle()
        {
            on.Talk.Doing["event_ambient@1"] = () => on.Battle.Phase = Phase.Closing;
            on.Tick();
            Assert.That(string.Join(", ", on.Diary), Is.EqualTo(
                "tick deeds, let go, run event_ambient@0, run event_ambient@1"));
        }
    }
}

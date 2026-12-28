using System.Linq;
using NUnit.Framework;
using Overdue.Battles;

namespace Overdue.Tests
{
    /// <summary>Those who choose for themselves: when they get a turn, and what they do in it.</summary>
    public sealed class TurnOwnTests
    {
        private TurnBattle on;

        [SetUp]
        public void SetUp() => on = new TurnBattle();

        [Test]
        public void TheOthersComeFirstAndThenThoseOfThePartyWhoAreNotThemselves()
        {
            Fighter dolt = on.Add("Dolt", Side.Enemy, 5, "nothink", "1");
            Fighter pal = on.Add("Chum", Side.Friend, 6);
            on.Vex.Effects.Add(new EffectOn("psyslave", 0f, false));
            on.Ora.Effects.Add(new EffectOn("nuts", 1f, false));
            foreach (Fighter one in on.Battle.Fighters)
            {
                one.Gauge = 1f;
            }

            // The first of them begins at once. It lasts, so the rest waits.
            on.Others.Moves = new[] { TurnBattle.Move(MoveKind.Beat) };
            on.Tick();
            Assert.That((on.Doings.Open, on.Waiting), Is.EqualTo(("Gnaw Beat", "Nib Own, Chum Own, Vex Own, Ora Own")));
            Assert.That(new[] { on.Gnaw, on.Nib, pal, on.Vex, on.Ora }.Select(one => one.Gauge), Is.All.Zero);
            Assert.That(dolt.Gauge, Is.EqualTo(1f));
        }

        [Test]
        public void NobodyElseGetsOne()
        {
            on.Gnaw.Gauge = 0.999f;
            on.Nib.HasFallen = true;
            on.Nib.Gauge = 1f;
            on.Kill(on.Nib);
            on.Vex.Gauge = 1f;
            on.Vex.Effects.Add(new EffectOn("poison", 9f, false));
            on.Ora.Effects.Add(new EffectOn("nuts", 1f, false));
            on.Tick();
            Assert.That(on.Told("hide"), Is.Empty);
            Assert.That(new[] { on.Gnaw, on.Nib, on.Vex, on.Ora }.Select(one => one.Gauge),
                Is.EqualTo(new[] { 0.999f, 1f, 1f, 0.5f }));
        }

        [Test]
        public void ADeadOneOfThePartyGetsNoneThoughHeIsNotHimself()
        {
            on.Vex.HasFallen = true;
            on.Kill(on.Vex);
            on.Vex.Gauge = 1f;
            on.Vex.Effects.Add(new EffectOn("nuts", 1f, false));
            on.Others.Moves = new[] { TurnBattle.Move(MoveKind.Beat) };
            on.Tick();
            Assert.That((on.Doings.Open, on.Vex.Gauge), Is.EqualTo(("", 1f)));
        }

        [Test]
        public void ATurnThatWaitsAlreadyDoesNotCount()
        {
            on.Battle.Waiting.Add(Turn.Strike(on.Vex, on.Gnaw));
            on.Battle.Waiting.Add(Turn.Own(on.Gnaw));
            on.Gnaw.Gauge = 1f;
            on.Tick();
            Assert.That(on.Waiting, Is.EqualTo("Gnaw Own, Gnaw Own"));
        }

        [Test]
        public void NobodyGetsOneWhileTheTimeStandsStill()
        {
            on.Battle.Stops = 1;
            on.Gnaw.Gauge = 1f;
            on.Tick();
            Assert.That((on.Waiting, on.Battle.Turn, on.Gnaw.Gauge), Is.EqualTo(("", (Turn)null, 1f)));
        }

        [Test]
        public void OneMoveComesAfterTheOther()
        {
            on.Others.Moves = new[]
            {
                TurnBattle.Move(MoveKind.Pass), TurnBattle.Move(MoveKind.Beat), TurnBattle.Move(MoveKind.Pass),
            };
            on.Doings.AtOnce.Add("Gnaw Pass");
            on.Turns.Choose(Turn.Own(on.Gnaw));
            on.Tick();
            Assert.That(on.Told(), Is.EqualTo("hide Gnaw, read rat.txt, choose Gnaw, Gnaw Pass, Gnaw Beat"));

            on.Doings.End("Gnaw Beat");
            Assert.That(on.Told(), Is.Empty);
            on.Tick();
            Assert.That((on.Told(), on.Battle.Stops), Is.EqualTo(("Gnaw Pass", 1)));
            on.Tick();
            Assert.That((on.Told(), on.Battle.Stops), Is.EqualTo(("reveal Gnaw, back Gnaw", 0)));
        }

        [Test]
        public void WhenNoRuleHoldsHisTurnIsOver()
        {
            on.Turns.Choose(Turn.Own(on.Gnaw));
            on.Tick();
            Assert.That(on.Told(), Does.StartWith("hide Gnaw, read rat.txt, choose Gnaw, reveal Gnaw, back Gnaw, run"));
            Assert.That((on.Battle.Stops, on.Battle.Turn), Is.EqualTo((0, (Turn)null)));
        }

        [Test]
        public void TacticsAreReadOnceInABattle()
        {
            on.Turns.Choose(Turn.Own(on.Gnaw));
            on.Turns.Choose(Turn.Own(on.Nib));
            on.Tick(2);
            Assert.That(on.Told("read"), Is.EqualTo("read rat.txt"));

            on.Begin();
            on.Turns.Choose(Turn.Own(on.Gnaw));
            on.Tick();
            Assert.That(on.Told("read"), Is.EqualTo("read rat.txt"));
        }

        [Test]
        public void WithoutTacticsHePassesAndThatIsLoggedOnce()
        {
            on.Others.Missing.Add("rat.txt");
            on.Turns.Choose(Turn.Own(on.Gnaw));
            on.Turns.Choose(Turn.Own(on.Gnaw));
            on.Tick(2);
            Assert.That(on.Told("read", "choose", "back"), Is.EqualTo("read rat.txt, back Gnaw, back Gnaw"));
            Assert.That(on.Logged, Has.Count.EqualTo(1));
        }

        [Test]
        public void MovesThatWereCutOffComeFirstInHisNextTurn()
        {
            on.Others.Moves = new[] { TurnBattle.Move(MoveKind.Beat), TurnBattle.Move(MoveKind.Shoot) };
            on.Start(Turn.Own(on.Gnaw));

            // The end is told twice in one tick, so that the second move is not reached.
            on.Turns.EndTurn();
            on.Turns.EndTurn();
            on.Others.Moves = new[] { TurnBattle.Move(MoveKind.Pass) };
            on.Start(Turn.Own(on.Nib));
            on.Turns.EndTurn();
            on.Turns.EndTurn();
            on.Turns.Choose(Turn.Own(on.Gnaw));
            on.Tick();
            Assert.That(on.Doings.Open, Is.EqualTo("Gnaw Beat, Nib Pass, Gnaw Shoot"));
        }
    }
}

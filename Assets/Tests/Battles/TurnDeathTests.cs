using System.Linq;
using NUnit.Framework;
using Overdue.Battles;

namespace Overdue.Tests
{
    /// <summary>What happens when somebody dies or is taken out of the battle, and which turns are off then.</summary>
    public sealed class TurnDeathTests
    {
        private TurnBattle on;

        [SetUp]
        public void SetUp() => on = new TurnBattle();

        [Test]
        public void WhoDiesFallsInTheNextTickThatGoesOn()
        {
            on.Kill(on.Nib, on.Gnaw, on.Ora);
            on.Battle.Stops = 1;
            on.Tick();
            Assert.That(on.Told(), Is.Empty);

            on.Battle.Stops = 0;
            on.Tick();
            Assert.That(on.Told("run", "fall"), Does.StartWith(
                "run event_monsterdie_start@3, fall Gnaw, run event_monsterdie_start@4, fall Nib, "
                + "run event_monsterdie_start@2, fall Ora"));
            Assert.That(on.Gnaw.HasFallen && on.Nib.HasFallen && on.Ora.HasFallen);

            on.Tick();
            Assert.That(on.Told("fall"), Is.Empty);
        }

        [Test]
        public void TheEndOfATurnLooksForTheDeadBeforeHeGoesBack()
        {
            on.Start(Turn.Strike(on.Vex, on.Gnaw));
            on.Kill(on.Gnaw);
            on.Doings.End("Vex Attack Gnaw");
            Assert.That(on.Told(), Is.Empty);
            on.Tick();
            Assert.That(on.Told(), Is.EqualTo("run event_monsterdie_start@3, fall Gnaw, reveal Vex, back Vex"));
        }

        [Test]
        public void AFallenEnemyIsRewardedAndLeaves()
        {
            on.Kill(on.Gnaw);
            on.Tick();
            on.Diary.Clear();
            on.Doings.End("fall Gnaw");
            Assert.That(on.Told(), Is.EqualTo(
                "run event_monsterdie@3, run event_globalmonsterdie@0, reward Gnaw, hide Gnaw, leave Gnaw, "
                + "run event_monsterdie_finish@3"));
            Assert.That((on.Battle.Fighters.Contains(on.Gnaw), on.Gnaw.Spot), Is.EqualTo((false, (Spot)null)));
        }

        [Test]
        public void WhoStaysLyingThereKeepsHisSpot()
        {
            on.Others.Staying.Add("Gnaw");
            on.Kill(on.Gnaw);
            on.Tick();
            on.Doings.End("fall Gnaw");
            Assert.That((on.Battle.Fighters.Contains(on.Gnaw), on.Gnaw.Spot.Block.Number), Is.EqualTo((true, 3)));
        }

        [TestCase(Side.Party)]
        [TestCase(Side.Friend)]
        public void ForFriendsAnotherEntryIsRunAndNothingIsGiven(Side side)
        {
            Fighter one = on.Add("Chum", side, 5);
            on.Kill(one);
            on.Tick();
            on.Diary.Clear();
            on.Doings.End("fall Chum");
            Assert.That(on.Told(), Is.EqualTo(
                "run event_partydie@5, hide Chum, leave Chum, run event_monsterdie_finish@5"));
        }

        [Test]
        public void HisTurnsAndThoseAtHimAreOffWhenHeFalls()
        {
            on.Battle.Stops = 1;
            on.Turns.Choose(Turn.Strike(on.Vex, on.Gnaw));
            on.Turns.Choose(Turn.Strike(on.Gnaw, on.Vex));
            on.Turns.Choose(Turn.Item(on.Gnaw, on.Gnaw, TurnBattle.Thing("Bun")));
            on.Turns.Choose(Turn.Strike(on.Ora, on.Nib));
            on.Battle.Turn = Turn.Strike(on.Ora, on.Nib);
            on.Kill(on.Gnaw);
            on.Turns.EndTurn();
            Assert.That(on.Told("ready", "fall"), Is.EqualTo("ready Vex, ready Gnaw, fall Gnaw"));
            Assert.That((on.Waiting, on.Vex.Gauge), Is.EqualTo(("Ora Attack Nib", 1f)));

            // And once more when he has fallen, for what was chosen meanwhile.
            on.Turns.Choose(Turn.Strike(on.Vex, on.Gnaw));
            on.Doings.End("fall Gnaw");
            Assert.That(on.Told("ready", "hide", "leave", "reward"), Is.EqualTo(
                "reward Gnaw, ready Vex, hide Gnaw, leave Gnaw"));
            Assert.That(on.Waiting, Is.EqualTo("Ora Attack Nib"));
        }

        [Test]
        public void TurnsAreDroppedForOneWhoLeavesAndForASpot()
        {
            Spot free = on.Battle.SpotOf(5);
            on.Turns.Choose(Turn.Strike(on.Vex, on.Ora));
            on.Turns.Choose(Turn.Step(on.Nib, free));
            on.Turns.Choose(Turn.Use(on.Ora, free));
            on.Turns.Choose(Turn.Step(on.Gnaw, on.Battle.SpotOf(6)));
            on.Turns.Drop(free);
            Assert.That((on.Told(), on.Waiting), Is.EqualTo(("ready Nib, ready Ora", "Vex Attack Ora, Gnaw Move 6")));
            on.Turns.Choose(Turn.Own(on.Ora));
            on.Turns.Drop(on.Ora);
            Assert.That((on.Told(), on.Waiting), Is.EqualTo(("ready Vex", "Gnaw Move 6")));
        }

        [TestCase(new string[0], 3, 3)]
        [TestCase(new[] { "boss", "0" }, 3, 3)]
        [TestCase(new[] { "boss", "1" }, 2, 2)]
        [TestCase(new[] { "boss", "1", "normaldeath", "0" }, 2, 2)]
        [TestCase(new[] { "boss", "1", "normaldeath", "1" }, 3, 2)]
        [TestCase(new[] { "normaldeath", "1" }, 3, 3)]
        public void ABossIsCountedAsHeFallsOrWhenHeHasFallen(string[] marks, int falling, int fallen)
        {
            Fighter gnaw = on.Replace(on.Gnaw, marks);
            on.Battle.Bosses = 3;
            on.Kill(gnaw);
            on.Tick();
            Assert.That(on.Battle.Bosses, Is.EqualTo(falling));
            on.Talk.Doing["event_monsterdie@3"] = () => Assert.That(on.Battle.Bosses, Is.EqualTo(fallen));
            on.Doings.End("fall Gnaw");
            Assert.That(on.Battle.Bosses, Is.EqualTo(fallen));
        }

        [Test]
        public void NoneOfThePartyIsABossAndTheCountGoesBelowZero()
        {
            Fighter vex = on.Replace(on.Vex, "boss", "1");
            on.Kill(vex);
            on.Tick();
            Assert.That(on.Battle.Bosses, Is.EqualTo(-1));

            Fighter gnaw = on.Replace(on.Gnaw, "boss", "1");
            on.Kill(gnaw);
            on.Tick();
            Assert.That(on.Battle.Bosses, Is.EqualTo(-2));
        }

        [Test]
        public void WhoIsGoneAsHisFallEndsIsLeftAlone()
        {
            on.Kill(on.Gnaw);
            on.Tick();
            on.Turns.Remove(on.Gnaw);
            on.Diary.Clear();
            on.Doings.End("fall Gnaw");
            Assert.That(on.Told(), Is.Empty);
        }

        [Test]
        public void WhoComesBackToLifeCanDieAgain()
        {
            on.Kill(on.Vex);
            on.Tick();
            on.Doings.End("fall Vex");
            on.Vex.Member.Health = 9f;
            on.Vex.HasFallen = false;
            on.Tick();
            on.Kill(on.Vex);
            on.Diary.Clear();
            on.Tick();
            Assert.That(on.Told("fall"), Is.EqualTo("fall Vex"));

            // Ora is beaten too, but Vex still falls for the second time.
            on.Kill(on.Ora);
            on.Tick();
            on.Doings.End("fall Ora");
            on.Tick();
            Assert.That(on.Told("end"), Is.Empty);
            on.Doings.End("fall Vex");
            on.Tick();
            Assert.That(on.Told("end"), Is.EqualTo("end Lost"));
        }

        [Test]
        public void WhoHasOnlyGotHealthStaysBeaten()
        {
            on.Kill(on.Vex, on.Ora);
            on.Tick();
            on.Doings.End("fall Vex");
            on.Vex.Member.Health = 9f;
            on.Doings.End("fall Ora");
            on.Tick();
            Assert.That(on.Told("end"), Is.EqualTo("end Lost"));
        }

        [TestCase(true, "reward Gnaw, ")]
        [TestCase(false, "")]
        public void OneIsTakenOutOfTheBattle(bool isDead, string reward)
        {
            if (isDead)
            {
                on.Kill(on.Gnaw);
            }

            on.Others.Staying.Add("Gnaw");
            on.Battle.Bosses = 2;
            on.Battle.Stops = 1;
            on.Turns.Choose(Turn.Strike(on.Vex, on.Gnaw));
            on.Turns.Remove(on.Gnaw);
            Assert.That(on.Told(), Is.EqualTo(
                $"run event_monsterdie@3, run event_globalmonsterdie@0, {reward}ready Vex, hide Gnaw, remove Gnaw, "
                + "run event_monsterdie_finish@3"));
            Assert.That((on.Battle.Fighters.Contains(on.Gnaw), on.Gnaw.Spot, on.Gnaw.Member.Health, on.Battle.Bosses),
                Is.EqualTo((false, (Spot)null, 0f, 2)));
        }

        [Test]
        public void NothingIsGivenForOneWhoHasGotHealthWhileHeFell()
        {
            on.Kill(on.Gnaw);
            on.Tick();
            on.Diary.Clear();
            on.Gnaw.Member.Health = 9f;
            on.Doings.End("fall Gnaw");
            Assert.That(on.Told("run", "reward", "leave"), Is.EqualTo(
                "run event_monsterdie@3, run event_globalmonsterdie@0, leave Gnaw, run event_monsterdie_finish@3"));
        }

        [TestCase("event_monsterdie_start@3", "")]
        [TestCase("event_monsterdie@3", "fall Gnaw")]
        [TestCase("event_globalmonsterdie@0", "fall Gnaw")]
        [TestCase("event_monsterdie_finish@3", "fall Gnaw, reward Gnaw, leave Gnaw")]
        public void WhenAnEntryEndsTheBattleNothingMoreIsDone(string entry, string told)
        {
            on.Talk.Doing[entry] = () => on.Battle.Phase = Phase.Closing;
            on.Kill(on.Gnaw, on.Nib);
            on.Doings.AtOnce.Add("fall Gnaw");
            on.Tick();
            Assert.That(on.Told("fall", "reward", "leave", "end", "tick"), Is.EqualTo(
                "tick deeds" + (told.Length > 0 ? ", " + told : "")));
        }
    }
}

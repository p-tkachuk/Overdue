using System;
using NUnit.Framework;
using Overdue.Battles;

namespace Overdue.Tests
{
    /// <summary>When a battle is decided, and when it only seems so.</summary>
    public sealed class TurnDecisionTests
    {
        private TurnBattle on;

        [SetUp]
        public void SetUp() => on = new TurnBattle();

        [Test]
        public void ItIsWonWhenTheLastEnemyHasFallen()
        {
            on.Kill(on.Gnaw, on.Nib);
            on.Tick();
            on.Doings.End("fall Gnaw");
            on.Tick(2);
            Assert.That(on.Told("end"), Is.Empty);
            on.Doings.End("fall Nib");
            on.Diary.Clear();
            on.Tick();
            Assert.That(string.Join(", ", on.Diary), Is.EqualTo("tick deeds, end Won"));
            on.Diary.Clear();
            on.Tick();
            Assert.That(on.Told("end"), Is.Empty);
        }

        [Test]
        public void ItIsWonWhenTheLastEnemyIsTakenAway()
        {
            on.Turns.Remove(on.Gnaw);
            on.Turns.Remove(on.Nib);
            on.Tick();
            Assert.That(on.Told("end"), Is.EqualTo("end Won"));
        }

        [Test]
        public void NeitherFriendsNorWhoIsNoTargetHaveToBeBeaten()
        {
            on.Add("Chum", Side.Friend, 5);
            on.Add("Nest", Side.Enemy, 6, "notarget", "1");
            on.Turns.Remove(on.Gnaw);
            on.Tick();
            Assert.That(on.Told("end"), Is.Empty);
            on.Turns.Remove(on.Nib);
            on.Tick();
            Assert.That(on.Told("end"), Is.EqualTo("end Won"));
        }

        [Test]
        public void ABeatenEnemyWhoStaysIsNotInTheWay()
        {
            on.Others.Staying.Add("Gnaw");
            on.Turns.Remove(on.Nib);
            on.Kill(on.Gnaw);
            on.Tick();
            on.Doings.End("fall Gnaw");
            on.Tick();
            Assert.That(on.Told("end"), Is.EqualTo("end Won"));
        }

        [Test]
        public void ItIsLostWhenAllOfThePartyHaveFallen()
        {
            on.Add("Chum", Side.Friend, 5);
            on.Kill(on.Vex, on.Ora);
            on.Tick();
            on.Doings.End("fall Vex");
            on.Tick(2);
            Assert.That(on.Told("end"), Is.Empty);
            on.Doings.End("fall Ora");
            on.Tick();
            Assert.That(on.Told("end"), Is.EqualTo("end Lost"));
        }

        [Test]
        public void WhenBothSidesAreBeatenItIsLost()
        {
            on.Kill(on.Vex, on.Ora, on.Gnaw, on.Nib);
            on.Tick();
            foreach (string name in new[] { "Gnaw", "Nib", "Vex", "Ora" })
            {
                on.Doings.End("fall " + name);
            }

            on.Tick();
            Assert.That(on.Told("end"), Is.EqualTo("end Lost"));
        }

        [TestCase(0, "end Won")]
        [TestCase(1, "")]
        public void WithBossesOnlyTheyCount(int bosses, string told)
        {
            on.Battle.Bosses = bosses;
            if (bosses > 0)
            {
                on.Turns.Remove(on.Gnaw);
                on.Turns.Remove(on.Nib);
            }

            on.Tick();
            Assert.That(on.Told("end"), Is.EqualTo(told));
        }

        [Test]
        public void ItIsDecidedWhileTheTimeStandsStill()
        {
            on.Battle.Bosses = 0;
            on.Battle.Stops = 3;
            on.Tick();
            Assert.That(on.Told("end"), Is.EqualTo("end Won"));
        }

        [Test]
        public void WhileAllArriveItIsOnlyLookedWhetherItIsDecided()
        {
            on.Battle.Phase = Phase.Arriving;
            on.Gnaw.Gauge = 1f;
            on.Kill(on.Nib);
            on.Turns.Choose(Turn.Strike(on.Vex, on.Gnaw));
            on.Tick();
            Assert.That(string.Join(", ", on.Diary), Is.EqualTo("tick deeds, tick spells"));

            on.Battle.Bosses = 0;
            on.Tick();
            Assert.That(on.Told("end"), Is.EqualTo("end Won"));
        }

        [Test]
        public void WhileTheLastOneFallsNoTurnBeginsButInTheTickInWhichHeDies()
        {
            on.Turns.Remove(on.Nib);
            on.Kill(on.Gnaw);
            on.Turns.Choose(Turn.Strike(on.Vex, on.Ora));
            on.Turns.Choose(Turn.Strike(on.Ora, on.Vex));
            on.Tick();
            Assert.That((on.Doings.Open, on.Battle.Stops), Is.EqualTo(("fall Gnaw, Vex Attack Ora", 2)));

            // The end of a turn finds once more that it seems decided.
            on.Doings.End("Vex Attack Ora");
            on.Tick(3);
            Assert.That((on.Waiting, on.Battle.Stops), Is.EqualTo(("Ora Attack Vex", 2)));
        }

        [TestCase(true, 0)]
        [TestCase(false, 1)]
        public void WhoComesWhileTheLastOneFallsFindsTheTimeStandingUnlessItIsMended(bool isMended, int stops)
        {
            on.Choices.MendsBattles = isMended;
            on.Turns.Remove(on.Nib);
            on.Kill(on.Gnaw);
            on.Tick();
            on.Add("Late", Side.Enemy, 5);
            on.Tick();

            Assert.That(on.Battle.Stops, Is.EqualTo(stops));
        }

        [Test]
        public void WithTheMendTheTimeStillStandsUntilTheLastOneHasFallen()
        {
            on.Choices.MendsBattles = true;
            on.Turns.Remove(on.Nib);
            on.Kill(on.Gnaw);
            on.Turns.Choose(Turn.Strike(on.Vex, on.Ora));
            on.Tick();
            on.Doings.End("Vex Attack Ora");
            on.Tick(3);
            Assert.That(on.Battle.Stops, Is.EqualTo(1));

            // Entries can take a stop away that is not theirs.
            on.Battle.Stops = 0;
            on.Tick();
            Assert.That(on.Battle.Stops, Is.EqualTo(1));
            on.Doings.End("fall Gnaw");
            on.Tick();
            Assert.That(on.Told("end"), Is.EqualTo("end Won"));
        }

        [TestCase("nobody", 0)]
        [TestCase("one enemy", 0)]
        [TestCase("all enemies", 1)]
        [TestCase("all enemies but a friend", 0)]
        [TestCase("all enemies but no target", 0)]
        [TestCase("the party", 1)]
        [TestCase("a boss, one left", 1)]
        [TestCase("a boss, two left", 0)]
        [TestCase("two bosses, one left", 0)]
        [TestCase("no boss, one left", 0)]
        [TestCase("all enemies, one left", 0)]
        public void ItSeemsDecided(string who, int stops)
        {
            Fighter chief = on.Add("Chief", Side.Enemy, 5, "boss", "1", "normaldeath", "1");
            Fighter other = on.Add("Other", Side.Enemy, 6, "boss", "1", "normaldeath", "1");
            if (who.EndsWith("left"))
            {
                on.Battle.Bosses = who.Contains("one left") ? 1 : 2;
            }

            switch (who.Split(',')[0])
            {
                case "one enemy":
                case "no boss":
                    on.Kill(on.Gnaw);
                    break;
                case "all enemies but a friend":
                    on.Add("Chum", Side.Friend, 1);
                    goto case "all enemies";
                case "all enemies but no target":
                    on.Add("Nest", Side.Enemy, 1, "notarget", "1");
                    goto case "all enemies";
                case "all enemies":
                    on.Kill(on.Gnaw, on.Nib, chief, other);
                    break;
                case "the party":
                    on.Kill(on.Vex, on.Ora);
                    break;
                case "a boss":
                    on.Kill(chief);
                    break;
                case "two bosses":
                    on.Kill(chief, other);
                    break;
            }

            // Asked by the end of nobody's turn, which itself takes one stop away.
            on.Battle.Stops = 1;
            on.Turns.EndTurn();
            Assert.That(on.Battle.Stops, Is.EqualTo(stops));
        }
    }
}

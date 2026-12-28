using System.Linq;
using NUnit.Framework;
using Overdue.Battles;
using Overdue.Chance;
using Overdue.Holding;
using Overdue.Stories;

namespace Overdue.Tests
{
    /// <summary>From the words of a dialog to the opening.</summary>
    public sealed class BoutBeginTests
    {
        private const string INTRO = "event_globalintroboth=1:1";

        [Test]
        public void ABattleIsMadeInOrder()
        {
            var bout = new BoutBattle(INTRO, "sequence=1:2");
            bout.Story.PlayedInBattles = 77;

            Assert.That(bout.While(() => Assert.That(bout.Begin(), Is.True)), Is.EqualTo(new[]
            {
                "read ../battle/cellar/cellar7/cellar7", "lay", "stage begins", "monster Gnaw 41", "bring Gnaw 41",
                "monster Blot 42", "bring Blot 42", "commands take cellar7", "turns begin", "deeds begin",
                "spells begin", "run 1:1", "run 1:2",
            }));
            Assert.That(bout.Run.Current, Is.SameAs(bout.Battle));
            Assert.That(bout.Battle.Name, Is.EqualTo("cellar7"));
            Assert.That(bout.Battle.Phase, Is.EqualTo(Phase.Opening));
            Assert.That(bout.Battle.Stops, Is.EqualTo(1));
            Assert.That(bout.Battle.Bosses, Is.EqualTo(-1));
            Assert.That(bout.Names, Is.EqualTo(new[] { "Gnaw", "Blot" }));
            Assert.That(bout.Battle.Fighters.Select(one => one.Spot), Is.All.Null);
            Assert.That(bout.Held, Is.EqualTo(Things.Keys | Things.Leader));
            Assert.That(bout.Story.PlayedInBattles, Is.Zero);
        }

        [Test]
        public void WithoutAnEntryForItTheOpeningEndsAtOnce()
        {
            var bout = new BoutBattle("sequence=1:2");
            bout.Talk.Doing["1:2"] = () => Assert.That(bout.Battle.Phase, Is.EqualTo(Phase.Opening));

            Assert.That(bout.While(() => bout.Begin()), Does.Contain("run 1:2").And.Contain("view begins"));
            Assert.That(bout.Battle.Phase, Is.EqualTo(Phase.Arriving));
        }

        [Test]
        public void ItsOwnEntriesCanEndTheOpeningAndTheBattle()
        {
            var bout = new BoutBattle(INTRO, "sequence=1:2");
            bout.Talk.Doing["1:1"] = () => bout.Asks.EndOpening();
            bout.Begin();
            Assert.That(bout.Battle.Phase, Is.EqualTo(Phase.Arriving));
            Assert.That(bout.Diary, Does.Contain("run 1:2"));

            bout = new BoutBattle(INTRO, "sequence=1:2");
            bout.Talk.Doing["1:1"] = () => bout.Asks.End(Outcome.Ended);
            Assert.That(bout.Begin(), Is.True);
            Assert.That(bout.Run.Current, Is.Null);
            Assert.That(bout.Diary, Does.Not.Contain("run 1:2").And.Not.Contain("view begins"));

            bout = new BoutBattle("sequence=1:2");
            bout.Talk.Doing["1:2"] = () => bout.Asks.End(Outcome.Ended);
            Assert.That(bout.Begin(), Is.True);
            Assert.That(bout.Diary, Does.Not.Contain("view begins"));
        }

        [TestCase("7 AMBUSH", "ByEnemies")]
        [TestCase("  7   Preemptive now", "ByParty")]
        [TestCase("7 ambushed", "None")]
        [TestCase("7th", "None")]
        public void TheSecondWordSaysWhoIsSurprised(string words, string surprise)
        {
            var bout = new BoutBattle();
            bout.Begin(words);
            Assert.That(bout.Diary.Single(line => line.StartsWith("gauges ")), Does.StartWith($"gauges {surprise}:"));
        }

        [TestCase("")]
        [TestCase("ambush")]
        public void WithoutANumberItIsTheBattleZero(string words)
        {
            var bout = new BoutBattle(INTRO);
            Assert.That(bout.Begin(words), Is.False);
            Assert.That(bout.Log, Is.Not.Empty);
            Assert.That(bout.Diary, Is.Empty);
            Assert.That(bout.Held, Is.EqualTo(Things.None));

            bout.Stage.Layouts["cellar0"] = bout.Stage.Layouts["cellar7"];
            Assert.That(bout.Begin(words), Is.True);
            Assert.That(bout.Battle.Name, Is.EqualTo("cellar0"));
        }

        [Test]
        public void NoBattleBeginsWhileAnotherGoesOnOrItsPagesAreOpen()
        {
            var bout = new BoutBattle(INTRO);
            bout.Stage.Layouts["cellar8"] = bout.Stage.Layouts["cellar7"];
            bout.Begin();
            Assert.That(bout.While(() => Assert.That(bout.Begin("8"), Is.False)), Is.Empty);
            Assert.That(bout.Log, Has.Count.EqualTo(1));
            Assert.That(bout.Run.Current.Name, Is.EqualTo("cellar7"));

            bout = new BoutBattle(INTRO);
            bout.Course.IsOpen = true;
            Assert.That(bout.Begin(), Is.False);
            Assert.That(bout.Log, Has.Count.EqualTo(1));
        }

        [Test]
        public void ABattleThatWasFoughtDoesNotBegin()
        {
            var bout = new BoutBattle(INTRO);
            bout.Story.Fought.Add(new FoughtBattle("Cellar7", false));
            Assert.That(bout.Begin(), Is.False);
            Assert.That(bout.Diary, Is.Empty);
            Assert.That(bout.Log, Is.Empty);
        }

        [Test]
        public void ARecordIsDrawnOnlyFromSeveral()
        {
            string[] names = { "Gnaw", "Blot", "Snarl" };
            var bout = new BoutBattle(INTRO);
            for (int number = 43; number < 50; number++)
            {
                bout.Add(BlockKind.Fighter, number, "targetname=corner", names[0], names[1], names[2]);
            }

            // For who has no spot a number is drawn too.
            bout.Words(44)["targetname"] = "nowhere";
            bout.Begin();
            var dice = new Dice(BoutBattle.SEED);
            string[] drawn = Enumerable.Range(0, 7).Select(_ => names[dice.Below(3)]).ToArray();
            Assert.That(bout.Names.Skip(2), Is.EqualTo(drawn.Where((_, at) => at != 1)));
        }

        [Test]
        public void WhoHasNoRecordOrSpotOrBodyIsLeftOut()
        {
            var bout = new BoutBattle(INTRO);
            bout.Know("Wisp");
            bout.Stage.Bodiless.Add("Wisp");
            bout.Add(BlockKind.Fighter, 43, "targetname=corner", "Nobody");
            bout.Add(BlockKind.Fighter, 44, "targetname=nowhere", "Snarl");
            bout.Add(BlockKind.Fighter, 45, "Snarl");
            bout.Add(BlockKind.Fighter, 46, "targetname=corner", "Wisp");
            bout.Words(BoutBattle.FREE).Remove("message");
            bout.Add(BlockKind.Spot, 32, "message=corner");

            Assert.That(bout.Begin(), Is.True);
            Assert.That(bout.Names, Is.EqualTo(new[] { "Gnaw", "Blot" }));
            Assert.That(bout.Diary.Count(line => line.StartsWith("bring ")), Is.EqualTo(3));
            Assert.That(bout.Log, Has.Count.EqualTo(3));
        }

        [Test]
        public void TheOthersAreGoneFromTheMapUnlessItIsRepeated()
        {
            var bout = new BoutBattle(INTRO);
            bout.Story.Gone.All.Add(new GoneThings(1, "a", "b"));
            bout.Talk.Doing["1:1"] = () =>
            {
                Assert.That(bout.Story.Gone.All, Has.Count.EqualTo(1));
                bout.Asks.End(Outcome.Ended);
            };
            bout.Begin();
            GoneThings gone = bout.Story.Gone.All[1];
            Assert.That(gone.Map, Is.EqualTo(Gone.NumberOf("cellar")));
            Assert.That(gone.Key + " " + gone.Value, Is.EqualTo("battlegroupname cellar7"));

            bout = new BoutBattle(INTRO, "repeat=0");
            bout.Begin();
            Assert.That(bout.Story.Gone.All, Is.Empty);
        }

        [TestCase("bosses=3", 3)]
        [TestCase("bosses=2.5 of them", 2)]
        [TestCase("bosses=0", 0)]
        [TestCase("none=1", 5)]
        public void TheArenaSaysHowManyBossesThereAreBehindItsEntries(string word, int count)
        {
            var bout = new BoutBattle(INTRO, "sequence=1:2", word);
            bout.Talk.Doing["1:1"] = () =>
            {
                Assert.That(bout.Battle.Bosses, Is.EqualTo(-1));
                bout.Battle.Bosses = 5;
            };
            bout.Talk.Doing["1:2"] = () => Assert.That(bout.Battle.Bosses, Is.EqualTo(5));
            bout.Begin();
            Assert.That(bout.Battle.Bosses, Is.EqualTo(count));
        }

        [Test]
        public void TheOpeningThatEndsAtOnceKnowsOfTheBosses()
        {
            var bout = new BoutBattle("bosses=2", "event_start=2:1");
            bout.Talk.Doing["2:1"] = () =>
            {
                Assert.That(bout.Battle.Bosses, Is.EqualTo(2));
                Assert.That(bout.Story.Gone.All, Is.Empty);
            };
            bout.Begin();
            Assert.That(bout.Diary, Does.Contain("run 2:1"));
            Assert.That(bout.Story.Gone.All, Has.Count.EqualTo(1));
        }
    }
}

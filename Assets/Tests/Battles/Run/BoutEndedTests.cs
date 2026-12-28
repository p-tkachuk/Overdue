using System.Linq;
using NUnit.Framework;
using Overdue.Battles;
using Overdue.Holding;
using Overdue.Parties;
using Overdue.Stories;

namespace Overdue.Tests
{
    /// <summary>A battle that a dialog ends, or a line of the console, and what comes behind any battle.</summary>
    public sealed class BoutEndedTests
    {
        private const string WINS = "event_globalwin=5:2", GAMEOVER = "gameover_sequence=6:1";

        [Test]
        public void ADialogEndsABattleAtOnce()
        {
            var bout = new BoutBattle(GAMEOVER, WINS);
            bout.Fight();
            bout.Battle.Booty.Drops.Add(new Drop(7, new[] { new DroppedThings("Lamp") }));
            bout.Battle.Booty.Drops.Add(new Drop(4));
            bout.Talk.Doing["5:2"] = () =>
            {
                Assert.That(bout.Run.Current, Is.Null);
                Assert.That(bout.Held, Is.EqualTo(Things.None));
                Assert.That(bout.Story.Fought, Has.Count.EqualTo(1));
            };

            Assert.That(bout.While(() => bout.Asks.End(Outcome.Ended)), Is.EqualTo(new[]
            {
                "battle's music ends at once", "deeds stop", "spells stop", "view ends", "release Pim",
                "release Vex", "release Ora", "deeds end", "stage ends", "commands let go", "line up",
                "share Ended: 11 and 0 things, all live", "run 5:2",
            }));
        }

        [Test]
        public void AVictoryIsGivenToThoseWhoLive()
        {
            var bout = new BoutBattle(GAMEOVER, WINS);
            bout.Know("Snarl", "friend");
            bout.Know("Wisp");
            bout.Add(BlockKind.Fighter, 43, "targetname=corner", "Snarl");
            bout.Add(BlockKind.Fighter, 44, "targetname=corner", "Wisp");
            bout.Fight();
            bout.Battle.Booty.Experience = 30;
            bout.Stage.Drops.Enqueue(new Drop(7, new[] { new DroppedThings("Lamp") }));
            bout.Who("Blot").Member.Health = 0f;
            bout.Who("Vex").Member.Health = 0f;

            Assert.That(bout.While(() => bout.Asks.GiveVictory()), Is.EqualTo(new[]
            {
                "reward Gnaw", "reward Wisp", "gains Pim 230", "gains Ora 230", "battle's music ends at once",
                "deeds stop", "spells stop", "view ends", "release Pim", "release Vex", "release Ora", "deeds end",
                "stage ends", "commands let go", "line up", "share Ended: 7 and 0 things, all live",
            }));
            Assert.That(bout.Held, Is.EqualTo(Things.None));
            Assert.That(bout.Story.Fought, Has.Count.EqualTo(1));
            Assert.That(bout.While(() => bout.Asks.GiveVictory()), Is.Empty);
        }

        [Test]
        public void ABattleCanEndInItsOpening()
        {
            var bout = new BoutBattle("event_globalintroboth=1:1");
            bout.Begin();
            bout.Asks.End(Outcome.Ended);
            Assert.That(bout.Run.Current, Is.Null);
            Assert.That(bout.Held, Is.EqualTo(Things.None));
            Assert.That(bout.While(() => bout.Asks.EndOpening()), Is.Empty);
        }

        [TestCase("none=1", false)]
        [TestCase("repeat=0", true)]
        public void ABattleIsNotedAsFoughtOnce(string word, bool isRepeated)
        {
            var bout = new BoutBattle(word);
            bout.Story.Fought.Add(new FoughtBattle("cellar1", false));
            bout.Fight();
            bout.Asks.End(Outcome.Ended);
            Assert.That(bout.Story.Fought[1].IsRepeated, Is.EqualTo(isRepeated));

            bout = new BoutBattle(word);
            bout.Fight();
            bout.Story.Fought.Add(new FoughtBattle("CELLAR7", false));
            bout.Asks.End(Outcome.Ended);
            Assert.That(bout.Story.Fought, Has.Count.EqualTo(1));
        }

        [TestCase(Outcome.Ended)]
        [TestCase(Outcome.Won)]
        public void AnotherBattleCanBeginOutOfTheLastEntry(Outcome outcome)
        {
            var bout = new BoutBattle(WINS, "bosses=0");
            bout.Stage.Layouts["cellar8"] = bout.Stage.Layouts["cellar7"];
            bout.Fight();
            Battle first = bout.Battle;
            ICourse old = bout.Asks;
            bout.Talk.Doing["5:2"] = () => Assert.That(bout.Begin("8"), Is.True);
            old.End(outcome);
            bout.Course.ClosePages?.Invoke();

            Assert.That(bout.Run.Current, Is.SameAs(bout.Battle).And.Not.SameAs(first));
            Assert.That(bout.Battle.Name, Is.EqualTo("cellar8"));
            Assert.That(bout.Battle.Phase, Is.EqualTo(Phase.Arriving));
            Assert.That(bout.Held, Is.EqualTo(Things.Keys | Things.Leader | Things.Pointer | Things.View));

            // Whoever still has the course of the first one changes nothing in the second.
            Assert.That(bout.While(() =>
            {
                old.EndTurn();
                old.End(Outcome.Lost);
                old.Swap("Vex", null);
            }), Is.Empty);
        }

        [Test]
        public void WhatIsAboutTurnsIsHandedOnUntilTheEnd()
        {
            var bout = new BoutBattle("some=7:1");
            bout.Fight();
            Fighter vex = bout.Who("Vex");
            Spot spot = bout.Spot(BoutBattle.FREE);
            void AskAll()
            {
                Assert.That(bout.Asks.CanChoose(vex), Is.EqualTo(bout.Battle.Phase == Phase.Fighting));
                bout.Asks.ChooseFor(vex);
                bout.Asks.Choose(Turn.Own(vex));
                bout.Asks.EndStep();
                bout.Asks.EndTurn();
                bout.Asks.Exchange(spot, spot);
                bout.Asks.Remove(vex);
                bout.Asks.Tell(bout.Battle.Layout.Arena, "some");
            }

            Assert.That(bout.While(AskAll), Is.EqualTo(new[]
            {
                "can choose", "choose for", "choose", "end step", "end turn", "exchange", "take out Vex", "run 7:1",
            }));
            bout.Asks.End(Outcome.Won);
            Assert.That(bout.While(AskAll), Is.EqualTo(new[] { "run 7:1" }));
        }
    }
}

using System;
using System.Linq;
using NUnit.Framework;
using Overdue.Battles;
using Overdue.Holding;
using Overdue.Stories;

namespace Overdue.Tests
{
    /// <summary>Ticks, frames and the end of the level.</summary>
    public sealed class BoutLevelTests
    {
        private const string INTRO = "event_globalintroboth=1:1";

        [Test]
        public void TheTurnsHaveTheirTicksWhileItIsFought()
        {
            var bout = new BoutBattle(INTRO, "event_globalbattlestart=4:1");
            Assert.That(bout.While(() => bout.Run.Tick()), Is.Empty);
            bout.Begin();
            Assert.That(bout.While(() => bout.Run.Tick()), Is.EqualTo(new[] { "stage ticks" }));
            bout.Asks.EndOpening();
            Assert.That(bout.While(() => bout.Run.Tick()), Is.EqualTo(new[] { "stage ticks", "turns tick" }));
            bout.AllArrive();
            Assert.That(bout.Battle.Phase, Is.EqualTo(Phase.Fighting));
            Assert.That(bout.While(() => bout.Run.Tick()), Is.EqualTo(new[] { "stage ticks", "turns tick" }));
            bout.Asks.End(Outcome.Won);
            Assert.That(bout.While(() => bout.Run.Tick()), Is.EqualTo(new[] { "stage ticks" }));
            bout.Theatre.Last.Then();
            Assert.That(bout.While(() => bout.Run.Tick()), Is.Empty);
        }

        [Test]
        public void TheViewGoesOnBehindTheTurns()
        {
            var bout = new BoutBattle(INTRO);
            bout.Clock.Advance(0.05f, false, false);
            Assert.That(bout.While(() => bout.Run.Frame()), Is.Empty);
            bout.Begin();
            Assert.That(bout.While(() => bout.Run.Frame()), Is.Empty);
            bout.Asks.EndOpening();
            Assert.That(bout.While(() => bout.Run.Frame()), Is.EqualTo(new[] { "turns go on", "view goes on" }));
            Assert.That(bout.Battle.IsStill, Is.True);
            Assert.That(new[] { bout.Course.Seconds, bout.Stage.Seconds }, Is.All.EqualTo(0.05f));
            bout.Course.InTurns = () => bout.Asks.End(Outcome.Won);
            Assert.That(bout.While(() => bout.Run.Frame()), Does.Not.Contain("view goes on"));
            Assert.That(bout.While(() => bout.Run.Frame()), Is.Empty);
        }

        [Test]
        public void TheTimeOfTheBattleIsCountedWhileItGoesOn()
        {
            var bout = new BoutBattle();
            bout.Begin();
            bout.Clock.Advance(0.0125f, false, false);
            bout.Run.Frame();
            Assert.That(bout.Story.PlayedInBattles, Is.Zero);
            bout.AllArrive();

            // What a turn stops counts from the next frame on.
            bout.Course.InTurns = () => bout.Battle.Stops = 1;
            bout.Run.Frame();
            Assert.That(bout.Story.PlayedInBattles, Is.EqualTo(12));
            bout.Run.Frame();
            Assert.That(bout.Story.PlayedInBattles, Is.EqualTo(12));
            bout.Course.InTurns = null;
            bout.Battle.Stops = 0;
            bout.Run.Frame();
            Assert.That(bout.Story.PlayedInBattles, Is.EqualTo(25));
        }

        [Test]
        public void ABattleIsBrokenOffWithItsLevel()
        {
            var bout = new BoutBattle("event_globalbattleclose=5:1", "event_globalwin=5:2");
            bout.Fight();
            ICourse course = bout.Asks;
            Assert.That(bout.While(() => bout.Run.Leave()), Is.EqualTo(new[]
            {
                "deeds stop", "spells stop", "view ends", "release Pim", "release Vex", "release Ora", "deeds end",
                "stage ends", "commands let go", "battle's music ends", "level's music goes on",
            }));
            Assert.That(bout.Run.Current, Is.Null);
            Assert.That(bout.Held, Is.EqualTo(Things.None));
            Assert.That(bout.Story.Fought, Is.Empty);
            Assert.That(bout.While(() =>
            {
                bout.Run.Leave();
                course.End(Outcome.Ended);
                bout.Stage.Layouts["cellar8"] = bout.Stage.Layouts["cellar7"];
                Assert.That(bout.Begin("8"), Is.False);
                bout.Run.Tick();
                bout.Run.Frame();
            }), Is.Empty);
        }

        [Test]
        public void ItIsBrokenOffInItsOpeningAndInItsEndToo()
        {
            var bout = new BoutBattle(INTRO);
            bout.Begin();
            Assert.That(bout.While(() => bout.Run.Leave()), Does.Contain("deeds stop").And.Contain("stage ends")
                .And.Not.Contain("level's music goes on"));
            Assert.That(bout.Held, Is.EqualTo(Things.None));

            bout = new BoutBattle();
            bout.Fight();
            bout.Asks.End(Outcome.Won);
            Assert.That(bout.While(() => bout.Run.Leave()),
                Does.Contain("stage ends").And.Not.Contain("release Vex").And.Not.Contain("deeds stop"));
            Assert.That(bout.While(() => bout.Theatre.Last.Then()), Is.Empty);
            Assert.That(bout.Story.Fought, Is.Empty);
        }

        [Test]
        public void AfterALossTheLeaderIsLetGoAndTheMusicGoesOnWithTheLevel()
        {
            var bout = new BoutBattle();
            bout.Theatre.IsOverAtOnce = true;
            bout.Fight();
            bout.Asks.End(Outcome.Lost);
            Assert.That(bout.Held, Is.EqualTo(Things.Leader));
            Assert.That(bout.While(() => bout.Run.Leave()),
                Is.EqualTo(new[] { "battle's music ends", "level's music goes on" }));
            Assert.That(bout.Held, Is.EqualTo(Things.None));
        }

        [Test]
        public void MusicThatGoesOnAlreadyIsLeftAlone()
        {
            var bout = new BoutBattle("bosses=0");
            bout.Fight();
            bout.Asks.End(Outcome.Won);
            Action close = bout.Course.ClosePages;
            close();
            Assert.That(bout.While(() => bout.Run.Leave()), Is.EqualTo(new[] { "battle's music ends" }));

            bout = new BoutBattle("bosses=0");
            bout.Fight();
            bout.Asks.End(Outcome.Won);
            bout.Course.IsOpen = true;
            Assert.That(bout.While(() => bout.Run.Leave()),
                Is.EqualTo(new[] { "pages shut", "battle's music ends", "level's music goes on" }));
            Assert.That(bout.While(() => bout.Course.ClosePages()), Is.Empty);
        }

        [Test]
        public void RepeatedBattlesCanBeFoughtAgainInTheNextLevel()
        {
            var bout = new BoutBattle();
            foreach (string name in new[] { "one", "two", "three", "four" })
            {
                bout.Story.Fought.Add(new FoughtBattle(name, name.StartsWith("t", StringComparison.Ordinal)));
            }

            bout.Run.Leave();
            Assert.That(bout.Story.Fought.Select(one => one.Name), Is.EqualTo(new[] { "one", "four" }));
        }
    }
}

using System.Linq;
using NUnit.Framework;
using Overdue.Battles;
using Overdue.Chance;
using Overdue.Holding;
using Overdue.Parties;
using Overdue.Stories;

namespace Overdue.Tests
{
    /// <summary>A battle that is won or lost.</summary>
    public sealed class BoutEndTests
    {
        private const string CLOSES = "event_globalbattleclose=5:1", WINS = "event_globalwin=5:2";

        private static readonly string[] CLOSING =
        {
            "battle's music ends at once", "run 5:1", "deeds stop", "spells stop", "view ends", "release Pim",
            "release Vex", "release Ora",
        };

        private static readonly string[] OVER = { "deeds end", "stage ends", "commands let go", "line up" };

        [Test]
        public void AVictoryIsShownAndThenItsPages()
        {
            var bout = new BoutBattle(CLOSES, WINS);
            bout.Fight();
            bout.Battle.Stops = 4;
            bout.Battle.Choosing = bout.Who("Vex");
            bout.Battle.Waiting.Add(Turn.Own(bout.Who("Vex")));
            bout.Talk.Doing["5:1"] = () => Assert.That(bout.Battle.Phase, Is.EqualTo(Phase.Closing));

            Assert.That(bout.While(() => bout.Asks.End(Outcome.Won)), Is.EqualTo(CLOSING.Concat(new[]
            {
                "battle's music plays music/mp3/anoxwin.mp3", "scene battle/win over character_pim",
            })));
            Assert.That(bout.Run.Current, Is.SameAs(bout.Battle));
            Assert.That(bout.Battle.Stops, Is.EqualTo(1));
            Assert.That(bout.Battle.Choosing, Is.Null);
            Assert.That(bout.Battle.Waiting, Is.Empty);
            Assert.That(bout.Held, Is.EqualTo(Things.Keys | Things.Leader | Things.Pointer));
            Assert.That(bout.Theatre.Last.Target, Is.SameAs(bout.Theatre.Last.Source));
            Assert.That(bout.Theatre.Last.IsAmbient || bout.Theatre.Last.Loops || bout.Theatre.Last.GlidesBack,
                Is.False);

            Assert.That(bout.While(() => bout.Theatre.Last.Then()), Is.EqualTo(OVER.Concat(new[]
            {
                "battle's music ends",
                "battle's music plays Music/MP3/battlebooty/Battle_Booty.mp3 again and again", "pages open",
                "share Won: 0 and 0 things, all live",
            })));
            Assert.That(bout.Run.Current, Is.Null);
            Assert.That(bout.Held, Is.EqualTo(Things.Keys | Things.Leader | Things.Pointer));
            Assert.That(bout.Story.Fought.Single().Name, Is.EqualTo("cellar7"));

            bout.Talk.Doing["5:2"] = () => Assert.That(bout.Held, Is.EqualTo(Things.None));
            Assert.That(bout.While(() => bout.Course.ClosePages()),
                Is.EqualTo(new[] { "battle's music ends in 2", "level's music goes on", "run 5:2" }));
            Assert.That(bout.Held, Is.EqualTo(Things.None));
        }

        [TestCase("none=1", "", "battle's music ends at once")]
        [TestCase("none=1", "drums", "battle's music ends at once")]
        [TestCase("none=1", "drums.mp3", "battle's music ends")]
        [TestCase("none=1", "music/mp3/bricks/bricks_combat_2_0.mp3", "battle's music ends")]
        [TestCase("music=cave.mp3", "", "battle's music ends")]
        public void OnlyTheUsualTrackEndsAtOnce(string word, string ofDialogs, string ends)
        {
            var bout = new BoutBattle(word);
            bout.Talk.Texts["BattleMusicOverride$"] = ofDialogs;
            bout.Fight();
            Assert.That(bout.While(() => bout.Asks.End(Outcome.Won)).First(), Is.EqualTo(ends));

            // A dialog can end it before there is any track.
            bout = new BoutBattle(word, "event_globalintroboth=5:3");
            bout.Begin();
            Assert.That(bout.Battle.Phase, Is.EqualTo(Phase.Opening));
            Assert.That(
                bout.While(() => bout.Asks.End(Outcome.Ended)).First(), Is.EqualTo("battle's music ends"));
        }

        [Test]
        public void TheFirstWhoLivesOrHasShieldsUpCheers()
        {
            var bout = new BoutBattle();
            bout.Fight();
            bout.Who("Pim").Member.Health = 0f;
            bout.Who("Vex").Member.Health = 0f;
            bout.Asks.End(Outcome.Won);
            Assert.That(bout.Diary, Does.Contain("scene battle/win over character_ora"));

            bout = new BoutBattle();
            bout.Fight();
            bout.Who("Pim").Member.Health = 0f;
            bout.Who("Vex").Member.Health = 0f;
            bout.Who("Vex").Member.Shields = 1;
            bout.Asks.End(Outcome.Won);
            Assert.That(bout.Diary, Does.Contain("scene battle/win over character_vex"));
        }

        [Test]
        public void WhenAllBossesHaveFallenNobodyCheers()
        {
            var bout = new BoutBattle("bosses=1");
            bout.Fight();
            bout.Battle.Bosses = 0;
            bout.Asks.End(Outcome.Won);
            Assert.That(bout.Theatre.Last, Is.Null);
            Assert.That(bout.Diary, Does.Contain("pages open").And.Not.Contain(
                "battle's music plays music/mp3/anoxwin.mp3"));

            bout = new BoutBattle("bosses=1");
            bout.Fight();
            bout.Asks.End(Outcome.Won);
            Assert.That(bout.Theatre.Last, Is.Not.Null);
        }

        [Test]
        public void ASceneThatCannotBePlayedHoldsNothingUp()
        {
            var bout = new BoutBattle();
            bout.Theatre.IsOverAtOnce = true;
            bout.Fight();
            bout.Asks.End(Outcome.Won);
            Assert.That(bout.Diary.Last(), Does.StartWith("share Won"));
            Assert.That(bout.Diary.Last(line => line.Contains("plays")), Does.Contain("Battle_Booty"));
        }

        [TestCase("Ora")]
        [TestCase("Pim")]
        public void ALossIsShownOverTheOneWhoWasAsked(string asked)
        {
            var bout = new BoutBattle(CLOSES, WINS);
            bout.Fight();
            bout.Course.Asked = bout.Who(asked);
            bout.Talk.Doing["5:1"] = () => bout.Course.Asked = null;
            foreach (string name in new[] { "Vex", "Ora", "Pim" })
            {
                bout.Who(name).Member.Health = 0f;
            }

            Assert.That(bout.While(() => bout.Asks.End(Outcome.Lost)), Is.EqualTo(CLOSING.Concat(new[]
            {
                "battle's music plays music/mp3/anox_little_lose.mp3",
                "scene battle/lose over character_" + asked.ToLowerInvariant(),
            })));
            Assert.That(bout.While(() => bout.Theatre.Last.Then()), Is.EqualTo(OVER.Concat(new[]
            {
                "share Lost: 0 and 0 things, all live", "run 986:1",
            })));
            Assert.That(bout.Run.Current, Is.Null);
            Assert.That(bout.Held, Is.EqualTo(Things.Leader));
            Assert.That(bout.Story.Fought, Is.Empty);
            Assert.That(bout.Talk.Numbers, Is.Empty);
        }

        [TestCase(0)]
        [TestCase(1)]
        [TestCase(2)]
        [TestCase(3)]
        [TestCase(4)]
        [TestCase(5)]
        public void ElseChanceSaysOverWhom(int more)
        {
            // Who was asked last is from another battle. Of the three places one is empty, and is thrown again.
            var bout = new BoutBattle();
            bout.Words(BoutBattle.START2)["message"] = "elsewhere";
            for (int number = 0; number < more; number++)
            {
                bout.Add(BlockKind.Fighter, 60 + number, "targetname=corner", "Gnaw", "Blot");
            }

            bout.Fight();
            bout.Course.Asked = new Fighter(new Member("Vex"), null, Side.Party, 1, null);
            var dice = new Dice(BoutBattle.SEED);
            for (int number = 0; number < more; number++)
            {
                dice.Below(2);
            }

            int place = dice.Below(3);
            while (place == 1)
            {
                place = dice.Below(3);
            }

            bout.Asks.End(Outcome.Lost);
            Assert.That(bout.Diary.Last(),
                Is.EqualTo("scene battle/lose over character_" + (place == 0 ? "vex" : "pim")));
        }

        [Test]
        public void ABattleWithoutThePartyIsLostAtOnce()
        {
            var bout = new BoutBattle();
            bout.Stage.Unmade.UnionWith(new[] { "Vex", "Ora", "Pim" });
            bout.Fight();
            bout.Asks.End(Outcome.Lost);
            Assert.That(bout.Theatre.Last, Is.Null);
            Assert.That(bout.Diary.Last(), Is.EqualTo("run 986:1"));
        }

        [TestCase(0)]
        [TestCase(2)]
        public void TheDialogsAreToldHowThePartyFellToABoss(int bosses)
        {
            var bout = new BoutBattle(CLOSES, "bosses=" + bosses);
            bout.Fight();
            bout.Talk.Doing["5:1"] = () => Assert.That(bout.Talk.Numbers["anox_manner_of_death"], Is.EqualTo(2));
            bout.Asks.End(Outcome.Lost);
            Assert.That(bout.Talk.Numbers, Has.Count.EqualTo(1));

            bout = new BoutBattle("bosses=2");
            bout.Fight();
            bout.Asks.End(Outcome.Won);
            Assert.That(bout.Talk.Numbers, Is.Empty);
        }

        [Test]
        public void SomeBattlesAreLostInAnotherWay()
        {
            var bout = new BoutBattle(CLOSES, WINS, "gameover_sequence=6:1", "bosses=1");
            bout.Fight();
            bout.Battle.Booty.Drops.Add(new Drop(7, new[] { new DroppedThings("Lamp") }));
            Assert.That(bout.While(() => bout.Asks.End(Outcome.Lost)), Is.EqualTo(CLOSING.Concat(OVER).Concat(new[]
            {
                "share Ended: 7 and 0 things, all live", "run 6:1",
            })));
            Assert.That(bout.Held, Is.EqualTo(Things.None));
            Assert.That(bout.Story.Fought, Has.Count.EqualTo(1));
            Assert.That(bout.Talk.Numbers, Is.Empty);

            bout = new BoutBattle("gameover_sequence=6:1");
            bout.Fight();
            bout.Asks.End(Outcome.Won);
            Assert.That(bout.Theatre.Last.Script, Is.EqualTo("battle/win"));
        }

        [Test]
        public void WhatEndsLateIsHeardOnce()
        {
            var bout = new BoutBattle(WINS);
            bout.Fight();
            bout.Asks.End(Outcome.Won);
            Assert.That(bout.While(() => bout.Asks.End(Outcome.Lost)), Is.Empty);
            Assert.That(bout.While(() => bout.Asks.End(Outcome.Ended)), Is.Empty);
            bout.Theatre.Last.Then();
            Assert.That(bout.While(() => bout.Asks.End(Outcome.Ended)), Is.Empty);
        }
    }
}

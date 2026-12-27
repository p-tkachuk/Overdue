using System.Linq;
using System.Numerics;
using NUnit.Framework;
using Overdue.Battles;

namespace Overdue.Tests
{
    /// <summary>Commands for who is on a spot, and for the ways between spots: sections 4 and 5 of the spec.</summary>
    public sealed class BattleSpotTests
    {
        [Test]
        public void EffectsWorkOnWhoIsOnTheSpot()
        {
            var stage = new BattleCommandStage();
            stage.Dialogs.Variables["@fx$"] = "hp=30;burn=5";
            stage.Say("battle_affectnodeoccupant 12 @fx$");
            Assert.That(stage.Asked, Is.EqualTo(new[] { "put hp=30;burn=5 on 21, 1 rising" }));
            Assert.That(
                stage.Guard.ToldHealth, Is.EqualTo(BattleCommandStage.GUARD_HEALTH - NotedEffects.HARM), "told after");
            Assert.That(stage.Hero.ToldHealth, Is.EqualTo(BattleCommandStage.HERO_HEALTH), "of everybody");
        }

        [Test]
        public void EffectsWorkOnTheFallenToo()
        {
            var stage = new BattleCommandStage();
            stage.Hero.Member.Health = 0f;
            stage.Say("battle_affectnodeoccupant 11 hp=7");
            Assert.That(stage.Asked, Is.EqualTo(new[] { "put hp=7 on 1, 1 rising" }));
        }

        /// <summary>Harm counts up and healing down, and each time a whole number is made of it.</summary>
        [TestCase("hp=1000", "1000", RisingKind.Harm)]
        [TestCase("add_hp=400", "400", RisingKind.Help)]
        [TestCase("hp=30;burn=5;add_hp=10;hp=4", "24", RisingKind.Harm)]
        [TestCase("hp=1.7;hp=1.7;hp=1.7", "3", RisingKind.Harm)]
        [TestCase("add_hp=1.7;add_hp=1.7", "2", RisingKind.Help)]
        public void TheNumberRisesThatTheEffectsMake(string effects, string number, RisingKind kind)
        {
            var stage = new BattleCommandStage();
            var older = new Rising(stage.Hero, "7", RisingKind.Help);
            stage.Battle.Rising.Add(older);
            stage.Say("battle_affectnodeoccupant 12 " + effects);
            Assert.That(stage.Battle.Rising, Has.Count.EqualTo(2));
            Assert.That(stage.Battle.Rising[0], Is.SameAs(older));
            Rising risen = stage.Battle.Rising[1];
            Assert.That((risen.Over, risen.Text, risen.Kind), Is.EqualTo((stage.Guard, number, kind)));
        }

        [TestCase("invulnerable=1")]
        [TestCase("hp=10;add_hp=10")]
        public void WhenTheyMakeNoneNothingRises(string effects)
        {
            var stage = new BattleCommandStage();
            stage.Say("battle_affectnodeoccupant 12 " + effects);
            Assert.That(stage.Asked, Has.Count.EqualTo(1));
            Assert.That(stage.Battle.Rising, Is.Empty);
        }

        [Test]
        public void EffectsAreTakenAway()
        {
            var stage = new BattleCommandStage();
            stage.Say("battle_unaffectnodeoccupant 12 Invulnerable");
            Assert.That(stage.Asked, Is.EqualTo(new[] { "take invulnerable off 21" }));
            Assert.That(stage.Guard.ToldHealth, Is.EqualTo(BattleCommandStage.GUARD_HEALTH - NotedEffects.HARM));
        }

        [Test]
        public void NothingHappensOnAnEmptySpot()
        {
            var stage = new BattleCommandStage();
            stage.Say("battle_affectnodeoccupant 13 hp=10");
            stage.Say("battle_unaffectnodeoccupant 13 burn");
            Assert.That(stage.Asked, Is.Empty);
            Assert.That(stage.Battle.Rising, Is.Empty);
            Assert.That(stage.Logged, Is.Empty, "the spot itself is there");
        }

        [Test]
        public void EachSpotThatThereIsNotIsLogged()
        {
            var stage = new BattleCommandStage();
            stage.Say("battle_swapoccupants 14 15");
            stage.Say("battle_attachnode 14 15");
            stage.Say("battle_detachnode 14 15");
            Assert.That(stage.Asked, Is.Empty);
            Assert.That(stage.Logged, Has.Count.EqualTo(6));
        }

        [TestCase("battle_affectnodeoccupant 14 hp=10")]
        [TestCase("battle_swapoccupants 11 14")]
        [TestCase("battle_swapoccupants 14 11")]
        [TestCase("battle_focusonnode 21")]
        [TestCase("battle_attachnode 11 14")]
        [TestCase("battle_detachnode 14 11")]
        [TestCase("battle_detachnode 11 14")]
        [TestCase("battle_positionnode 14 1 2 3")]
        [TestCase("battle_isnodeoccupied 14 @is")]
        [TestCase("battle_removefrombattle 11")]
        [TestCase("battle_resettimer 14")]
        public void ASpotOrAFighterThatThereIsNotIsLogged(string line)
        {
            var stage = new BattleCommandStage();
            Assert.That(stage.Say(line), Is.Empty);
            Assert.That(stage.Asked, Is.Empty);
            Assert.That(stage.Logged, Has.Count.EqualTo(1));
        }

        [TestCase("battle_swapoccupants 11 13", "exchange 11 13")]
        [TestCase("battle_swapoccupants 12 12", "")]
        [TestCase("battle_swapplayers hero @next$", "swap hero for late")]
        [TestCase("battle_swapplayers @next$ hero", "swap late for hero")]
        [TestCase("battle_swapplayers hero NULL", "swap hero for nobody")]
        [TestCase("battle_swapplayers hero nullify", "swap hero for nobody")]
        [TestCase("battle_swapplayers hero", "")]
        [TestCase("battle_removefrombattle @guard", "remove 21")]
        [TestCase("battle_focusonnode 12", "look at 12")]
        public void OthersAreAsked(string line, string asked)
        {
            var stage = new BattleCommandStage();
            stage.Dialogs.Variables["@next$"] = "late";
            stage.Dialogs.Variables["@guard"] = "21";
            stage.Say(line);
            Assert.That(string.Join("; ", stage.Asked), Is.EqualTo(asked));
        }

        [Test]
        public void AGaugeIsEmptied()
        {
            var stage = new BattleCommandStage();
            stage.Hero.Gauge = stage.Guard.Gauge = 0.5f;
            stage.Say("battle_resettimer 21");
            Assert.That((stage.Hero.Gauge, stage.Guard.Gauge), Is.EqualTo((0.5f, 0f)));
        }

        [TestCase("\"Guard\" 13 battle/come @who", "bring Guard to 13 by battle/come", "3=31")]
        [TestCase("guard corner battle/come", "bring Guard to corner by battle/come", "")]
        [TestCase("Guard 13", "bring Guard to 13 by none", "")]
        [TestCase("Guard", "", "")]
        public void SomebodyComes(string words, string asked, string answer)
        {
            var stage = new BattleCommandStage();
            stage.Course.Newcomer = stage.Friend;
            Assert.That(stage.Say("battle_spawnmonster " + words), Is.EqualTo(answer));
            Assert.That(string.Join("; ", stage.Asked), Is.EqualTo(asked));
        }

        [Test]
        public void WhoComesAndHowCanBeInVariables()
        {
            var stage = new BattleCommandStage();
            stage.Dialogs.Variables["@who$"] = "guard";
            stage.Dialogs.Variables["@where$"] = "corner";
            stage.Dialogs.Variables["@how$"] = "battle/come";
            stage.Say("battle_spawnmonster @who$ @where$ @how$");
            Assert.That(stage.Asked[0], Is.EqualTo("bring Guard to corner by battle/come"));
        }

        /// <summary>An entry of a dialog that runs as the turn ends can ask who has come.</summary>
        [Test]
        public void ThatNobodyHasComeIsKnownBeforeTheTurnIsOver()
        {
            var stage = new BattleCommandStage();
            string known = null;
            stage.Course.Meanwhile = () =>
            {
                if (stage.Asked.Last() == "end turn")
                {
                    stage.Dialogs.Variables.TryGetValue("@who", out known);
                }
            };
            stage.Say("battle_spawnmonster Guard 12 battle/come @who");
            Assert.That(known, Is.EqualTo("-1"));
        }

        [Test]
        public void WhenNobodyComesTheTurnIsOver()
        {
            var stage = new BattleCommandStage();
            Assert.That(stage.Say("battle_spawnmonster Guard 12 battle/come @who"), Is.EqualTo("3=-1"));
            Assert.That(stage.Asked, Is.EqualTo(new[] { "bring Guard to 12 by battle/come", "end turn" }));
            stage.Asked.Clear();
            Assert.That(stage.Say("battle_spawnmonster Nobody 13 battle/come @who"), Is.EqualTo("3=-1"));
            Assert.That(stage.Asked, Is.EqualTo(new[] { "end turn" }));
            Assert.That(stage.Logged, Has.Count.EqualTo(1));
        }

        [TestCase("battle_attachnode 11 13", 11, "12 13")]
        [TestCase("battle_attachnode 11 13", 13, "")]
        [TestCase("battle_attachnode 12 11", 12, "11/5:10 13")]
        [TestCase("battle_attachnode 13 13", 13, "")]
        [TestCase("battle_detachnode 12 11", 12, "13")]
        [TestCase("battle_detachnode 12 11", 11, "12")]
        [TestCase("battle_detachnode 11 13", 11, "12")]
        public void WaysComeAndGo(string line, int from, string ways)
        {
            var stage = new BattleCommandStage();
            stage.Say(line);
            Assert.That(stage.Ways(from), Is.EqualTo(ways));
            Assert.That(stage.Spot(12).Block.Ways.Count, Is.EqualTo(2), "what the layout says stays");
            Assert.That(stage.Logged, Is.Empty);
        }

        [Test]
        public void ASpotIsMovedAndNobodyWithIt()
        {
            var stage = new BattleCommandStage();
            Vector3 before = stage.Hero.Body.Place;
            stage.Say("battle_positionnode 11 -700 -16.5 24");
            Assert.That(stage.Spot(11).Place, Is.EqualTo(new Vector3(-700f, -16.5f, 24f)));
            Assert.That(stage.Spot(11).Entity.PlaceBefore, Is.EqualTo(stage.Spot(11).Place), "at once");
            Assert.That(stage.Spot(11).Entity.Angles.Y, Is.EqualTo(90f));
            Assert.That(stage.Hero.Body.Place, Is.EqualTo(before));
        }
    }
}

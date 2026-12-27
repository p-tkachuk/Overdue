using NUnit.Framework;
using Overdue.Battles;
using Overdue.Stories;

namespace Overdue.Tests
{
    /// <summary>One blow: whom it strikes, what comes of it, and in which order.</summary>
    public sealed class DeedBlowTests
    {
        [Test]
        public void AllIsWorkedOutBeforeTheScriptIsPlayed()
        {
            var stage = new DeedStage();
            stage.Strike(stage.Gnaw);

            Assert.That(stage.Diary, Is.EqualTo(new[]
            {
                "stop all", "strike Gnaw with []", "hurt Gnaw 5", "look at 2 hit",
                "play battle/character_vex/character_vex_atak1_none",
            }));
        }

        [Test]
        public void ABlowThatMissesHarmsNobody()
        {
            var stage = new DeedStage();
            stage.Data.Add("Sting", "beatscript", "sting", "beateffect", "hp=9;burn=1");
            stage.Blows.Results.Enqueue(new BlowResult(false, 0));
            stage.Do(stage.Gnaw, MoveKind.Beat, 1, "Sting");

            Assert.That(
                stage.Noted("strike", "hurt", "draw", "put"), Is.EqualTo(new[] { "strike Vex with [hp=9 burn=1]" }));
            Assert.That(stage.Scenes.Last.Name, Is.EqualTo("battle/monster_rat/sting_miss"));
        }

        [Test]
        public void StatusesAreDrawnAnewAndPutOnOneByOne()
        {
            var stage = new DeedStage();
            stage.Data.Add(
                "Sting", "beatscript", "sting",
                "beateffect", "hp=9;winky=0.5;stun=3;slow=2;poison=1;freeze=1;burn=1;bane=1;nuts=1;psyslave=1;haste=1");
            stage.Blows.Draws.Enqueue(8f);
            stage.Blows.Draws.Enqueue(3f);
            stage.Do(stage.Gnaw, MoveKind.Beat, 1, "Sting");

            Assert.That(stage.Noted("hurt", "draw", "put"), Is.EqualTo(new[]
            {
                "hurt Vex 5", "draw for Vex", "put on Vex winky=4", "draw for Vex", "put on Vex slow=6",
                "draw for Vex", "put on Vex poison=10", "draw for Vex", "put on Vex freeze=10",
                "draw for Vex", "put on Vex burn=10", "draw for Vex", "put on Vex bane=10",
                "draw for Vex", "put on Vex nuts=10", "draw for Vex", "put on Vex psyslave=10",
            }));
        }

        [Test]
        public void ABlowAtADeadOneGoesIntoTheVoid()
        {
            var stage = new DeedStage();
            stage.Vex.Member.Health = 0f;
            stage.Do(stage.Gnaw, MoveKind.Beat, 1);
            PlayedScript script = stage.Scenes.Last;
            Assert.That(stage.Battle.Busy, Is.EquivalentTo(new[] { stage.Gnaw }));
            script.End();

            Assert.That(stage.Noted("strike", "tell"), Is.EqualTo(new[] { "tell 1 event_shot" }));
            Assert.That(script.Name, Is.EqualTo("battle/monster_rat/monster_rat_atak0_none"));
            Assert.That(script.Order.Target, Is.SameAs(stage.Spot(1).Entity));
            Assert.That(stage.Battle.News, Is.Empty);
            Assert.That(stage.Rising, Is.Empty);
            Assert.That(stage.Ended, Is.EqualTo(1));
        }

        [TestCase(true, "battle/character_vex/character_vex_atak0_Long Hook")]
        [TestCase(false, "battle/character_vex/character_vex_atak1_Long Hook")]
        public void TheScriptOfAMemberIsNamedByTheWeapon(bool isBeside, string script)
        {
            var stage = new DeedStage();
            stage.Data.Add("Ring");
            stage.Data.Add("Long Hook", "type", "weapon");
            stage.Vex.Member.Worn.Add(new Thing("Forgotten"));
            stage.Vex.Member.Worn.Add(new Thing("Ring"));
            stage.Vex.Member.Worn.Add(new Thing("long hook"));
            stage.Ground.IsBeside = isBeside;
            stage.Strike(stage.Gnaw);

            Assert.That(stage.Scenes.Last.Name, Is.EqualTo(script));
        }

        [TestCase(MoveKind.Beat, "claw", "burn=1")]
        [TestCase(MoveKind.Shoot, "../spit", "slow=1")]
        public void ARecordHasAScriptAndEffectsForEachWay(MoveKind kind, string script, string effects)
        {
            var stage = new DeedStage();
            stage.Ground.IsInSight = true;
            stage.Data.Add(
                "Sting", "beatscript", "claw", "beateffect", "burn=1",
                "rangescript", "../spit", "rangeeffect", "slow=1");
            stage.Do(stage.Gnaw, kind, 1, "Sting");

            Assert.That(stage.Noted("strike"), Is.EqualTo(new[] { $"strike Vex with [{effects}]" }));
            Assert.That(stage.Scenes.Last.Name, Is.EqualTo("battle/monster_rat/" + script));
        }

        [Test]
        public void WithARecordThatIsNotThereItIsAPlainBlow()
        {
            var stage = new DeedStage();
            stage.Do(stage.Gnaw, MoveKind.Beat, 1, "Lost");

            Assert.That(stage.Scenes.Last.Name, Is.EqualTo("battle/monster_rat/monster_rat_atak0_none"));
            Assert.That(stage.Log, Has.Count.EqualTo(1));
        }

        [TestCase("0", false)]
        [TestCase("1", true)]
        public void TheRecordSaysWhetherABlowHasTheView(string usesView, bool hasView)
        {
            var stage = new DeedStage();
            stage.Data.Add("Sting", "beatscript", "claw", "usecamera", usesView);
            stage.Do(stage.Gnaw, MoveKind.Beat, 1, "Sting");

            Assert.That(stage.Scenes.Last.Order.IsAmbient, Is.EqualTo(!hasView));
            Assert.That(stage.Scenes.Last.Order.GlidesBack, Is.EqualTo(hasView));
        }

        [Test]
        public void ABlowWhoseScriptTheNextOneStopsIsOver()
        {
            var stage = new DeedStage();
            stage.Strike(stage.Nib);
            stage.Do(stage.Gnaw, MoveKind.Beat, 1);

            Assert.That(stage.Battle.Busy, Is.EquivalentTo(new[] { stage.Gnaw, stage.Vex }));
            Assert.That(stage.Ended, Is.EqualTo(0));
        }

        [Test]
        public void ABlowOfAFriendPlaysBesideTheGame()
        {
            var stage = new DeedStage();
            Fighter tame = stage.Add("Tame", Side.Friend, "monster_rat", 4);
            stage.Do(tame, MoveKind.Beat, 4);

            Assert.That(stage.Scenes.Last.Order.IsAmbient, Is.True);
        }

        [Test]
        public void ABlowOfAMemberAlwaysHasTheView()
        {
            var stage = new DeedStage();
            stage.Strike(stage.Gnaw);

            Assert.That(stage.Scenes.Last.Order.IsAmbient, Is.False);
            Assert.That(stage.Scenes.Last.Order.GlidesBack, Is.True);
            Assert.That(stage.Scenes.Last.Order.Source, Is.SameAs(stage.Vex.Body));
            Assert.That(stage.Scenes.Last.Order.Target, Is.SameAs(stage.Gnaw.Body));
        }
    }
}

using System.Linq;
using NUnit.Framework;
using Overdue.Battles;
using Overdue.Stories;

namespace Overdue.Tests
{
    /// <summary>The battle skills that strike somebody.</summary>
    public sealed class DeedSkillTests
    {
        [Test]
        public void ASkillIsPaidForAndStrikes()
        {
            var stage = new DeedStage();
            stage.Data.Add(
                "Hat Trick", "attack_type", "POINT", "attack_range", "ranged", "effect", "burn=1", "bouge_cost", "30",
                "tohit_multiplier", "1000", "dmg_multiplier", "1.5", "script", "skills/hat");
            stage.Vex.Member.Bouge = 45f;
            stage.Skill("Hat Trick", stage.Gnaw);

            Assert.That(stage.Vex.Member.Bouge, Is.EqualTo(15f));
            Assert.That(stage.Gnaw.ToldHealth, Is.EqualTo(40f), "the bars are told of the price, before the strike");
            Assert.That(stage.Diary, Is.EqualTo(new[]
            {
                "stop all", "strike Gnaw with [burn=1] chance x1000 harm x1.5", "hurt Gnaw 5", "draw for Gnaw",
                "put on Gnaw burn=10", "look at 2 hit", "play skills/hat",
            }));
            Assert.That(stage.Scenes.Last.Order.IsAmbient, Is.False);
            Assert.That(stage.Scenes.Last.Order.Target, Is.SameAs(stage.Gnaw.Body));

            stage.Scenes.Last.End();
            Assert.That(stage.Rising, Is.EqualTo("Gnaw:5"));
            Assert.That(stage.Battle.News, Is.EqualTo(new[] { "<TakesDamage Gnaw's record 5>" }));
            Assert.That(stage.Noted("tell"), Is.EqualTo(new[] { "tell 2 event_shot" }));
            Assert.That(stage.Ended, Is.EqualTo(1));
        }

        [Test]
        public void ItCostsNoMoreThanThereIsAndAMissHasNoScriptOfItsOwn()
        {
            var stage = new DeedStage();
            stage.Data.Add("Poke", "attack_type", "point", "bouge_cost", "30", "script", "skills/poke");
            stage.Vex.Member.Bouge = 10f;
            stage.Blows.Results.Enqueue(new BlowResult(false, 0));
            stage.Skill("Poke", stage.Gnaw);

            Assert.That(stage.Vex.Member.Bouge, Is.EqualTo(0f));
            Assert.That(stage.Noted("strike"), Is.EqualTo(new[] { "strike Gnaw with []" }));
            Assert.That(stage.Scenes.Last.Name, Is.EqualTo("skills/poke"));
        }

        [TestCase("Melee", "1", "Hook", "burn=1 hp=20 slow=1")]
        [TestCase("ranged", "1", "Hook", "burn=1 hp=70")]
        [TestCase("ranged", "0", "Hook", "burn=1")]
        [TestCase("ranged", "1", "Club", "burn=1")]
        [TestCase("melee", "1", null, "burn=1")]
        public void SomeTakeTheWeaponWithThem(string range, string merges, string weapon, string effects)
        {
            var stage = new DeedStage();
            stage.Data.Add("Hook", "type", "weapon", "damage", "hp=20;slow=1", "range_damage", "hp=70");
            stage.Data.Add("Club", "type", "weapon", "damage", "hp=20");
            stage.Data.Add(
                "Swing", "attack_type", "point", "attack_range", range, "merge_with_weapon", merges,
                "effect", "burn=1");
            if (weapon != null)
            {
                stage.Vex.Member.Worn.Add(new Thing(weapon));
            }

            stage.Skill("Swing", stage.Gnaw);
            Assert.That(stage.Noted("strike"), Is.EqualTo(new[] { $"strike Gnaw with [{effects}]" }));
        }

        [TestCase("point")]
        [TestCase("all")]
        [TestCase("setup")]
        public void WhomItIsAimedAtCanHaveAScriptForIt(string type)
        {
            var stage = new DeedStage();
            stage.Data.Add("Big Loud Shout", "attack_type", type, "effect", "radial=9", "script", "skills/shout");
            stage.With(stage.Vex, "big_loud_shout_override", "not_his");
            Fighter gnaw = stage.With(stage.Gnaw, "big_loud_shout_override", "hears it");
            stage.Skill("Big Loud Shout", gnaw);

            Assert.That(stage.Scenes.Last.Name, Is.EqualTo("battle/monster_rat/hears it"));
        }

        [Test]
        public void AfterSomeHeIsStunnedAndNobodyWaits()
        {
            var stage = new DeedStage();
            stage.Data.Add("Bore", "attack_type", "setup", "effect", "", "script", "skills/bore");
            stage.Blows.Results.Enqueue(new BlowResult(true, 0));
            string last = null;
            stage.Deeds.Do(
                Turn.Skill(stage.Vex, stage.Gnaw, stage.Data.Find("Bore")), () => last = stage.Scenes.Last.Name);
            Assert.That(stage.Scenes.Played, Has.Count.EqualTo(1));

            stage.Scenes.Last.End();
            Assert.That(last, Is.EqualTo("stun"));
            Assert.That(stage.Battle.Busy, Is.Empty);
            PlayedScript stun = stage.Scenes.Last;
            Assert.That(stun.Order.IsAmbient, Is.True);
            Assert.That(stun.Order.Source, Is.SameAs(stage.Gnaw.Body));
            Assert.That(stun.Order.Target, Is.SameAs(stage.Gnaw.Body));

            stage.Strike(stage.Nib);
            Assert.That(stun.IsPlaying, Is.True);
            stun.End();
            Assert.That(stage.Ended, Is.EqualTo(0));
            stage.Skill("Bore", stage.Gnaw);
            stage.Scenes.Played.Last(one => one.Name == "skills/bore").End();
            stage.Deeds.Stop();
            Assert.That(stage.Scenes.Last.Name, Is.EqualTo("stun"));
            Assert.That(stage.Scenes.Last.IsPlaying, Is.True, "it plays beside the game");
        }

        [Test]
        public void OthersAreNotStunned()
        {
            var stage = new DeedStage();
            stage.Data.Add("Poke", "attack_type", "point", "script", "skills/poke");
            stage.Skill("Poke", stage.Gnaw);
            stage.Scenes.Last.End();

            Assert.That(stage.Scenes.Played, Has.Count.EqualTo(1));
        }
    }
}

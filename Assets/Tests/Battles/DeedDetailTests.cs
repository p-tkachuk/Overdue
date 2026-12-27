using NUnit.Framework;
using Overdue.Battles;
using Overdue.Stories;

namespace Overdue.Tests
{
    /// <summary>What is easily overlooked in items and battle skills.</summary>
    public sealed class DeedDetailTests
    {
        [Test]
        public void HeHasHisOwnWayToRiseAlsoWhenHeStands()
        {
            var stage = new DeedStage();
            Carry(stage, "Tear", "resurrect=1;add_hp=9");
            stage.Use("Tear", Known(stage, "Democratus"));
            stage.Scenes.Last.End();

            Assert.That(stage.Scenes.Last.Name, Is.EqualTo("items/shine_democratus"));
        }

        [Test]
        public void TheNumberOfAnItemCanSayWhatIsLeft()
        {
            var stage = new DeedStage();
            Carry(stage, "Bomb", "hp=5");
            stage.Vex.Effects.Add(new EffectOn("see_hp", 1f, true));
            stage.Use("Bomb", stage.Gnaw);
            stage.Scenes.Last.End();
            stage.Gnaw.Member.Health = 12f;
            stage.Scenes.Last.End();

            Assert.That(stage.Rising, Is.EqualTo("Gnaw:5/12<LeftOfHealth>"));
        }

        [Test]
        public void TheSpotHearsOfAnItemBeforeTheBars()
        {
            var stage = new DeedStage();
            Carry(stage, "Salve", "burn=1");
            stage.Nib.Member.Health = 17f;
            float told = 0f;
            stage.Course.Telling = () => told = stage.Nib.ToldHealth;
            stage.Use("Salve", stage.Nib);
            stage.Scenes.Last.End();
            stage.Scenes.Last.End();

            Assert.That(told, Is.Not.EqualTo(17f));
            Assert.That(stage.Nib.ToldHealth, Is.EqualTo(17f));
        }

        [TestCase("point")]
        [TestCase("all")]
        public void HeWhoCanLookAtSomebodyStrikesWithHisOtherSkills(string type)
        {
            var stage = new DeedStage();
            stage.Data.Add("Poke", "attack_type", type, "script", "skills/poke");
            stage.Skill(Known(stage, "Rho"), "Poke", stage.Gnaw);

            Assert.That(stage.Noted("strike"), Is.EqualTo(new[] { "strike Gnaw with []" }));
        }

        [Test]
        public void ASkillForHimselfIsNothingToTheOther()
        {
            var stage = new DeedStage();
            stage.Data.Add("Mend", "attack_type", "unique", "effect", "add_hp=9", "script", "skills/mend");
            stage.Skill("Mend", stage.With(stage.Nib, "mend_override", "not this"));

            Assert.That(stage.Diary, Is.EqualTo(new[] { "put on Vex add_hp=9", "play skills/mend" }));
        }

        [Test]
        public void TheScriptOfASkillGoesToTheBodyOfADeadOneToo()
        {
            var stage = new DeedStage();
            stage.Data.Add("Poke", "attack_type", "point", "script", "skills/poke");
            stage.Gnaw.Member.Health = 0f;
            stage.Skill("Poke", stage.Gnaw);

            Assert.That(stage.Scenes.Last.Order.Target, Is.SameAs(stage.Gnaw.Body));
        }

        [Test]
        public void AStrikeEndsTheScriptOfALookButNotTheLook()
        {
            var stage = new DeedStage();
            stage.Data.Add("A Look", "attack_type", "setup", "script", "skills/look");
            stage.Skill(Known(stage, "Rho"), "A Look", stage.Gnaw);
            Assert.That(stage.Scenes.Last.Order.GlidesBack, Is.True);

            stage.Strike(stage.Nib);
            stage.Tick(200);
            Assert.That(stage.Battle.News, Is.EqualTo(new[] { "<Scanned Gnaw's record 40 40>" }));
            Assert.That(stage.Ended, Is.EqualTo(1), "that of the look");
        }

        private static void Carry(DeedStage stage, string item, string effects)
        {
            stage.Data.Add(item, "effect", effects, "use_script", "items/shine");
            stage.Data.Carried.Add(item);
        }

        // One of those whose name counts for more than others' do, and he stands.
        private static Fighter Known(DeedStage stage, string name)
        {
            var one = new Fighter(
                new Member(name) { Health = 40f, MostHealth = 40f }, stage.Data.Add(name), Side.Party, 70, null)
            {
                Spot = stage.Spot(4),
                Body = stage.Level.Add(DeedData.Words("classname", "character_" + name.ToLowerInvariant())),
            };
            stage.Battle.Fighters.Add(one);
            return one;
        }
    }
}

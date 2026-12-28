using System.Linq;
using NUnit.Framework;
using Overdue.Battles;
using Overdue.Mystech;
using Overdue.Parties;
using Overdue.Stories;

namespace Overdue.Tests
{
    /// <summary>What a spell does to the one at whom it is aimed, and what it costs.</summary>
    public sealed class CastEffectTests
    {
        [Test]
        public void SpellIsThatOfTheWornDevice()
        {
            var stage = new CastStage();
            stage.Vex.Member.Worn.Insert(0, new Thing("Nothing known"));
            stage.Vex.Member.Worn.Insert(1, new Thing("Sword"));
            stage.Data.Add("Sword", "type", "weapon");
            stage.Spells.Cast(Turn.Spell(stage.Vex, stage.Gnaw, 2, 4), stage.End);
            Assert.That(stage.Noted("row"), Is.EqualTo(new[] { "row 2 times 4" }));
            Assert.That(stage.Rising + stage.ToRise, Is.EqualTo("Gnaw:5"));
        }

        [TestCase(true)]
        [TestCase(false)]
        public void WithoutDeviceOrSpellItIsOverAtOnce(bool hasDevice)
        {
            var stage = new CastStage();
            stage.Magic.Spell = null;
            if (!hasDevice)
            {
                stage.Vex.Member.Worn.Clear();
            }

            stage.Cast(stage.Gnaw);
            Assert.That(stage.Ended, Is.EqualTo(1));
            Assert.That(stage.Scenes.Played, Is.Empty);
            Assert.That(stage.Vex.Member.Nrg, Is.EqualTo(50f));
            Assert.That(stage.Gnaw.Member.Health, Is.EqualTo(40f));
        }

        [Test]
        public void EffectsAreAskedForHimAndPutOnHim()
        {
            var stage = new CastStage();
            stage.Cast(stage.Gnaw);
            Assert.That(stage.Noted("ask", "put"), Is.EqualTo(new[]
            {
                "ask for Gnaw's record 1.5", "put poison on Gnaw",
            }));
            Assert.That(stage.Gnaw.Member.Health, Is.EqualTo(35f));
        }

        // What does not count as done does no harm.
        [Test]
        public void HarmGoesByWhatWasDone()
        {
            var stage = new CastStage();
            stage.Magic.Refused = "poison";
            stage.Cast(stage.Gnaw);
            Assert.That(stage.Gnaw.Member.Health, Is.EqualTo(40f));
        }

        // It takes what he has above the most that he can have.
        [Test]
        public void HarmOfNothingIsTakenToo()
        {
            var stage = new CastStage();
            stage.Magic.Refused = "poison";
            stage.Gnaw.Member.Health = 70f;
            stage.Cast(stage.Gnaw);
            Assert.That(stage.Gnaw.Member.Health, Is.EqualTo(60f));
        }

        [Test]
        public void ItIsFriendlyAmongTheParty()
        {
            var stage = new CastStage();
            stage.Magic.Given["Ora's record"] = new[] { new Effect("boon", 7.9f), new Effect("poison", 9f) };
            stage.Cast(stage.Ora);
            Assert.That(stage.Noted("ask"), Is.EqualTo(new[] { "ask for Ora's record friend 1.5" }));
            Assert.That(stage.Ora.Member.Health, Is.EqualTo(47.9f).Within(0.001f));
        }

        [TestCase("nuts")]
        [TestCase("psyslave")]
        public void WhoHasLostHisMindIsNoFriend(string effect)
        {
            var stage = new CastStage();
            CastStage.Put(stage.Vex, effect);
            stage.Cast(stage.Ora);
            Assert.That(stage.Noted("ask"), Is.EqualTo(new[] { "ask for Ora's record 1.5" }));
            Assert.That(stage.Ora.Member.Health, Is.EqualTo(35f));
            Assert.That(stage.Names("m1fx"), Is.EqualTo("m1fx_poison-03"));
        }

        [Test]
        public void OneAtWhomItIsAimedMayHaveLostHis()
        {
            var stage = new CastStage();
            CastStage.Put(stage.Ora, "nuts");
            stage.Cast(stage.Ora);
            Assert.That(stage.Noted("ask"), Is.EqualTo(new[] { "ask for Ora's record friend 1.5" }));
        }

        // Somebody who helps the party is not one of it, and gets what an enemy gets.
        [Test]
        public void WhoHelpsThePartyIsHarmed()
        {
            var stage = new CastStage();
            Fighter tam = stage.Add("Tam", Side.Friend, "character_tam", 5);
            stage.Cast(tam);
            Assert.That(stage.Noted("ask"), Is.EqualTo(new[] { "ask for Tam's record 1.5" }));
            Assert.That(tam.Member.Health, Is.EqualTo(35f));
        }

        [TestCase(50f, 30f)]
        [TestCase(12f, 0f)]
        public void ItCostsNrgAsFarAsThereIsSome(float had, float left)
        {
            var stage = new CastStage();
            stage.Vex.Member.Nrg = had;
            stage.Reach(stage.Gnaw, stage.Nib);
            stage.Cast(stage.Gnaw);
            Assert.That(stage.Vex.Member.Nrg, Is.EqualTo(left));
        }

        // The bars show the cost and what the effects gave at once, and the harm only with the numbers.
        [Test]
        public void BarsAreToldBeforeTheHarm()
        {
            var stage = new CastStage();
            stage.Magic.Given["Gnaw's record"] = new[] { new Effect("boon", 2f), new Effect("poison", 5f) };
            stage.Cast(stage.Gnaw);
            Assert.That(stage.Vex.ToldNrg, Is.EqualTo(30f));
            Assert.That(stage.Gnaw.ToldHealth, Is.EqualTo(42f));
            Assert.That(stage.Gnaw.Member.Health, Is.EqualTo(37f));
        }

        [Test]
        public void ItMissesWhoIsInvulnerable()
        {
            var stage = new CastStage();
            CastStage.Put(stage.Gnaw, "invulnerable");
            stage.Reach(stage.Gnaw, stage.Nib);
            stage.Cast(stage.Gnaw);
            Assert.That(stage.Ended, Is.EqualTo(1));
            Assert.That(stage.Vex.Member.Nrg, Is.EqualTo(50f));
            Assert.That(stage.Diary, Is.EqualTo(new[] { "row 0 times 1", "stop all" }));
            Assert.That(stage.Rising + stage.ToRise + stage.Busy, Is.Empty);
            Assert.That(stage.Battle.News, Is.Empty);
        }

        [Test]
        public void ItCanBeCastAtTheDead()
        {
            var stage = new CastStage();
            stage.Gnaw.Member.Health = 0f;
            stage.Cast(stage.Gnaw);
            stage.EndMain();
            stage.EndRest();
            Assert.That(stage.Rising, Is.EqualTo("Gnaw:5"));
            Assert.That(stage.Ended, Is.EqualTo(1));
        }

        [Test]
        public void ItReachesOnlyOneWithoutAnArea()
        {
            var stage = new CastStage();
            stage.Ground.Around.Add(stage.Nib);
            stage.Cast(stage.Gnaw);
            Assert.That(stage.Noted("reach"), Is.Empty);
            Assert.That(stage.Nib.Member.Health, Is.EqualTo(40f));
        }

        [Test]
        public void OthersGetItInTheirOrder()
        {
            var stage = new CastStage();
            Fighter newt = stage.Add("Newt", Side.Enemy, "monster_rat", 5);
            stage.Magic.Given["Nib's record"] = new[] { new Effect("poison", 3f) };
            stage.Reach(newt, stage.Gnaw, stage.Nib);
            stage.Cast(stage.Gnaw);
            Assert.That(stage.Noted("ask", "put", "reach", "stop"), Is.EqualTo(new[]
            {
                "ask for Gnaw's record 1.5", "put poison on Gnaw", "reach 300 around 3",
                "ask for Newt's record 1.5", "put poison on Newt", "ask for Nib's record 1.5", "put poison on Nib",
                "stop all",
            }));
            Assert.That(stage.Gnaw.Member.Health, Is.EqualTo(35f));
            Assert.That(newt.Member.Health, Is.EqualTo(35f));
            Assert.That(stage.Nib.Member.Health, Is.EqualTo(37f));
        }

        // A kind spell turns round whom its area spares. Each one is asked about by himself, the caster too.
        [Test]
        public void AreaOfAKindSpellIsTurned()
        {
            var stage = new CastStage();
            Fighter tam = stage.Add("Tam", Side.Friend, "character_tam", 5);
            stage.Reach(stage.Vex, stage.Ora, tam);
            stage.Cast(stage.Ora);
            Assert.That(stage.Noted("ask", "reach"), Is.EqualTo(new[]
            {
                "ask for Ora's record friend 1.5", "reach 300 around 2 turned", "ask for Vex's record friend 1.5",
                "ask for Tam's record 1.5",
            }));
            Assert.That(stage.Vex.Member.Health, Is.EqualTo(47.9f).Within(0.001f));
            Assert.That(tam.Member.Health, Is.EqualTo(35f));
        }

        [Test]
        public void OneOfTheOthersCanBeMissed()
        {
            var stage = new CastStage();
            CastStage.Put(stage.Nib, "invulnerable");
            stage.Reach(stage.Nib);
            stage.Cast(stage.Gnaw);
            Assert.That(stage.Noted("ask"), Has.Length.EqualTo(1));
            Assert.That(stage.ToRise, Is.EqualTo("Gnaw:5 Nib:<Miss>"));
            stage.EndMain();
            stage.EndRest();
            Assert.That(stage.Noted("tell"), Is.EqualTo(new[] { "tell 3 event_shot", "tell 4 event_shot" }));
            Assert.That(stage.Ended, Is.EqualTo(1));
        }
    }
}

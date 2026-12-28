using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using NUnit.Framework;
using Overdue.Battles;

namespace Overdue.Tests
{
    [TestFixture]
    public sealed class PlaqueTests
    {
        private const string PICTURES = "graphics/interface/battle/";
        private const string LETTERS = "graphics/fonts/conchars.pcx ";
        private PlaqueStage stage;

        [SetUp]
        public void SetUp() => stage = new PlaqueStage();

        [Test]
        public void AllIsPaintedFromTheBackToTheFront()
        {
            stage.Vex.Effects.Add(new EffectOn("burn", 0f, false));
            stage.Oda.Effects.Add(new EffectOn("slow", 0f, false));
            stage.Vex.Member.Skills.Add("Jab");
            stage.Begin();
            stage.Settle();
            stage.Choice.Bouge[1] = 10f;
            stage.Choice.Who = stage.Oda;
            stage.Choice.IsAiming = true;
            stage.Choice.AimedIcon = 1;
            stage.Choice.Aimed = Aimed.TooFar;
            stage.Choice.Help = "Far";

            Assert.That(stage.Paint().Where(one => !one.StartsWith("prochars2")), Is.EqualTo(new[]
            {
                PICTURES + "icon_oorange.png 45,331",
                PICTURES + "battle_plaque.tga 10,397",
                PICTURES + "battle_plaque.tga 220,397",
                PICTURES + "battle_plaque.tga 430,397",
                PICTURES + "character_oda_plaque.tga 10,397",
                PICTURES + "character_vex_plaque.tga 220,397",
                PICTURES + "character_tam_plaque.tga 430,397",
                PICTURES + "icon_bouge_not.bmp 92,438",
                PICTURES + "icon_bouge_not.bmp 512,438",
                PICTURES + "icon_effect_slow.tga 74,399",
                PICTURES + "icon_effect_burn.tga 284,399",
                LETTERS + "14,364 of 8,24 size 8,8 FFFFFF alpha 0.3",
                LETTERS + "47,364 of 16,24 size 8,8 FFFFFF alpha 0.3",
                LETTERS + "80,364 of 24,24 size 8,8 FFFFFF alpha 0.3",
                "choice",
                "line _anox10 FFFF00 Far",
            }));
        }

        [Test]
        public void TheNumbersOfHealthLieUnderThePlaques()
        {
            string[] lines = stage.Paint();

            Assert.That(Array.FindLastIndex(lines, one => one.StartsWith("prochars2")), Is.EqualTo(2));
        }

        [TestCase(1, "220,397")]
        [TestCase(2, "115,397; 325,397")]
        [TestCase(3, "10,397; 220,397; 430,397")]
        public void TheirPlacesGoByHowManyThereAre(int members, string expected)
        {
            stage = new PlaqueStage(members);

            Assert.That(Places(), Is.EqualTo(expected));
        }

        [TestCase(1, "52,573; 85,537; 112,509", "220,398; 220,397")]
        [TestCase(2, "31,573; 241,493", "115,397; 325,397")]
        [TestCase(3, "10,573; 220,493; 430,653", "10,397; 220,397; 430,397")]
        public void TheyComeFromBelowByAFifthInEachFrame(int members, string first, string last)
        {
            stage = new PlaqueStage(members, false);
            string[] steps = first.Split(new[] { "; " }, StringSplitOptions.None);
            stage.Frame(0.1f);
            if (members == 1)
            {
                var seen = new List<string> { Places() };
                for (int frame = 0; frame < 30; frame++)
                {
                    stage.Frame(0.001f);
                    seen.Add(Places());
                }

                Assert.That(seen.Take(3), Is.EqualTo(steps));
                Assert.That(string.Join("; ", seen.Distinct().Reverse().Take(2).Reverse()), Is.EqualTo(last));
                return;
            }

            Assert.That(Places(), Is.EqualTo(first));
            stage.Settle();
            Assert.That(Places(), Is.EqualTo(last));
        }

        [Test]
        public void AllOfAPlaqueSlidesButTheMarksDoNot()
        {
            stage = new PlaqueStage(3, false);
            stage.Tam.Effects.Add(new EffectOn("poison", 0f, false));
            stage.Tam.Gauge = 1f;
            stage.Choice.Who = stage.Tam;
            stage.Choice.IsAiming = true;
            stage.Choice.AimedFace = 2;
            stage.Frame();

            Assert.That(stage.Paint("character_tam"), Is.EqualTo(PICTURES + "character_tam_plaque.tga 430,653"));
            Assert.That(stage.Paint("poison"), Is.EqualTo(PICTURES + "icon_effect_poison.tga 494,655"));
            Assert.That(stage.Paint("bouge_not"), Does.EndWith(" 512,694"));
            Assert.That(stage.Paint("prochars2"), Does.EndWith(" 600,660 FFFF00 60"));
            Assert.That(PlaqueCanvas.At(stage.Painter.Under, 450, 673), Is.EqualTo(new Vector4(0f, 1f, 0f, 1f)));
            Assert.That(stage.Mark(428, 395), Does.StartWith("FF0000"));
            Assert.That(stage.Paint(LETTERS), Does.StartWith(LETTERS + "434,364"));
        }

        [Test]
        public void TheyComeAgainWhenThePartyHasChanged()
        {
            stage.Choice.People.RemoveAt(1);
            stage.Begin();
            stage.Frame();

            Assert.That(Places(), Is.EqualTo("31,573; 241,493"));
            Assert.That(stage.Paint("character_"), Does.Contain("character_oda").And.Contain("character_tam")
                .And.Not.Contain("character_vex"));
        }

        [Test]
        public void ItHandsOnToTheChoiceBeforeItLooksThere()
        {
            stage.Choice.Asked.Clear();
            stage.Choice.InFrame = () => stage.Choice.Help = "Now";

            stage.Begin();
            stage.Frame();
            Assert.That(stage.Paint("Now"), Is.EqualTo("line _anox10 FFFF00 Now"));
            stage.Screen.Frame(false);
            Assert.That(stage.Screen.Press("1"), Is.True);
            Assert.That(stage.Screen.Press("F1"), Is.False);

            Assert.That(stage.Choice.Asked, Is.EqualTo(new[]
            {
                "begin cellar1 without a course, 3", "frame True", "frame False", "press 1", "press F1",
            }));
        }

        [Test]
        public void ItIsSeenFromTheWalkToTheSpotsOnUntilTheEndIsDecided()
        {
            foreach (Phase phase in new[] { Phase.Opening, Phase.Closing })
            {
                stage.Battle.Phase = phase;
                stage.Choice.Asked.Clear();

                Assert.That(stage.Paint(), Is.Empty);
                Assert.That(stage.Painter.Under, Is.Empty);
                Assert.That(stage.Choice.Asked, Is.EqualTo(new[] { "frame True" }));
                Assert.That(stage.Screen.Press("1"), Is.True);
            }

            stage.Battle.Phase = Phase.Arriving;
            stage.Begin();
            stage.Frame();
            Assert.That(Places(), Is.EqualTo("10,573; 220,493; 430,653"));
        }

        [Test]
        public void ThreeOfWhatIsOnHimAreSeenTheHighestFirst()
        {
            foreach (string name in new[] { "deadish", "nuts", "tractorhold", "slow", "poison", "myssphere", "slow" })
            {
                stage.Oda.Effects.Add(new EffectOn(name, 0f, false));
            }

            Assert.That(Effects(), Is.EqualTo("myssphere 74,399; poison 74,419; slow 74,439"));
            stage.Oda.Effects.RemoveAt(5);
            Assert.That(Effects(), Is.EqualTo("poison 74,399; slow 74,419; slow 74,439"));
        }

        [Test]
        public void TheOrderOfEffectsIsThatOfTheList()
        {
            string[] all = ("fatimascreen firefury stealth myssphere psyslave winky burn freeze poison slow "
                + "tractorhold yammer color_stun invulnerable regenerate see_hp prot_statuseffects prot_mind "
                + "prot_physical prot_psyslave prot_nuts prot_winky prot_burn prot_freeze prot_poison prot_slow "
                + "deadish").Split(' ');
            for (int at = 0; at + 1 < all.Length; at++)
            {
                stage.Oda.Effects.Clear();
                stage.Oda.Effects.Add(new EffectOn(all[at + 1], 0f, false));
                stage.Oda.Effects.Add(new EffectOn("bane", 0f, false));
                stage.Oda.Effects.Add(new EffectOn(all[at], 0f, true));

                Assert.That(Effects(), Is.EqualTo($"{all[at]} 74,399; {all[at + 1]} 74,419"));
            }
        }

        [Test]
        public void APictureThatIsMissingIsLeftOut()
        {
            stage.Painter.Missing.Add(PICTURES + "character_vex_plaque.tga");

            Assert.That(stage.Paint("character_"), Is.EqualTo(
                PICTURES + "character_oda_plaque.tga 10,397; " + PICTURES + "character_tam_plaque.tga 430,397"));
        }

        private string Places() => string.Join("; ", stage.Paint().Where(one => one.Contains("battle_plaque.tga"))
            .Select(one => one.Split(' ')[1]));

        private string Effects() =>
            stage.Paint("icon_effect_").Replace(PICTURES + "icon_effect_", string.Empty).Replace(".tga", string.Empty);
    }
}

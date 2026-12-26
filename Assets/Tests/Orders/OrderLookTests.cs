using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using NUnit.Framework;
using Overdue.Levels;
using Overdue.Models;

namespace Overdue.Tests
{
    /// <summary>How somebody looks from now on, by a command or by a word.</summary>
    public sealed class OrderLookTests
    {
        private static readonly Vector3 COLOR = new Vector3(0.25f, 0.5f, 1f);
        private static readonly Lamp LAMP = new Lamp(Vector3.One, Vector3.UnitZ);

        private OrderStage stage;
        private Entity guard;

        [SetUp]
        public void Begin()
        {
            stage = new OrderStage();
            guard = stage.Add("guard", Vector3.Zero, "message", "Hello");
        }

        [TestCase("AI_SetScale guard .5 2 3", 0.5f, 2f, 3f, false)]
        [TestCase("ScaleEntity guard .5 2 3", 0.5f, 2f, 3f, true)]
        [TestCase("ScaleEntity guard 3", 3f, 3f, 3f, true)]
        [TestCase("ScaleEntity guard 3 4", 1f, 1f, 1f, false)]
        public void SomebodyIsScaled(string line, float x, float y, float z, bool isWhole)
        {
            stage.Say(line);

            Assert.That(guard.Look.Scale, Is.EqualTo(new Vector3(x, y, z)));
            Assert.That(guard.Look.ScalesWhole, Is.EqualTo(isWhole));
        }

        [TestCase("ShowEntity guard 0", false, true)]
        [TestCase("ShowEntity guard nothing", false, true)]
        [TestCase("ShowEntity guard", true, false)]
        [TestCase("ShowEntity guard 1", true, false)]
        public void SomebodyIsHiddenOrShown(string line, bool isHiddenBefore, bool isHidden)
        {
            guard.Look.IsHidden = isHiddenBefore;

            stage.Say(line);

            Assert.That(guard.Look.IsHidden, Is.EqualTo(isHidden));
        }

        [TestCase("ENT_SetColor guard .25 .5 1")]
        [TestCase("entkey guard RGB \".25 .5  1\"")]
        public void SomebodyIsLitByAColorAndByHisLamp(string line)
        {
            guard.Look.Lighting = new Lighting(Lighting.BY_MAP, Vector3.Zero, LAMP);

            stage.Say(line);

            Assert.That(guard.Look.Lighting.Number, Is.EqualTo(Lighting.BY_COLOR));
            Assert.That(guard.Look.Lighting.Color, Is.EqualTo(COLOR));
            Assert.That(guard.Look.Lighting.Lamp, Is.SameAs(LAMP));
        }

        [TestCase("r", 9f, 2f, 3f)]
        [TestCase("g", 1f, 9f, 3f)]
        [TestCase("B", 1f, 2f, 9f)]
        public void OnePartOfAColorChangesNothingElse(string key, float red, float green, float blue)
        {
            guard.Look.Lighting = new Lighting(500, new Vector3(1f, 2f, 3f), LAMP);

            stage.Say($"entkey guard {key} 9");

            Assert.That(guard.Look.Lighting.Number, Is.EqualTo(500));
            Assert.That(guard.Look.Lighting.Color, Is.EqualTo(new Vector3(red, green, blue)));
            Assert.That(guard.Look.Lighting.Lamp, Is.SameAs(LAMP));
        }

        [Test]
        public void TheLeaderGetsAnotherModel()
        {
            stage.Say("SetPlayerModel models/clerk/clerk.mda!SUIT");

            Assert.That(stage.Hero.Look.Model, Is.EqualTo("models/clerk/clerk.mda!SUIT"));
        }

        [Test]
        public void TheLampOfTheWorldGoesToAllWhoHaveIt()
        {
            stage.Level.Lamp = LAMP;
            Entity lit = stage.Add(
                "lit", Vector3.Zero, new Dictionary<string, string> { ["classname"] = "lit" },
                new EntityKind("lit", Nature.Character, hasLamp: true));
            lit.Look.Lighting = new Lighting(300, COLOR, LAMP);
            stage.Add("door", Vector3.Zero, new Dictionary<string, string> { ["classname"] = "door" }, null);

            stage.Say("light_setambientcolor .25 .5 1");
            Assert.That(stage.Level.Lamp.Color, Is.EqualTo(COLOR));
            Assert.That(stage.Level.Lamp.Direction, Is.EqualTo(LAMP.Direction));

            stage.Say("light_setambientdir 10 -15 5");
            Assert.That(stage.Level.Lamp.Color, Is.EqualTo(COLOR));
            Assert.That(stage.Level.Lamp.Direction, Is.EqualTo(new Vector3(-15f, 10f, 5f)));
            Assert.That(lit.Look.Lighting.Lamp, Is.SameAs(stage.Level.Lamp));
            Assert.That(lit.Look.Lighting.Number, Is.EqualTo(300));
            Assert.That(lit.Look.Lighting.Color, Is.EqualTo(COLOR));
            Assert.That(guard.Look.Lighting.Lamp, Is.Null);
        }

        [TestCase("light_setambientcolor .25 .5 1")]
        [TestCase("light_setambientdir 10 -15 5")]
        public void WhoeverHasALampOfHisOwnKeepsIt(string line)
        {
            var own = new Lamp(COLOR, Vector3.UnitX);
            stage.Level.Lamp = LAMP;
            Entity lit = AddLit("lit", own), dark = AddLit("dark", null);

            stage.Say(line);
            Assert.That(lit.Look.Lighting.Lamp, Is.SameAs(own));
            Assert.That(dark.Look.Lighting.Lamp, Is.SameAs(stage.Level.Lamp));

            stage.Say(line);
            Assert.That(lit.Look.Lighting.Lamp, Is.SameAs(own));
            Assert.That(dark.Look.Lighting.Lamp, Is.SameAs(stage.Level.Lamp));
        }

        [Test]
        public void WithoutALampBeforeItGoesToThoseWhoHaveNone()
        {
            var own = new Lamp(COLOR, Vector3.UnitX);
            stage.Level.Lamp = null;
            Entity lit = AddLit("lit", own), dark = AddLit("dark", null);

            stage.Say("light_setambientcolor .25 .5 1");

            Assert.That(lit.Look.Lighting.Lamp, Is.SameAs(own));
            Assert.That(dark.Look.Lighting.Lamp, Is.SameAs(stage.Level.Lamp));
        }

        [Test]
        public void AWordIsWrittenAndTheOthersStay()
        {
            stage.Texts["entry$"] = "3:0100";

            stage.Say("entkey guard sequence entry$").Say("entkey guard TargetName \"\"").Say("entkey guard \"\" x");

            Assert.That(guard.Words["sequence"], Is.EqualTo("3:0100"));
            Assert.That(guard.Words["targetname"], Is.EqualTo(""));
            Assert.That(guard.Words["MESSAGE"], Is.EqualTo("Hello"));
            Assert.That(guard.Words.Count, Is.EqualTo(4));
        }

        [Test]
        public void AnAnimationOfItsOwnIsLooped()
        {
            stage.Say("entkey guard Default_Anim amb_c");

            Assert.That(guard.Animation.Own, Is.EqualTo("amb_c"));
            Assert.That(guard.Animation.Asked.Single().Kind, Is.EqualTo(ActKind.Loop));
        }

        [Test]
        public void SomebodyIsSeenThroughUntilHisAlphaIsOne()
        {
            stage.Say("entkey guard alpha 0.5");
            Assert.That((guard.Look.Blend, guard.Look.Alpha), Is.EqualTo((Blend.Adds, 0.5f)));

            stage.Say("entkey guard alpha 1");
            Assert.That(guard.Look.Blend, Is.EqualTo(Blend.Covers));
        }

        [Test]
        public void AWordCanScale()
        {
            stage.Say("entkey guard scale \".5 2\"");
            Assert.That(guard.Look.Scale, Is.EqualTo(new Vector3(0.5f, 2f, 0f)));
            Assert.That(guard.Look.ScalesWhole, Is.False);

            stage.Say("entkey guard scale 3").Say("entkey guard newscaling 1").Say("entkey guard newscaling 0");
            Assert.That(guard.Look.Scale, Is.EqualTo(new Vector3(3f, 0f, 0f)));
            Assert.That(guard.Look.ScalesWhole, Is.True);
        }

        [Test]
        public void TheLeaderKeepsHisModelWhenNoneIsNamed()
        {
            stage.Hero.Look.Model = "hero";

            stage.Say("SetPlayerModel");

            Assert.That(stage.Hero.Look.Model, Is.EqualTo("hero"));
        }

        [TestCase("light_setambientcolor 1 0.5 0", 1f, 0.5f, 0f, 0f, 0f, 0f)]
        [TestCase("light_setambientdir 10 20 30", 1f, 1f, 1f, 20f, 10f, 30f)]
        public void WithoutALampTheOtherHalfIsWhiteOrNoDirection(
            string line, float red, float green, float blue, float x, float y, float z)
        {
            stage.Level.Lamp = null;

            stage.Say(line);

            Assert.That(stage.Level.Lamp.Color, Is.EqualTo(new Vector3(red, green, blue)));
            Assert.That(stage.Level.Lamp.Direction, Is.EqualTo(new Vector3(x, y, z)));
        }

        private Entity AddLit(string name, Lamp lamp)
        {
            Entity made = stage.Add(
                name, Vector3.Zero, new Dictionary<string, string> { ["classname"] = "lit" },
                new EntityKind("lit", Nature.Character, hasLamp: true));
            made.Look.Lighting = new Lighting(Lighting.BY_MAP, Vector3.Zero, lamp);
            return made;
        }
    }
}

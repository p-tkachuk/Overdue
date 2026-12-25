using System.Linq;
using System.Numerics;
using NUnit.Framework;
using Overdue.Levels;

namespace Overdue.Tests
{
    /// <summary>Which plumes the map writes, and which scripts they name.</summary>
    public sealed class PlumeWordTests
    {
        private static readonly string[] STEADY = { "generator : a", "flow : 1000 : 0 : 50", "alpha : 500 : 0 : 255" };

        private ParticleStage stage;

        [SetUp]
        public void SetUp()
        {
            stage = new ParticleStage();
            stage.Files.AddScript("smoke", STEADY);
            stage.Files.AddScript("town/chimney", STEADY);
        }

        [Test]
        public void ASimpleOneHasAScriptOnly()
        {
            Entity entity = stage.Add("prop_lamp", Vector3.Zero, "npsimple", "smoke");
            stage.Pass(0.105f);
            Assert.That(TextOf(entity), Is.EqualTo("65536  smoke"));
            Assert.That(stage.Seen, Is.Not.Empty);
        }

        [TestCase("np", "3, 1, hand, 0, smoke", "3 hand smoke")]
        [TestCase("NP", " 12 ,1 , #7 , 0 ,smoke ", "12 #7 smoke")]
        [TestCase("np_left", "0,0,null,0,town/chimney", "0  town/chimney")]
        [TestCase("np_2", "4, 0, NULL, 0, smoke", "4  smoke")]
        public void TheOtherHasFiveFields(string key, string value, string expected)
        {
            Entity entity = stage.Add("prop_lamp", Vector3.Zero, key, value);
            stage.Pass(0.105f);
            Assert.That(TextOf(entity), Is.EqualTo(expected));
            Assert.That(stage.Seen, Is.Not.Empty);
        }

        [TestCase("np", "3, hand, 0, smoke")]
        [TestCase("npc", "3, 1, hand, 0, smoke")]
        [TestCase("npkind", "smoke")]
        public void OthersAreNoPlumes(string key, string value)
        {
            Entity entity = stage.Add("prop_lamp", Vector3.Zero, key, value);
            stage.Pass(0.105f);
            Assert.That(entity.Plumes, Is.Empty);
            Assert.That(stage.Seen, Is.Empty);
        }

        [Test]
        public void OneCanHaveSeveral()
        {
            Entity entity = stage.Add(
                "prop_lamp", Vector3.Zero, "np", "1, 0, null, 0, smoke", "npsimple", "smoke",
                "np_b", "2, 0, null, 0, town/chimney");
            stage.Pass(0.105f);
            Assert.That(entity.Plumes.Select(plume => plume.Number), Is.EquivalentTo(new[] { 1, 2, 65536 }));
            Assert.That(stage.Seen.Count, Is.EqualTo(15), "patches of three");
        }

        [Test]
        public void WhoHasBeenThereBeforeGetsNothingFromHisWords()
        {
            Entity empty = stage.Add("prop_lamp", Vector3.Zero, "npsimple", "smoke");
            empty.Plumes = new System.Collections.Generic.List<Plume>();
            Entity other = stage.Add("prop_lamp", Vector3.Zero, "npsimple", "smoke");
            other.Plumes = new System.Collections.Generic.List<Plume> { new Plume("town/chimney", null, 8) };
            stage.Pass(0.105f);
            Assert.That(empty.Plumes, Is.Empty);
            Assert.That(TextOf(other), Is.EqualTo("8  town/chimney"));
            Assert.That(stage.Seen.Count, Is.EqualTo(5));
        }

        [Test]
        public void OneThatIsMadeLaterHasThemToo()
        {
            stage.Pass(0.105f);
            Entity entity = stage.Add("prop_lamp", Vector3.Zero, "npsimple", "smoke");
            stage.Particles.Start(entity, new Plume("town/chimney", null, 5));
            stage.Pass(0.105f);
            Assert.That(entity.Plumes.Select(plume => plume.Number), Is.EqualTo(new[] { 65536, 5 }));
            Assert.That(stage.Seen.Count, Is.EqualTo(10));
        }

        [TestCase("town/chimney")]
        [TestCase("town\\chimney")]
        [TestCase("Town/Chimney.apd")]
        public void AScriptIsNamedWithoutItsFolder(string name)
        {
            stage.Add("prop_lamp", Vector3.Zero, "npsimple", name);
            stage.Pass(0.105f);
            Assert.That(stage.Seen, Is.Not.Empty);
            Assert.That(stage.Log, Is.Empty);
        }

        [Test]
        public void AScriptIsReadOnce()
        {
            stage.Add("prop_lamp", Vector3.Zero, "npsimple", "smoke");
            stage.Add("prop_lamp", Vector3.Zero, "npsimple", "SMOKE");
            stage.Pass(0.105f);
            stage.Particles.Start(stage.Level.Entities[1], new Plume("smoke.apd"));
            stage.Pass(0.105f);
            Assert.That(stage.Files.TimesRead("particles/smoke.apd"), Is.EqualTo(1));
        }

        [Test]
        public void WhatIsReadAheadIsNotReadAgain()
        {
            stage.Add("prop_lamp", Vector3.Zero, "npsimple", "smoke");
            stage.Part.Ahead(stage.Level);
            stage.Part.Ahead("town/chimney");
            Assert.That(stage.Files.TimesRead("particles/smoke.apd"), Is.EqualTo(1));
            Assert.That(stage.Files.TimesRead("particles/town/chimney.apd"), Is.EqualTo(1));
            Entity entity = stage.Level.Entities[1];
            Assert.That(entity.Plumes, Is.Null, "nobody is taken up ahead");
            stage.Pass(0.105f);
            stage.Particles.Start(entity, new Plume("town/chimney"));
            stage.Pass(0.105f);
            Assert.That(stage.Files.TimesRead("particles/smoke.apd"), Is.EqualTo(1));
            Assert.That(stage.Files.TimesRead("particles/town/chimney.apd"), Is.EqualTo(1));
        }

        [Test]
        public void ThePicturesAreReadAheadToo()
        {
            stage.Files.AddScript("steam", "generator : a", "gentexture : puffs/one.tga", STEADY[1], STEADY[2]);
            stage.Add("prop_lamp", Vector3.Zero, "npsimple", "steam");
            stage.Add("spew", Vector3.Zero, "message", new SprayDigits { Picture = 1 }.ToString());
            stage.Part.Ahead(stage.Level);
            Assert.That(stage.Pictures.AskedAhead, Is.EquivalentTo(new[] { "puffs/one.tga", "drops/ring.bmp" }));
        }

        [Test]
        public void AMissingScriptIsSaidOnce()
        {
            Entity first = stage.Add("prop_lamp", Vector3.Zero, "npsimple", "steam");
            stage.Add("prop_lamp", Vector3.Zero, "npsimple", "steam");
            stage.Pass(0.2f);
            stage.Particles.Start(first, new Plume("steam", null, 3));
            stage.Pass(0.2f);
            Assert.That(stage.Seen, Is.Empty);
            Assert.That(first.Plumes.Count, Is.EqualTo(2), "they stay");
            Assert.That(stage.Log.Count, Is.EqualTo(1));
            Assert.That(stage.Log[0], Does.Contain("steam"));
        }

        private static string TextOf(Entity entity)
        {
            Plume plume = entity.Plumes.Single();
            return $"{plume.Number} {plume.Spot} {plume.Script}";
        }
    }
}

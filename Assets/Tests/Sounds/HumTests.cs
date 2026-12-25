using System.Numerics;
using NUnit.Framework;
using Overdue.Levels;
using Overdue.Showing;

namespace Overdue.Tests
{
    /// <summary>What a level is heard with by itself: hums, and speakers with pauses.</summary>
    public sealed class HumTests
    {
        private SoundStage stage;

        [SetUp]
        public void SetUp() => stage = new SoundStage();

        [Test]
        public void AHumGoesOnAndOn()
        {
            stage.AddHum("drip", new Vector3(100f, 0f, 0f));
            stage.Frame(0.1f);
            HeardSound drip = stage.Only;
            Assert.That(drip.Sound.Name, Is.EqualTo("drip"));
            Assert.That(drip.IsLooped);
            Assert.That(drip.At, Is.Zero, "it begins");
            stage.Pass(2.5f);
            Assert.That(stage.Only, Is.SameAs(drip));
            Assert.That(drip.At, Is.EqualTo(0.5f).Within(0.01f), "how far on it is after two and a half times");
            Assert.That(drip.Rate, Is.EqualTo(1f));
        }

        [Test]
        public void TheRecordSaysWhoHums()
        {
            Entity pipe = stage.Add("func_door", Vector3.Zero);
            stage.Frame();
            Assert.That(stage.Names, Is.Empty);
            pipe.Hum = "hiss";
            stage.Pass(0.3f);
            HeardSound hiss = stage.Of("hiss");
            pipe.Hum = "grind";
            stage.Frame(0.02f);
            Assert.That(stage.Only.Sound.Name, Is.EqualTo("grind"));
            Assert.That(stage.Only, Is.Not.SameAs(hiss));
            Assert.That(stage.Only.At, Is.Zero, "the new one begins");
            pipe.Hum = null;
            stage.Frame(0.02f);
            Assert.That(stage.Names, Is.Empty);
        }

        [Test]
        public void TwoCanHumTheSame()
        {
            stage.AddHum("drip", new Vector3(100f, 0f, 0f));
            stage.AddHum("drip", new Vector3(0f, 100f, 0f));
            stage.Frame();
            Assert.That(stage.CountOf("drip"), Is.EqualTo(2));
            Assert.That(stage.Heard.Sounds[0], Is.Not.SameAs(stage.Heard.Sounds[1]));
        }

        [Test]
        public void AHumWithoutASoundIsNone()
        {
            stage.AddHum("nothing", Vector3.Zero);
            stage.AddHum(string.Empty, Vector3.Zero);
            stage.AddHum("drip", Vector3.Zero);
            stage.Pass(0.1f);
            Assert.That(stage.Names, Is.EqualTo("drip"));
        }

        [Test]
        public void ItComesFromTheMiddleOfWhereItIsDrawn()
        {
            Entity cart = stage.AddHum("rattle", new Vector3(100f, 0f, 0f));
            cart.Lowest = new Vector3(-10f, -10f, 0f);
            cart.Highest = new Vector3(30f, 10f, 40f);
            stage.Frame();
            SoundStage.AssertNear(stage.Only.Place, new Vector3(110f, 0f, 20f));

            // A tick, in which it is moved, and then four tenths of the way to the next one.
            stage.Frame(0.1f);
            cart.MoveTo(new Vector3(200f, 0f, 0f), Vector3.Zero);
            stage.Frame(0.04f);
            SoundStage.AssertNear(stage.Only.Place, new Vector3(150f, 0f, 20f));
        }

        [Test]
        public void ItEndsWithWhoHums()
        {
            Entity cart = stage.AddHum("rattle", Vector3.Zero);
            stage.AddHum("drip", Vector3.Zero);
            stage.Pass(0.1f);
            stage.Level.Remove(cart);
            stage.Frame(0.02f);
            Assert.That(stage.Names, Is.EqualTo("drip"));
        }

        [TestCase("target_speaker", null, 0.5f)]
        [TestCase("target_speaker", "0.3", 0.3f)]
        [TestCase("target_speaker", ".08", 0.08f)]
        [TestCase("target_speaker", "1", 1f)]
        [TestCase("target_speaker", "0", 0.5f)]
        [TestCase("target_speaker", "1.5", 0.5f)]
        [TestCase("target_speaker", "loud", 0.5f)]
        [TestCase("Target_Speaker", null, 0.5f)]
        [TestCase("func_door", null, 1f)]
        [TestCase("func_door", "0.25", 0.25f)]
        [TestCase("func_door", "2", 1f)]
        public void TheWordsSayHowLoudItIs(string name, string volume, float loudness)
        {
            string[] words = volume == null ? new string[0] : new[] { "volume", volume };
            stage.Add(name, Vector3.Zero, words).Hum = "drip";
            stage.Pass(0.3f);
            Assert.That(stage.Only.Loudness, Is.EqualTo(loudness).Within(SoundStage.NEARLY));
        }

        [TestCase(null, 0.5f)]
        [TestCase("0", 0.5f)]
        [TestCase("1", 0.5f)]
        [TestCase("2.000000", 0f)]
        [TestCase("-1", 1f)]
        public void TheWordsSayHowFarItIsHeard(string attenuation, float loudness)
        {
            // In the middle between the near and the far distance of an attenuation of 1.
            var place = new Vector3(0f, 687.5f, 0f);
            string[] words = attenuation == null ? new string[0] : new[] { "attenuation", attenuation };
            stage.Add("func_door", place, words).Hum = "drip";
            stage.Pass(0.3f);
            Assert.That(stage.Only.Loudness, Is.EqualTo(loudness).Within(SoundStage.NEARLY));
            Assert.That(stage.Only.Place == null, Is.EqualTo(attenuation == "-1"));
        }

        [Test]
        public void ASpeakerWithAWaitIsHeardAgainAndAgain()
        {
            Entity bell = AddBell("wait", "2");
            stage.Frame();
            Assert.That(stage.Names, Is.Empty, "at first");
            Assert.That(Wait(), Is.EqualTo(0.1f).Within(0.05f), "the first time");
            Assert.That(stage.Only.IsLooped, Is.False);
            stage.Pass(1.1f);
            Assert.That(stage.Names, Is.Empty, "it lasts for a second");
            Assert.That(Wait(), Is.EqualTo(0.9f).Within(0.05f), "the second time");
            stage.Pass(1.1f);
            bell.Mover.IsOn = false;
            stage.Pass(5f, () => Assert.That(stage.Names, Is.Empty, "while it is off"));
            bell.Mover.IsOn = true;
            Assert.That(Wait(), Is.EqualTo(0.1f).Within(0.05f), "after it was switched on");
        }

        [Test]
        public void ItIsHeardToItsEnd()
        {
            stage.Store.Lasts("bell", 3f);
            Entity bell = AddBell("wait", "2");
            Wait();
            stage.Pass(2.1f);
            Assert.That(stage.CountOf("bell"), Is.EqualTo(2), "one still sounds as the next one begins");
            bell.Mover.IsOn = false;
            stage.Pass(1.5f);
            Assert.That(stage.CountOf("bell"), Is.EqualTo(1), "the second is heard to its end");
            stage.Pass(1.5f);
            Assert.That(stage.Names, Is.Empty);
        }

        [Test]
        public void TheFirstPauseIsNeverLonger()
        {
            AddBell("wait", "1", "random", "100");
            Assert.That(Wait(), Is.InRange(0.05f, 0.15f));
        }

        [Test]
        public void SomePausesAreLongerByChance()
        {
            stage.Store.Lasts("bell", 0.3f);
            AddBell("wait", "1", "random", "2");
            Wait();
            float shortest = float.MaxValue;
            float longest = 0f;
            for (int time = 0; time < 60; time++)
            {
                stage.Pass(0.5f);
                float pause = 0.5f + Wait();
                shortest = System.Math.Min(shortest, pause);
                longest = System.Math.Max(longest, pause);
            }

            Assert.That(shortest, Is.InRange(0.98f, 1.3f), "the shortest");
            Assert.That(longest, Is.InRange(2.7f, 3.05f), "the longest");
        }

        [Test]
        public void OneThatIsNoSpeakerIsNot()
        {
            Entity door = stage.Add("func_door", Vector3.Zero, "noise", "grind", "wait", "1");
            door.Mover = new Motion { IsOn = true };
            stage.Add("target_speaker", Vector3.Zero, "noise", "bell", "wait", "1");
            Entity lamp = stage.Add("target_speaker", Vector3.Zero, "wait", "1");
            lamp.Mover = new Motion { IsOn = true };
            stage.Pass(3f, () => Assert.That(stage.Names, Is.Empty));
        }

        private Entity AddBell(params string[] words)
        {
            Entity bell = stage.Add("target_speaker", Vector3.Zero, words);
            ((System.Collections.Generic.Dictionary<string, string>)bell.Words)["noise"] = "bell";
            bell.Mover = new Motion { IsOn = true };
            return bell;
        }

        // How long it takes until a sound begins.
        private float Wait()
        {
            int before = stage.Heard.Sounds.Count;
            for (int frame = 1; frame < 1000; frame++)
            {
                stage.Frame(1f / SoundStage.RATE);
                if (stage.Heard.Sounds.Count > before)
                {
                    return frame / (float)SoundStage.RATE;
                }

                before = stage.Heard.Sounds.Count;
            }

            throw new AssertionException("Nothing is heard for a long time.");
        }
    }
}

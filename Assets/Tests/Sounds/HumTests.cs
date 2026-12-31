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
        public void ItGoesWithOneWhomADialogMoves()
        {
            Entity cart = stage.AddHum("rattle", new Vector3(100f, 0f, 0f));
            stage.Frame(0.1f);
            cart.GlideTo(new Vector3(200f, 0f, 0f), Vector3.Zero);
            stage.Frame(0.04f);
            SoundStage.AssertNear(stage.Only.Place, new Vector3(100f, 0f, 0f));

            stage.Frame(0.1f);
            SoundStage.AssertNear(stage.Only.Place, new Vector3(140f, 0f, 0f));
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
        [TestCase("func_door", null, 0.5f)]
        [TestCase("func_door", "0", 0.5f)]
        [TestCase("func_door", "0.25", 0.25f)]
        [TestCase("func_door", "2", 1f)]
        [TestCase("func_door", "-1", 0f)]
        public void TheWordsSayHowLoudItIs(string name, string volume, float loudness)
        {
            string[] words = volume == null ? new string[0] : new[] { "volume", volume };
            stage.Add(name, Vector3.Zero, words).Hum = "drip";
            stage.Pass(0.3f);
            Assert.That(stage.Only.Loudness, Is.EqualTo(loudness).Within(SoundStage.NEARLY));
        }

        [TestCase("func_door", null, 1f, true)]
        [TestCase("func_door", "0", 1f, true)]
        [TestCase("func_door", "-1", 1f, true)]
        [TestCase("func_door", "1", 0.5f, false)]
        [TestCase("func_door", "2.000000", 0f, false)]
        [TestCase("target_speaker", null, 0.5f, false)]
        [TestCase("target_speaker", "0", 0.5f, false)]
        [TestCase("target_speaker", "-1", 1f, true)]
        public void TheWordsSayHowFarItIsHeard(string name, string attenuation, float loudness, bool isEverywhere)
        {
            // In the middle between the near and the far distance of an attenuation of 1.
            var place = new Vector3(0f, 687.5f, 0f);
            string[] words = attenuation == null
                ? new[] { "volume", "1" }
                : new[] { "volume", "1", "attenuation", attenuation };
            stage.Add(name, place, words).Hum = "drip";
            stage.Pass(0.3f);
            if (loudness == 0f)
            {
                Assert.That(stage.Names, Is.Empty, "what does not come so far is not played");
                return;
            }

            Assert.That(stage.Only.Loudness, Is.EqualTo(loudness).Within(SoundStage.NEARLY));
            Assert.That(stage.Only.Place == null, Is.EqualTo(isEverywhere));
        }

        [Test]
        public void AnAttenuationBeyondTheRangeIsItsEnd()
        {
            stage.Add("target_speaker", new Vector3(60f, 0f, 0f), "volume", "1", "attenuation", "5").Hum = "drip";
            stage.Pass(0.3f);
            Assert.That(stage.Only.Loudness, Is.EqualTo(1f).Within(SoundStage.NEARLY));
        }

        [TestCase("1000", "1500", 1000f, 1f)]
        [TestCase("1000", "1500", 1250f, 0.5f)]
        [TestCase("1000", "1500", 1500f, 0f)]
        [TestCase("200", "400.9", 300f, 0.5f)]
        [TestCase("1", "1000", 505f, 0.5f)]
        [TestCase("900", "300", 297f, 1f)]
        [TestCase("900", "300", 300f, 0f)]
        [TestCase("0", "400", 687.5f, 0.5f)]
        [TestCase("400", null, 687.5f, 0.5f)]
        public void TwoDistancesCountBeforeAnAttenuation(string near, string far, float distance, float loudness)
        {
            string[] words = far == null
                ? new[] { "volume", "1", "attenuation", "1", "min", near }
                : new[] { "volume", "1", "attenuation", "1", "min", near, "max", far };
            stage.Add("func_door", new Vector3(0f, distance, 0f), words).Hum = "drip";
            stage.Pass(0.3f);
            if (loudness == 0f)
            {
                Assert.That(stage.Names, Is.Empty, "what does not come so far is not played");
                return;
            }

            Assert.That(stage.Only.Loudness, Is.EqualTo(loudness).Within(SoundStage.NEARLY));
            Assert.That(stage.Only.Place, Is.Not.Null);
        }

        [TestCase("1500", "1", 0.5f, true)]
        [TestCase("1500", "0", 0.05f, false)]
        [TestCase("4000", null, 0.917f, true)]
        public void ASoundThatIsFlatOrGoesVeryFarHasNoSideAndNoWalls(
            string far, string flat, float loudness, bool isFlat)
        {
            stage.Space.Add(new Vector3(20f, -500f, -500f), new Vector3(1100f, 500f, 500f));
            string[] words = flat == null
                ? new[] { "volume", "1", "min", "1000", "max", far }
                : new[] { "volume", "1", "min", "1000", "max", far, "force_2d", flat };
            stage.Add("target_speaker", new Vector3(1250f, 0f, 0f), words).Hum = "drip";
            stage.Pass(0.3f);
            Assert.That(stage.Only.Loudness, Is.EqualTo(loudness).Within(SoundStage.NEARLY));
            Assert.That(stage.Only.Place == null, Is.EqualTo(isFlat));
        }

        [Test]
        public void WhatMovesHumsOnlyWhenItsSettingOutIsOver()
        {
            stage.Store.Lasts("begin", 0.5f);
            Entity lift = stage.Add("func_train", Vector3.Zero, "noise", "begin;hiss;end");
            stage.Sounds.Play(new SoundCue("begin", lift));
            lift.Hum = "hiss";
            stage.Frame();
            stage.Pass(0.4f, () => Assert.That(stage.Names, Is.EqualTo("begin")));
            stage.Pass(0.2f);
            Assert.That(stage.Only.Sound.Name, Is.EqualTo("hiss"));

            stage.Sounds.Play(new SoundCue("begin", lift));
            stage.Frame(0.02f);
            Assert.That(stage.Names, Is.EqualTo("begin"), "it turns round on its way");
            stage.Pass(0.6f);
            Assert.That(stage.Names, Is.EqualTo("hiss"));
        }

        [Test]
        public void WhatIsAskedForAtItDoesNotKeepItFromHumming()
        {
            Entity lift = stage.Add("func_train", Vector3.Zero);
            stage.Sounds.Play(new SoundCue("begin", lift, 1f));
            lift.Hum = "hiss";
            Entity speaker = stage.AddHum("drip", Vector3.Zero);
            stage.Sounds.Play(new SoundCue("bell", speaker));
            stage.Frame();
            Assert.That(stage.Names, Is.EqualTo("begin bell drip hiss"));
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

        // A speaker has one sound at a time: the next one cuts short what still sounds.
        [Test]
        public void TheLastIsHeardToItsEnd()
        {
            stage.Store.Lasts("bell", 3f);
            Entity bell = AddBell("wait", "2");
            Wait();
            stage.Pass(1.9f);
            HeardSound first = stage.Only;
            stage.Pass(0.2f);
            Assert.That(stage.CountOf("bell"), Is.EqualTo(1), "the next one cuts it short");
            Assert.That(stage.Only, Is.Not.SameAs(first));
            bell.Mover.IsOn = false;
            stage.Pass(2.5f);
            Assert.That(stage.CountOf("bell"), Is.EqualTo(1), "the second is heard to its end");
            stage.Pass(0.5f);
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

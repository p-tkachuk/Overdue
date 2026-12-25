using System.Numerics;
using NUnit.Framework;
using Overdue.Levels;
using Overdue.Maps;
using Overdue.Showing;

namespace Overdue.Tests
{
    /// <summary>What the distance, the walls and the player's volumes leave of a sound.</summary>
    public sealed class ReachTests
    {
        private SoundStage stage;

        [SetUp]
        public void SetUp() => stage = new SoundStage();

        [TestCase(1f, 0f, 1f)]
        [TestCase(1f, 250f, 1f)]
        [TestCase(1f, 687.5f, 0.5f)]
        [TestCase(1f, 906.25f, 0.25f)]
        [TestCase(1f, 1125f, 0f)]
        [TestCase(1f, 3000f, 0f)]
        [TestCase(2f, 125f, 1f)]
        [TestCase(2f, 343.75f, 0.5f)]
        [TestCase(2f, 562.5f, 0f)]
        [TestCase(4f, 62.5f, 1f)]
        [TestCase(4f, 171.875f, 0.5f)]
        [TestCase(5f, 20f, 0f)]
        [TestCase(0.5f, 949f, 1f)]
        [TestCase(0.5f, 1779.727f, 0.5f)]
        [TestCase(0.5f, 2611f, 0f)]
        [TestCase(0.2f, 2059f, 1f)]
        [TestCase(0.2f, 2780.659f, 0.5f)]
        [TestCase(0.2f, 3502f, 0f)]
        [TestCase(0.01f, 4090f, 1f)]
        [TestCase(0.01f, 4100f, 0f)]
        [TestCase(0f, 100000f, 1f)]
        public void ItGetsSofterWithTheDistance(float attenuation, float distance, float left)
        {
            stage.Ear = new Vector3(10f, 20f, 30f);
            var place = new Vector3(10f, 20f + distance, 30f);
            Assert.That(
                stage.LoudnessOf(new SoundCue("drip", place, 0.8f, attenuation, isLooped: true)),
                Is.EqualTo(0.8f * left).Within(SoundStage.NEARLY));
        }

        [Test]
        public void TheEarCanMove()
        {
            stage.Sounds.Play(new SoundCue("drip", new Vector3(0f, 1000f, 0f), 1f, 1f, true));
            stage.Frame();
            float far = stage.Only.Loudness;
            stage.Ear = new Vector3(0f, 900f, 0f);
            stage.Frame(0.02f);
            Assert.That(far, Is.LessThan(0.15f));
            Assert.That(stage.Only.Loudness, Is.EqualTo(1f).Within(SoundStage.NEARLY));
            Assert.That(stage.Heard.Ear.Place, Is.EqualTo(stage.Ear));
        }

        [TestCase(5f, 1f)]
        [TestCase(8f, 1f)]
        [TestCase(134f, 0.775f)]
        [TestCase(260f, 0.55f)]
        [TestCase(512f, 0.1f)]
        [TestCase(1000f, 0.1f)]
        public void AWallTakesSomeOfItAway(float thickness, float left)
        {
            stage.Space.Add(new Vector3(20f, -500f, -500f), new Vector3(20f + thickness, 500f, 500f));
            var cue = new SoundCue("drip", new Vector3(40f + thickness, 0f, 0f), 1f, 0.2f, true);
            Assert.That(stage.LoudnessOf(cue), Is.EqualTo(left).Within(SoundStage.NEARLY));
        }

        [TestCase(0f, 600f)]
        [TestCase(600f, 0f)]
        public void WhoIsInAWallIsHeardWithoutIt(float ear, float sound)
        {
            stage.Space.Add(new Vector3(596f, -500f, -500f), new Vector3(700f, 500f, 500f));
            stage.Ear = new Vector3(ear, 0f, 0f);
            var cue = new SoundCue("drip", new Vector3(sound, 0f, 0f), 1f, 0.2f, true);
            Assert.That(stage.LoudnessOf(cue), Is.EqualTo(1f).Within(SoundStage.NEARLY));
        }

        [Test]
        public void WhatLiesBetweenTwoWallsCountsToo()
        {
            stage.Space.Add(new Vector3(100f, -500f, -500f), new Vector3(110f, 500f, 500f));
            stage.Space.Add(new Vector3(350f, -500f, -500f), new Vector3(360f, 500f, 500f));
            var cue = new SoundCue("drip", new Vector3(500f, 0f, 0f), 1f, 0.2f, true);
            Assert.That(stage.LoudnessOf(cue), Is.EqualTo(0.55f).Within(SoundStage.NEARLY));
        }

        [Test]
        public void OnlySolidsOfTheMapAreWalls()
        {
            Entity door = stage.Add("func_door", Vector3.Zero);
            stage.Space.Add(new Vector3(20f, -500f, -500f), new Vector3(120f, 500f, 500f), Matter.Window);
            stage.Space.Add(new Vector3(20f, -500f, -500f), new Vector3(120f, 500f, 500f), Matter.PlayerFence);
            stage.Space.Add(new Vector3(20f, -500f, -500f), new Vector3(120f, 500f, 500f), Matter.Water);
            stage.Space.Add(new Vector3(20f, -500f, -500f), new Vector3(120f, 500f, 500f), owner: door);
            var cue = new SoundCue("drip", new Vector3(140f, 0f, 0f), 1f, 1f, true);
            Assert.That(stage.LoudnessOf(cue), Is.EqualTo(1f).Within(SoundStage.NEARLY));
        }

        [TestCase(0.03f)]
        [TestCase(0f)]
        public void WhatIsHeardVeryFarGoesThroughWalls(float attenuation)
        {
            stage.Space.Add(new Vector3(20f, -500f, -500f), new Vector3(1000f, 500f, 500f));
            var cue = new SoundCue("drip", new Vector3(1100f, 0f, 0f), 1f, attenuation, true);
            Assert.That(stage.LoudnessOf(cue), Is.EqualTo(1f).Within(SoundStage.NEARLY));
        }

        [TestCase(20)]
        [TestCase(200)]
        public void AWallIsNotHeardAsAStep(int rate)
        {
            stage.Space.Add(new Vector3(20f, 0f, -500f), new Vector3(1000f, 500f, 500f));
            stage.Sounds.Play(new SoundCue("drip", new Vector3(1100f, 100f, 0f), 1f, 0.1f, true));
            stage.Ear = new Vector3(0f, -2000f, 0f);
            stage.Pass(0.3f);
            float before = stage.Only.Loudness;
            Assert.That(before, Is.EqualTo(1f).Within(SoundStage.NEARLY), "past the wall");
            stage.Ear = new Vector3(0f, 100f, 0f);
            float first = 0f;
            for (int frame = 0; frame < rate / 4; frame++)
            {
                stage.Frame(1f / rate);
                Assert.That(stage.Only.Loudness, Is.LessThanOrEqualTo(before + 0.0001f), "it only gets softer");
                before = stage.Only.Loudness;
                first = frame == 0 ? before : first;
            }

            Assert.That(before, Is.EqualTo(0.1f).Within(0.01f), "after a quarter of a second");
            if (rate > 100)
            {
                Assert.That(first, Is.GreaterThan(0.6f), "after one short frame");
            }
        }

        [Test]
        public void ThePlayerSaysHowLoudEachKindIs()
        {
            stage.Settings.Set("msound_mastervolume", "0.5");
            stage.Settings.Set("msound_ambientvolume", "0.1");
            stage.Settings.Set("msound_interfacevolume", "0.2");
            stage.Settings.Set("msound_dialogvolume", "0.3");
            stage.Settings.Set("msound_musicvolume", "0.4");
            AssertLoud(new SoundCue("dialog/x.mp3", Vector3.Zero, 1f), 0.05f);
            AssertLoud(new SoundCue("music/x", Vector3.Zero, 1f, 0f), 0.05f);
            AssertLoud(new SoundCue("dialog/x.mp3", stage.Level.Entities[0], 1f), 0.05f);
            AssertLoud(new SoundCue("dialog/x.mp3", stage.Level.Entities[0], 1f, 0f), 0.05f);
            AssertLoud(SoundCue.Everywhere("ui/click"), 0.1f);
            AssertLoud(SoundCue.Everywhere("ui/click", 0.5f), 0.05f);
            AssertLoud(SoundCue.Everywhere("sound/Dialog/x"), 0.15f);
            AssertLoud(SoundCue.Everywhere("dialog\\x.mp3"), 0.15f);
            AssertLoud(SoundCue.Everywhere("song.mp3"), 0.5f);
            AssertLoud(SoundCue.Everywhere("../music/song"), 0.5f);
            AssertLoud(SoundCue.Everywhere("music/dialog/song"), 0.5f);
            AssertLoud(SoundCue.Everywhere("cine/flight"), 0.05f);
            AssertLoud(SoundCue.Everywhere("cine/flight.mp3"), 0.5f);
            AssertLoud(SoundCue.Everywhere("cine/dialog/x"), 0.15f);
            AssertLoud(SoundCue.Everywhere("song.mp3", kind: SoundKind.Music), 0.2f);
            AssertLoud(SoundCue.Everywhere("x.mp3", kind: SoundKind.Voice), 0.15f);
        }

        [Test]
        public void AVolumeIsHeardAsItChanges()
        {
            stage.AddHum("drip", Vector3.Zero, "volume", "1");
            stage.Frame();
            stage.Settings.Set("msound_ambientvolume", "0.4");
            stage.Frame(0.02f);
            Assert.That(stage.Only.Loudness, Is.EqualTo(0.4f).Within(SoundStage.NEARLY));
            stage.Settings.Set("msound_ambientvolume", "7");
            stage.Settings.Set("msound_mastervolume", "0.2");
            stage.Frame(0.02f);
            Assert.That(stage.Only.Loudness, Is.EqualTo(0.2f).Within(SoundStage.NEARLY));
            stage.Settings.Set("msound_mastervolume", "-1");
            stage.Frame(0.02f);
            Assert.That(stage.Only.Loudness, Is.Zero);
        }

        [Test]
        public void TheVolumesAreHalfAtFirst()
        {
            var settings = new SoundSettings();
            SoundsUnderTest.Create(
                stage.Store, stage.Disk, settings, stage.Clock, stage.Dice, stage.Heard);
            foreach (string kind in new[] { "master", "ambient", "interface", "dialog", "music" })
            {
                Assert.That(settings.Number($"msound_{kind}volume"), Is.EqualTo(0.5f), kind);
            }

            Assert.That(settings.Text("cl_footsteps"), Is.EqualTo("0"));
        }

        private void AssertLoud(SoundCue cue, float loudness) => Assert.That(
            stage.LoudnessOf(cue), Is.EqualTo(loudness).Within(SoundStage.NEARLY), cue.Name);
    }
}

using System.Numerics;
using NUnit.Framework;
using Overdue.Levels;
using Overdue.Maps;

namespace Overdue.Tests
{
    /// <summary>Whom a line means, what stops the line of sight, and the lines for smoke and sparks.</summary>
    public sealed class AimWordTests
    {
        private AimStage stage;

        [SetUp]
        public void SetUp() => stage = new AimStage();

        [TestCase(Matter.Solid, true)]
        [TestCase(Matter.Window, true)]
        [TestCase(Matter.PlayerFence, false)]
        [TestCase(Matter.CharacterFence, false)]
        [TestCase(Matter.Water, false)]
        public void OnlySolidsAndWindowsStopALine(Matter matter, bool stops)
        {
            Entity door = stage.Add("door", "func_door", Nature.Thing, Vector3.Zero, Vector3.Zero);
            stage.Space.AddWall(-Vector3.UnitX, -200f, matter);
            stage.Space.AddWall(-Vector3.UnitX, -100f, matter, door);
            Entity mark = stage.AddCrate("mark", new Vector3(0f, 500f, 0f));

            stage.Say("ProjectEntity mark 320 240 1000 hits");
            Assert.That(stage.Number("hits"), Is.EqualTo(stops ? 1.0 : 0.0));
            Assert.That(mark.Place.X, Is.EqualTo(stops ? 99f - AimSpace.OFF : 1000f).Within(0.01f));

            stage.Level.Remove(door);
            stage.Say("ProjectEntity mark 320 240 1000 hits");
            Assert.That(mark.Place.X, Is.EqualTo(stops ? 199f - AimSpace.OFF : 1000f).Within(0.01f));
        }

        [Test]
        public void NobodysBoxStopsALine()
        {
            stage.AddCrate("crate", new Vector3(50f, 0f, 0f));
            Entity mark = stage.AddCrate("mark", new Vector3(30f, 0f, 0f));

            stage.Say("ProjectEntity mark 320 240 100 hits");

            Assert.That(mark.Place, Is.EqualTo(new Vector3(100f, 0f, 0f)));
        }

        [Test]
        public void WhoIsNobodyGetsNothingAndAnswersNothing()
        {
            foreach (string who in new[] { "0", "-1", "999", "unset" })
            {
                stage.Say(
                    $"AI_GetFRU {who} a a a a a a a a a", $"AI_GetScreenXY {who} a a a",
                    $"AI_GetScreenSphere {who} a a a a a", $"ProjectEntity {who} 1 1 100 a",
                    $"AI_SetVelocityXYZ {who} 1 1 1", $"AI_DeSolidify {who}", $"np {who} 1 0 hand 0 smoke",
                    $"npsimple {who} smoke", $"npkill {who} 1", $"particle_starteffect {who} hand 1",
                    $"particle_stopeffect {who} hand", $"particle_stopalleffects {who}");
            }

            stage.Story.Variables.Set("a", 5.0);
            stage.Say("AI_GetScreenXY 999 a a a", "AI_GetScreenSphere 0 a a a a a", "ProjectEntity 0 1 1 100 a");

            Assert.That(stage.Number("a"), Is.EqualTo(5.0));
            Assert.That(stage.Particles.Asked, Is.Empty);
            Assert.That(stage.Logged, Is.Empty);
        }

        [Test]
        public void ALineWithTooFewWordsDoesNothing()
        {
            Vector3 before = stage.Hero.Place;

            stage.Say(
                "AI_GetScreenXY hero a a", "AI_GetScreenSphere hero a a a", "ProjectEntity hero 1 1 100",
                "np hero 1 0 hand 0", "npsimple hero", "particle_starteffect hero hand", "particle_stopeffect hero",
                "npkill", "SetCollisionCallback crate shot");

            Assert.That(stage.Number("a"), Is.EqualTo(0.0));
            Assert.That(stage.Hero.Place, Is.EqualTo(before));
            Assert.That(stage.Particles.Asked, Is.Empty);
            Assert.That(stage.Story.Pairs, Is.Empty);
        }

        [TestCase("np hero 80.6 5 hand 3 town/smoke", "start 1 town/smoke at hand number 80")]
        [TestCase("np hero 1 0 none$ 0 smoke", "start 1 smoke at - number 1")]
        [TestCase("np hero 1 0 hand 0 file$", "start 1 town/fire at hand number 1")]
        [TestCase("npsimple hero file$", "start 1 town/fire at - number 65536")]
        [TestCase("npsimple hero smoke 1746", "start 1 smoke at - number 65536")]
        [TestCase("npkill hero 81", "stop 1 number 81")]
        [TestCase("npkill hero", "stop 1 number 0")]
        [TestCase("particle_starteffect hero Hand_L 99700", "spray 1 Hand_L 99700")]
        [TestCase("particle_stopeffect hero Hand_L 99700", "end 1 Hand_L")]
        [TestCase("particle_stopalleffects hero", "end 1 all")]
        public void SmokeAndSparksAreAskedFor(string line, string asked)
        {
            stage.Story.Variables.Set("file$", "town/fire");

            stage.Say(line);

            Assert.That(stage.Particles.Asked, Is.EqualTo(new[] { asked }));
        }

        [Test]
        public void EveryCommandGoesToTheLevelThatWasEnteredLast()
        {
            Entity before = stage.AddFlyer("ship", new Vector3(100f, 0f, 0f));
            stage.Enter(() => stage.AddFlyer("ship", new Vector3(200f, 0f, 0f)));
            Entity now = stage.Level.Find((int)stage.Number("ship"));

            stage.Say("AI_SetVelocityXYZ ship 10 0 0", "AI_GetScreenSphere ship x y radius shows far");

            Assert.That(before.Velocity, Is.EqualTo(Vector3.Zero));
            Assert.That(now.Velocity, Is.EqualTo(new Vector3(10f, 0f, 0f)));
            Assert.That(stage.Number("far"), Is.EqualTo(40000.0).Within(1.0));
        }

        [Test]
        public void WithoutALevelNothingHappens()
        {
            stage.AddFlyer("ship", new Vector3(100f, 0f, 0f));
            stage.Leave();
            stage.Leave();

            stage.Say(
                "AI_GetScreenXY ship a a a", "AI_GetFRU ship a a a a a a a a a", "ProjectEntity ship 1 1 100 a",
                "AI_SetVelocityXYZ ship 1 1 1", "npsimple ship smoke", "SetCollisionCallback crate shot 5:10");

            Assert.That(stage.Number("a"), Is.EqualTo(0.0));
            Assert.That(stage.Level.Find((int)stage.Number("ship")).Velocity, Is.EqualTo(Vector3.Zero));
            Assert.That(stage.Particles.Asked, Is.Empty);
            Assert.That(stage.Story.Pairs, Is.Empty);
        }
    }
}

using System.Numerics;
using NUnit.Framework;
using Overdue.Levels;

namespace Overdue.Tests
{
    /// <summary>
    /// A shot is made in the gun that it comes from. That is no wall for it, and neither is the map there.
    /// </summary>
    public sealed class AimOutOfTheGunTests
    {
        private const float STEP = 100f;
        private const float BEFORE = 10f + AimSpace.OFF;

        private static readonly Vector3 HERE = new Vector3(100f, 200f, 300f);

        private AimStage stage;
        private Entity shot;

        [SetUp]
        public void SetUp()
        {
            stage = new AimStage();
            stage.AddCrate("gun", HERE - 5f * Vector3.UnitX);
            shot = stage.AddFlyer("shot", HERE);
            stage.Say("SetCollisionCallback worldspawn shot 40:1", "SetCollisionCallback crate shot 40:2");
        }

        [TestCase(50f, 2f, 0)]
        [TestCase(150f, 1.5f, 1)]
        public void InTheTickThatBeginsInItTheMapDoesNotStopHim(float wall, float steps, int met)
        {
            stage.Space.AddWall(-Vector3.UnitX, -HERE.X - wall);

            stage.Say("AI_SetVelocityXYZ shot 1000 0 0").Tick();
            AimStage.Near(shot.Place, HERE + STEP * Vector3.UnitX);
            Assert.That(shot.Velocity.X, Is.EqualTo(1000f));
            Assert.That(stage.Requests.Entries, Is.Empty);

            stage.Tick();
            AimStage.Near(shot.Place, HERE + (steps * STEP - met * BEFORE) * Vector3.UnitX);
            Assert.That(stage.Requests.Entries, Has.Count.EqualTo(met));
        }

        [Test]
        public void SomebodyElseStopsHimInThatTickToo()
        {
            stage.Space.AddWall(-Vector3.UnitX, -HERE.X - 30f);
            stage.AddCrate("ship", HERE + 60f * Vector3.UnitX);

            stage.Say("AI_SetVelocityXYZ shot 1000 0 0").Tick();

            AimStage.Near(shot.Place, HERE + (50f - BEFORE) * Vector3.UnitX);
            Assert.That(stage.Requests.Entries, Is.EqualTo(new[] { "40:2" }));
        }
    }
}

using System.Numerics;
using NUnit.Framework;
using Overdue.Levels;
using Overdue.Maps;

namespace Overdue.Tests
{
    /// <summary>What flies, and what becomes of it when something is in its way.</summary>
    public sealed class AimFlightTests
    {
        // How far before a wall somebody's place is whose box is 20 units wide.
        private const float BEFORE = 10f + AimSpace.OFF;

        private static readonly Vector3 HERE = new Vector3(100f, 200f, 300f);

        private AimStage stage;
        private Entity shot;

        [SetUp]
        public void SetUp()
        {
            stage = new AimStage();
            shot = stage.AddFlyer("shot", HERE);
        }

        [Test]
        public void HeGoesATenthOfHisVelocityInATick()
        {
            var angles = new Vector3(10f, 20f, 30f);
            shot.PutAt(HERE, angles);

            stage.Say("AI_SetVelocityXYZ shot 50 -30 20");
            Assert.That(shot.Velocity, Is.EqualTo(new Vector3(50f, -30f, 20f)));
            Assert.That(shot.Driver, Is.EqualTo(Driver.Flight));
            Assert.That(shot.Place, Is.EqualTo(HERE));

            stage.Tick(2);
            AimStage.Near(shot.Place, HERE + new Vector3(10f, -6f, 4f));
            AimStage.Near(shot.PlaceBefore, HERE + new Vector3(5f, -3f, 2f));
            Assert.That(shot.Angles, Is.EqualTo(angles));
            Assert.That(shot.Velocity, Is.EqualTo(new Vector3(50f, -30f, 20f)));
        }

        [Test]
        public void EachPartOfAVelocityHasItsBounds()
        {
            stage.Say("AI_SetVelocityXYZ shot 3000 1000 -2500").Tick(2);

            AimStage.Near(shot.Place, HERE + new Vector3(400f, 200f, -400f));
            Assert.That(shot.Velocity, Is.EqualTo(new Vector3(2000f, 1000f, -2000f)));
        }

        [Test]
        public void WhoHasNoVelocityIsLetGo()
        {
            stage.Say("AI_SetVelocityXYZ shot 50 0 0", "AI_SetVelocityXYZ shot 0 0 0").Tick();

            Assert.That(shot.Driver, Is.EqualTo(Driver.Nobody));
            Assert.That(shot.Place, Is.EqualTo(HERE));
        }

        [TestCase(Nature.Thing)]
        [TestCase(Nature.Character)]
        [TestCase(Nature.Puppet)]
        public void OnlyAFlyerFlies(Nature nature)
        {
            Entity other = stage.Add("other", "other", nature, Vector3.Zero, Vector3.One);

            stage.Say("AI_SetVelocityXYZ other 50 0 0", "AI_SetVelocityXYZ other 50 0 0").Tick();

            Assert.That(other.Driver, Is.EqualTo(Driver.Nobody));
            Assert.That(other.Velocity, Is.EqualTo(Vector3.Zero));
            Assert.That(stage.Logged, Has.Count.EqualTo(1));
        }

        [TestCase(Matter.Solid, true)]
        [TestCase(Matter.Window, true)]
        [TestCase(Matter.PlayerFence, true)]
        [TestCase(Matter.CharacterFence, true)]
        [TestCase(Matter.Water, false)]
        [TestCase(Matter.Mist, false)]
        public void SolidsWindowsAndFencesStopHim(Matter matter, bool stops)
        {
            Entity door = stage.Add("door", "func_door", Nature.Thing, Vector3.Zero, Vector3.Zero);
            door.Stops = Stops.Body;
            stage.Space.AddWall(-Vector3.UnitX, -HERE.X - 50f, matter);
            stage.Space.AddWall(-Vector3.UnitY, -HERE.Y - 50f, matter, door);

            stage.Say("AI_SetVelocityXYZ shot 1000 0 0").Tick();
            Assert.That(shot.Place.X, Is.EqualTo(HERE.X + (stops ? 50f - BEFORE : 100f)).Within(0.01f));

            stage.Say("AI_SetVelocityXYZ shot 0 1000 0").Tick();
            Assert.That(shot.Place.Y, Is.EqualTo(HERE.Y + (stops ? 50f - BEFORE : 100f)).Within(0.01f));
        }

        [Test]
        public void HeGoesOnAlongTheSideThatHeMet()
        {
            stage.Space.AddWall(-Vector3.UnitX, -HERE.X - 30f);

            stage.Say("AI_SetVelocityXYZ shot 1000 500 -200").Tick();
            float share = (30f - BEFORE) / 100f;
            AimStage.Near(shot.Place, HERE + share * new Vector3(100f, 50f, -20f));
            AimStage.Near(shot.PlaceBefore, HERE);
            AimStage.Near(shot.Velocity, new Vector3(0f, 500f, -200f));
            Assert.That(shot.Driver, Is.EqualTo(Driver.Flight));

            stage.Tick();
            AimStage.Near(shot.Place, HERE + share * new Vector3(100f, 50f, -20f) + new Vector3(0f, 50f, -20f));
        }

        [Test]
        public void OnASlantedSideItIsWhatGoesAcrossThatIsLost()
        {
            stage.Space.AddWall(new Vector3(-0.8f, 0f, 0.6f), -0.8f * (HERE.X + 30f) + 0.6f * HERE.Z);

            stage.Say("AI_SetVelocityXYZ shot 1000 100 0").Tick();

            AimStage.Near(shot.Velocity, new Vector3(360f, 100f, 480f), 0.1f);
        }

        [TestCase(-0.7f, 0.7141f, true)]
        [TestCase(-0.7241f, 0.6897f, false)]
        public void OnASideThatFacesUpHeLiesStill(float x, float z, bool lies)
        {
            stage.Space.AddWall(new Vector3(x, 0f, z), x * (HERE.X + 30f) + z * HERE.Z);

            stage.Say("AI_SetVelocityXYZ shot 1000 0 0").Tick();

            Assert.That(shot.Velocity == Vector3.Zero, Is.EqualTo(lies));
            Assert.That(shot.Driver, Is.EqualTo(lies ? Driver.Nobody : Driver.Flight));
        }

        [TestCase(0.09f, 0f)]
        [TestCase(0.11f, 0.11f)]
        public void WhatIsHardlyLeftIsNothing(float given, float left)
        {
            stage.Space.AddWall(-Vector3.UnitX, -HERE.X - 11f);

            stage.Say(System.FormattableString.Invariant($"AI_SetVelocityXYZ shot 500 {-given} 0")).Tick();

            Assert.That(shot.Velocity.Y, Is.EqualTo(-left).Within(0.001f));
            Assert.That(shot.Driver, Is.EqualTo(left == 0f ? Driver.Nobody : Driver.Flight));
        }

        [Test]
        public void EverybodysBoxStopsHim()
        {
            stage.AddCrate("crate", HERE + new Vector3(50f, 0f, 0f));

            stage.Say("AI_SetVelocityXYZ shot 1000 0 0").Tick();

            AimStage.Near(shot.Place, HERE + new Vector3(30f - AimSpace.OFF, 0f, 0f));
        }

        [Test]
        public void WhenThatOneIsGoneHeGoesHisWholeWay()
        {
            Entity first = stage.AddCrate("first", HERE + new Vector3(30f, 0f, 0f));
            Entity second = stage.AddCrate("second", HERE + new Vector3(60f, 0f, 0f));
            stage.Say("SetCollisionCallback crate shot 5:10");
            stage.Requests.Does["5:10"] = () => stage.Level.Remove(stage.Level.Find((int)stage.Number("collideA")));

            stage.Say("AI_SetVelocityXYZ shot 1000 0 0").Tick();

            Assert.That(stage.IsThere(first) || stage.IsThere(second), Is.False);
            Assert.That(stage.Requests.Entries, Has.Count.EqualTo(2));
            AimStage.Near(shot.Place, HERE + new Vector3(100f, 0f, 0f));
            AimStage.Near(shot.PlaceBefore, HERE);
            Assert.That(shot.Velocity, Is.EqualTo(new Vector3(1000f, 0f, 0f)));
        }

        [Test]
        public void WhenHeIsGoneHimselfItIsOver()
        {
            stage.Space.AddWall(-Vector3.UnitX, -HERE.X - 30f);
            stage.Say("SetCollisionCallback worldspawn shot 5:10");
            Vector3 place = default;
            stage.Requests.Does["5:10"] = () =>
            {
                place = shot.Place;
                stage.Level.Remove(shot);
            };

            stage.Say("AI_SetVelocityXYZ shot 1000 0 0").Tick();

            Assert.That(stage.Requests.Entries, Has.Count.EqualTo(1));
            AimStage.Near(place, HERE + new Vector3(30f - BEFORE, 0f, 0f));
        }

        [Test]
        public void AnEntryCanSendHimElsewhere()
        {
            stage.Space.AddWall(-Vector3.UnitX, -HERE.X - 30f);
            stage.Say("SetCollisionCallback worldspawn shot 5:10");
            stage.Requests.Does["5:10"] = () => stage.Say("AI_SetVelocityXYZ shot 0 0 70");

            stage.Say("AI_SetVelocityXYZ shot 1000 0 0").Tick();

            Assert.That(shot.Velocity, Is.EqualTo(new Vector3(0f, 0f, 70f)));
            Assert.That(shot.Driver, Is.EqualTo(Driver.Flight));
        }

        [Test]
        public void WhoFliesInASaveGoesOn()
        {
            var velocity = new Vector3(50f, 0f, 0f);
            Entity flyer = null, still = null, led = null, walker = null;
            stage.Enter(() =>
            {
                flyer = stage.AddFlyer("flyer", HERE);
                still = stage.AddFlyer("still", -HERE);
                led = stage.AddFlyer("led", HERE * 2f);
                walker = stage.Add("walker", "walker", Nature.Character, HERE * 3f, Vector3.One);
                flyer.Velocity = led.Velocity = walker.Velocity = velocity;
                led.Take(Driver.Walk);
            });

            Assert.That(flyer.Driver, Is.EqualTo(Driver.Flight));
            Assert.That(still.Driver, Is.EqualTo(Driver.Nobody));
            Assert.That(led.Driver, Is.EqualTo(Driver.Walk));
            Assert.That(walker.Driver, Is.EqualTo(Driver.Nobody));
            stage.Tick();
            AimStage.Near(flyer.Place, HERE + new Vector3(5f, 0f, 0f));
        }

        [Test]
        public void WhatIsNotSolidAnyMoreStaysWhereItIs()
        {
            stage.Say("AI_SetVelocityXYZ shot 50 0 0", "AI_DeSolidify shot").Tick();

            Assert.That(shot.Stops, Is.EqualTo(Stops.Nothing));
            Assert.That(shot.Lowest, Is.EqualTo(Vector3.Zero));
            Assert.That(shot.Highest, Is.EqualTo(Vector3.Zero));
            Assert.That(shot.Place, Is.EqualTo(HERE));
            Assert.That(shot.Driver, Is.EqualTo(Driver.Nobody));
        }
    }
}

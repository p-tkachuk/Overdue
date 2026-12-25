using System.Numerics;
using NUnit.Framework;
using Overdue.Levels;

namespace Overdue.Tests
{
    public sealed class BodyTests
    {
        private static readonly Vector3 LOWEST = new Vector3(100f, 200f, 0f);
        private static readonly Vector3 HIGHEST = new Vector3(164f, 210f, 96f);

        [Test]
        public void ABodyHasABoxAUnitLarger()
        {
            Entity entity = Enter("classname", "func_wall", "model", "*2");

            Assert.That(entity.Look.Body, Is.EqualTo(2));
            Assert.That(entity.Lowest, Is.EqualTo(LOWEST - Vector3.One));
            Assert.That(entity.Highest, Is.EqualTo(HIGHEST + Vector3.One));
        }

        [Test]
        public void ItStandsAtItsOrigin()
        {
            Assert.That(
                Enter("classname", "func_rotating", "model", "*2", "origin", "10 20  30").Place,
                Is.EqualTo(new Vector3(10f, 20f, 30f)));
            Assert.That(Enter("classname", "func_wall", "model", "*2").Place, Is.EqualTo(Vector3.Zero));
        }

        [TestCase("func_door")]
        [TestCase("func_door_rotating")]
        [TestCase("func_button")]
        [TestCase("trigger_push")]
        public void ItsAngleIsNoTurn(string name) =>
            Assert.That(Enter("classname", name, "model", "*2", "angle", "90").Angles, Is.EqualTo(Vector3.Zero));

        [TestCase("func_button", Stops.Body, false)]
        [TestCase("func_door", Stops.Body, false)]
        [TestCase("func_door_rotating", Stops.Body, false)]
        [TestCase("func_fog", Stops.Nothing, false)]
        [TestCase("func_particle", Stops.Nothing, false)]
        [TestCase("func_plat", Stops.Body, false)]
        [TestCase("func_ridebox", Stops.Body, true)]
        [TestCase("func_rotating", Stops.Body, false)]
        [TestCase("func_train", Stops.Body, false)]
        [TestCase("func_wall", Stops.Body, false)]
        [TestCase("trigger_changelevel", Stops.Zone, true)]
        [TestCase("trigger_console", Stops.Zone, true)]
        [TestCase("trigger_multiple", Stops.Zone, true)]
        [TestCase("trigger_once", Stops.Zone, true)]
        [TestCase("trigger_push", Stops.Zone, true)]
        public void ItsClassSaysWhatItStopsAndWhetherItIsSeen(string name, Stops stops, bool isHidden)
        {
            Entity entity = Enter("classname", name, "model", "*2", "height", "10");

            Assert.That(entity.Stops, Is.EqualTo(stops));
            Assert.That(entity.Look.IsHidden, Is.EqualTo(isHidden));
        }

        [TestCase("0", Stops.Body, false)]
        [TestCase("1", Stops.Body, true)]
        [TestCase("2", Stops.Body, false)]
        [TestCase("3", Stops.Body, true)]
        [TestCase("4", Stops.Body, false)]
        [TestCase("7", Stops.Body, false)]
        [TestCase("8", Stops.Nothing, false)]
        public void AWallGoesByItsFlags(string flags, Stops stops, bool isHidden)
        {
            Entity entity = Enter("classname", "func_wall", "model", "*2", "spawnflags", flags);

            Assert.That(entity.Stops, Is.EqualTo(stops));
            Assert.That(entity.Look.IsHidden, Is.EqualTo(isHidden));
        }

        [TestCase("1", Stops.Zone)]
        [TestCase("6", Stops.Nothing)]
        public void AZoneCanBeOffAtFirst(string flags, Stops stops) =>
            Assert.That(
                Enter("classname", "trigger_multiple", "model", "*2", "spawnflags", flags).Stops, Is.EqualTo(stops));

        [Test]
        public void ACornerOfAWayIsASmallZone()
        {
            Entity entity = Enter("classname", "path_corner", "origin", "1 2 3");

            Assert.That(entity.Place, Is.EqualTo(new Vector3(1f, 2f, 3f)));
            Assert.That(entity.Lowest, Is.EqualTo(new Vector3(-8f)));
            Assert.That(entity.Highest, Is.EqualTo(new Vector3(8f)));
            Assert.That(entity.Stops, Is.EqualTo(Stops.Zone));
            Assert.That(entity.Look.IsHidden, Is.True);
        }

        [Test]
        public void AGridWritesItsBox()
        {
            Entity entity = Enter("classname", "path_grid_center", "mins", "-300 -200 0", "maxs", "310 210  64");

            Assert.That(entity.Lowest, Is.EqualTo(new Vector3(-300f, -200f, 0f)));
            Assert.That(entity.Highest, Is.EqualTo(new Vector3(310f, 210f, 64f)));
            Assert.That(entity.Stops, Is.EqualTo(Stops.Nothing));
        }

        [Test]
        public void SparksFillALargeBox()
        {
            Entity entity = Enter("classname", "spew", "angles", "-90 0 0");

            Assert.That(entity.Angles, Is.EqualTo(new Vector3(-90f, 0f, 0f)));
            Assert.That(entity.Lowest, Is.EqualTo(new Vector3(-256f)));
            Assert.That(entity.Highest, Is.EqualTo(new Vector3(256f)));
            Assert.That(entity.Stops, Is.EqualTo(Stops.Nothing));
        }

        [TestCase("func_areaportal")]
        [TestCase("target_speaker")]
        [TestCase("trigger_elevator")]
        [TestCase("trigger_relay")]
        [TestCase("viewthing")]
        public void OthersAreOnlyAPlace(string name)
        {
            Entity entity = Enter("classname", name, "origin", "1 2 3");

            Assert.That(entity.Place, Is.EqualTo(new Vector3(1f, 2f, 3f)));
            Assert.That(entity.Lowest, Is.EqualTo(Vector3.Zero));
            Assert.That(entity.Highest, Is.EqualTo(Vector3.Zero));
            Assert.That(entity.Stops, Is.EqualTo(Stops.Nothing));
        }

        [TestCase("1", true)]
        [TestCase("0", false)]
        public void SparksCanWaitUntilTheyAreShown(string isOff, bool isHidden) =>
            Assert.That(
                Enter("classname", "spew", "particle_disable", isOff).Look.IsHidden, Is.EqualTo(isHidden));

        [TestCase("path_grid_center", true)]
        [TestCase("path_corner", true)]
        [TestCase("spew", false)]
        [TestCase("light", false)]
        public void WhatIsNoBodyIsHiddenOrNot(string name, bool isHidden) =>
            Assert.That(Enter("classname", name, "targetname", "it").Look.IsHidden, Is.EqualTo(isHidden));

        private static Entity Enter(params string[] words) =>
            LevelsUnderTest.Create(MadeUpTable.Few(), new MadeUpLights())
                .Enter(new WrittenMap().WithBody(LOWEST, HIGHEST).With(words), new Arrival()).Find(2);
    }
}

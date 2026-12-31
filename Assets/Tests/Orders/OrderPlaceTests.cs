using System.Numerics;
using NUnit.Framework;
using Overdue.Levels;

namespace Overdue.Tests
{
    /// <summary>Where somebody is put, and what a dialog is told of that.</summary>
    public sealed class OrderPlaceTests
    {
        private static readonly Vector3 HERE = new Vector3(1f, 2f, 3f);

        private OrderStage stage;
        private Entity guard;

        [SetUp]
        public void Begin()
        {
            stage = new OrderStage();
            guard = stage.Add("guard", HERE);
        }

        [TestCase("AI_SetXYZ guard 10 20 30", 10f, 20f, 30f)]
        [TestCase("AI_SetZ guard 30", 1f, 2f, 30f)]
        public void HeGoesThereUntilTheNextTick(string line, float x, float y, float z)
        {
            guard.PutAt(HERE, new Vector3(5f, 6f, 7f));
            stage.Tick();

            stage.Say(line);

            Assert.That(guard.Place, Is.EqualTo(new Vector3(x, y, z)));
            Assert.That(guard.PlaceBefore, Is.EqualTo(HERE));
            Assert.That(guard.PlaceNext, Is.EqualTo(HERE), "He is drawn going there only from the next tick on.");
            Assert.That(guard.Angles, Is.EqualTo(new Vector3(5f, 6f, 7f)));

            stage.Tick();
            Assert.That((guard.PlaceBefore, guard.PlaceNext), Is.EqualTo((HERE, new Vector3(x, y, z))));
        }

        [TestCase("AI_SetPitch guard 90", 90f, 0f, 0f)]
        [TestCase("AI_SetYaw guard 90", 0f, 90f, 0f)]
        [TestCase("AI_SetRoll guard 90", 0f, 0f, 90f)]
        public void HeIsDrawnTurningFromTheNextTickOn(string line, float pitch, float yaw, float roll)
        {
            var turned = new Vector3(pitch, yaw, roll);
            stage.Say(line);
            Assert.That((guard.Angles, guard.AnglesNext), Is.EqualTo((turned, Vector3.Zero)));

            stage.Tick();
            Assert.That((guard.AnglesBefore, guard.AnglesNext), Is.EqualTo((Vector3.Zero, turned)));
        }

        [TestCase("AI_SetPitch guard 210", 210f, 0f, 0f)]
        [TestCase("AI_SetYaw guard -90", 0f, 270f, 0f)]
        [TestCase("AI_SetRoll guard 725", 0f, 0f, 5f)]
        [TestCase("AI_SetYaw guard 360", 0f, 0f, 0f)]
        public void AnAngleIsKeptWithinAWholeTurn(string line, float pitch, float yaw, float roll)
        {
            stage.Say(line);

            Assert.That(guard.Angles, Is.EqualTo(new Vector3(pitch, yaw, roll)));
            Assert.That(guard.Place, Is.EqualTo(HERE));
        }

        [Test]
        public void ANumberCanBeAVariable()
        {
            stage.Numbers["high"] = 12.5;

            stage.Say("AI_SetXYZ guard .5 -4 high");

            Assert.That(guard.Place, Is.EqualTo(new Vector3(0.5f, -4f, 12.5f)));
        }

        [Test]
        public void SomePlacingsAreSeenAtOnce()
        {
            stage.Say("ENT_InstantXYZ guard 10 20 30");
            Assert.That(guard.PlaceBefore, Is.EqualTo(new Vector3(10f, 20f, 30f)));
            Assert.That(guard.PlaceNext, Is.EqualTo(new Vector3(10f, 20f, 30f)));

            stage.Tick();
            stage.Say("ENT_InstantYPR guard 40 50 60");
            Assert.That(guard.Place, Is.EqualTo(new Vector3(10f, 20f, 30f)));
            Assert.That(guard.AnglesBefore, Is.EqualTo(new Vector3(50f, 40f, 60f)));
        }

        [Test]
        public void WhoeverWasJustMadeIsSeenWhereHeIsPut()
        {
            stage.Say("AI_SpawnEntity made npc").Say("AI_SetXYZ made 10 20 30").Say("AI_SetYaw made 40");
            Entity made = stage.Level.Find((int)stage.Numbers["made"]);
            Assert.That(made.PlaceBefore, Is.EqualTo(new Vector3(10f, 20f, 30f)));
            Assert.That(made.AnglesBefore.Y, Is.EqualTo(40f));
            Assert.That((made.PlaceNext, made.AnglesNext), Is.EqualTo((made.Place, made.Angles)));

            stage.Tick();
            stage.Say("AI_SetXYZ made 0 0 0");
            Assert.That(made.PlaceBefore, Is.EqualTo(new Vector3(10f, 20f, 30f)));
        }

        [Test]
        public void TheLeaderIsWhereHeIsPutAndTheViewTurnsWithHim()
        {
            stage.Say("AI_SetXYZ hero 10 20 90");
            Assert.That(stage.Hero.PlaceBefore, Is.EqualTo(new Vector3(10f, 20f, 90f)));
            Assert.That(stage.Hero.PlaceNext, Is.EqualTo(new Vector3(10f, 20f, 90f)));
            Assert.That(stage.Said, Is.Empty);

            stage.Say("AI_SetYaw hero 45");
            Assert.That(stage.Hero.AnglesBefore.Y, Is.EqualTo(45f));
            Assert.That(stage.Said, Is.EqualTo(new[] { "view turns to 45" }));
            stage.Say("AI_SetYaw guard 45");
            Assert.That(stage.Said, Has.Count.EqualTo(1));
        }

        [Test]
        public void ThePitchOfTheLeaderTurnsTheViewToo()
        {
            stage.Say("AI_SetPitch hero 10");

            Assert.That(stage.Said, Is.EqualTo(new[] { "view turns to 0" }));
        }

        [Test]
        public void ADialogIsToldWhereSomebodyIs()
        {
            guard.PutAt(HERE, new Vector3(4f, -5f, 6f));

            stage.Say("AI_GetXYZ guard x y z").Say("AI_GetYaw guard yaw").Say("AI_GetRoll guard roll")
                .Say("AI_GetPlayerLocation px py pz");

            Assert.That(stage.Numbers["x"], Is.EqualTo(1));
            Assert.That(stage.Numbers["y"], Is.EqualTo(2));
            Assert.That(stage.Numbers["z"], Is.EqualTo(3));
            Assert.That(stage.Numbers["yaw"], Is.EqualTo(-5));
            Assert.That(stage.Numbers["roll"], Is.EqualTo(6));
            Assert.That(stage.Numbers["px"], Is.EqualTo(10));
            Assert.That(stage.Numbers["py"], Is.EqualTo(20));
            Assert.That(stage.Numbers["pz"], Is.EqualTo(30));
        }

        [TestCase("AI_Distance2d", 5)]
        [TestCase("AI_Distance3d", 13)]
        [TestCase("AI_DistanceSquared3d", 169)]
        public void ADialogIsToldHowFarTwoAreApart(string command, int distance)
        {
            stage.Add("other", HERE + new Vector3(3f, 4f, 12f));

            stage.Say(command + " far guard other");

            Assert.That(stage.Numbers["far"], Is.EqualTo(distance).Within(1e-4));
        }

        [TestCase("AI_SetPitch hero 10", true)]
        [TestCase("AI_SetYaw hero 10", true)]
        [TestCase("AI_SetRoll hero 10", false)]
        [TestCase("ENT_InstantYPR hero 10 20 30", false)]
        public void OnlyAPitchAndAYawTurnTheView(string line, bool turns)
        {
            stage.Say(line);

            Assert.That(stage.Said, turns ? Has.Count.EqualTo(1) : Is.Empty);
        }

        [Test]
        public void AllWhoWereMadeInATickArePutAtOnce()
        {
            stage.Say("AI_SpawnEntity one npc").Say("AI_SpawnEntity two npc")
                .Say("AI_SetXYZ one 10 20 30").Say("AI_SetXYZ two 40 50 60");

            Entity one = stage.Level.Find((int)stage.Numbers["one"]);
            Entity two = stage.Level.Find((int)stage.Numbers["two"]);
            Assert.That(one.PlaceBefore, Is.EqualTo(new Vector3(10f, 20f, 30f)));
            Assert.That(two.PlaceBefore, Is.EqualTo(new Vector3(40f, 50f, 60f)));
        }
    }
}

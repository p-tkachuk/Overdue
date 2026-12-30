using System;
using System.Linq;
using System.Numerics;
using NUnit.Framework;
using Overdue.Holding;
using Overdue.Levels;
using Overdue.Maps;
using Overdue.Showing;
using Overdue.Stories;

namespace Overdue.Tests
{
    /// <summary>
    /// Section 5: who is seen in a photograph. The box of a thing 100 ahead goes from -10 to 10. So its nearer corners
    /// that count are at 91 and 9 to every side, and the farther ones at 109 and 9.
    /// </summary>
    public class PhotographSeenTests
    {
        private static readonly Vector3 HALF = new Vector3(10f);

        private CameraStage stage;

        [SetUp]
        public void SetUp() => stage = new CameraStage();

        [TearDown]
        public void TearDown() => stage.Dispose();

        [Test]
        public void TheListHasTheirWordsInTheOrderOfTheirNumbers()
        {
            stage.Add("ship", new Vector3(100f, 30f, 0f), HALF, "targetname", "Old Ship", "sequence", "3:1234");
            stage.Add("ship", new Vector3(100f, 0f, 30f), HALF);
            stage.Add("tower", new Vector3(60f, -30f, 0f), HALF, "sequence", "9:1");
            Shoot();

            Assert.That(
                stage.Photographs[0].Seen.Select(one => (one.ClassName, one.TargetName, one.Sequence)),
                Is.EqualTo(new[] { ("ship", "Old Ship", "3:1234"), ("ship", null, null), ("tower", null, "9:1") }));
        }

        [Test]
        public void OnlyWhoHasALookAndIsNotHiddenIsInIt()
        {
            stage.Add("without", new Vector3(100f, -30f, 0f), HALF).Look.Model = null;
            stage.Add("hidden", new Vector3(100f, 0f, 0f), HALF).Look.IsHidden = true;
            stage.Add("ship", new Vector3(100f, 30f, 0f), HALF).Stops = Stops.Nothing;
            Door("door", new Vector3(100f, 0f, 30f), Matter.Solid);
            Assert.That(Shoot(), Is.EqualTo("door"));
        }

        // A block 50 ahead covers all up to a side. There the line to a nearer corner is 4.9 beside the middle, and
        // that to a farther one 4.1.
        [TestCase(4.6f, "ship")]
        [TestCase(5.1f, "")]
        public void TwoPointsAreEnough(float side, string seen)
        {
            stage.Add("ship", new Vector3(100f, 0f, 0f), HALF);
            stage.Space.Add(new Vector3(49f, -90f, -90f), new Vector3(51f, side, 90f));
            Assert.That(Shoot(), Is.EqualTo(seen));
        }

        [TestCase(true, "")]
        [TestCase(false, "ship")]
        public void OnePointIsNotEnoughAndTheMiddleIsOne(bool isMiddleBehind, string seen)
        {
            stage.Add("ship", new Vector3(100f, 0f, 0f), HALF);
            stage.Space.Add(new Vector3(49f, 1f, -90f), new Vector3(51f, 4.2f, 90f));
            stage.Space.Add(new Vector3(49f, 4.2f, -90f), new Vector3(51f, 90f, -1f));
            stage.Space.Add(new Vector3(49f, -90f, -90f), new Vector3(51f, isMiddleBehind ? 1f : -1f, 90f));
            Assert.That(Shoot(), Is.EqualTo(seen));
        }

        // The gap is between two blocks 50 ahead, so it shows twice its width of the ship. None of these shows a corner.
        // The rows of points are at -8, -4, 0, 4 and 8 on the ship, and two of them have to be seen.
        [TestCase(-3.9f, 3.9f, false, "")]
        [TestCase(-3.9f, 3.9f, true, "ship")]
        [TestCase(-0.5f, 0.5f, true, "")]
        [TestCase(-0.2f, 3.9f, true, "ship")]
        [TestCase(0.2f, 1.7f, true, "")]
        public void WhoIsSeenThroughAGapCountsForThePlayerWhoWantsIt(float right, float left, bool isMended, string seen)
        {
            stage.Choices.MendsQuests = isMended;
            stage.Add("ship", new Vector3(100f, 0f, 0f), HALF);
            stage.Space.Add(new Vector3(49f, left, -90f), new Vector3(51f, 90f, 90f));
            stage.Space.Add(new Vector3(49f, -90f, -90f), new Vector3(51f, right, 90f));
            Assert.That(Shoot(), Is.EqualTo(seen));
        }

        [Test]
        public void AGapShowsAWideBoxFromItsNarrowSideAndFromAbove()
        {
            stage.Choices.MendsQuests = true;
            stage.Add("sign", new Vector3(100f, 0f, 0f), new Vector3(40f, 10f, 10f));
            stage.Space.Add(new Vector3(49f, 3.5f, -90f), new Vector3(51f, 90f, 90f));
            stage.Space.Add(new Vector3(49f, -90f, -90f), new Vector3(51f, -3.5f, 90f));
            Assert.That(Shoot(), Is.EqualTo("sign"));

            stage.Dispose();
            SetUp();
            stage.Choices.MendsQuests = true;
            stage.Views[Holder.Walking] = new Eye(Vector3.Zero, new Vector3(90f, 0f, 0f), 90f);
            stage.Add("ship", new Vector3(0f, 0f, -100f), HALF);
            stage.Space.Add(new Vector3(3.9f, -90f, -51f), new Vector3(90f, 90f, -49f));
            stage.Space.Add(new Vector3(-90f, -90f, -51f), new Vector3(-3.9f, 90f, -49f));
            Assert.That(Shoot(), Is.EqualTo("ship"));
        }

        [Test]
        public void WhoIsBehindAWallIsNotSeenByLookingCloser()
        {
            stage.Choices.MendsQuests = true;
            stage.Add("ship", new Vector3(100f, 0f, 0f), HALF);
            stage.Add("beside", new Vector3(100f, 125f, 0f), HALF);
            stage.Space.Add(new Vector3(49f, -40f, -40f), new Vector3(51f, 40f, 40f));
            Assert.That(Shoot(), Is.EqualTo(""));
        }

        [TestCase(Matter.Solid, "")]
        [TestCase(Matter.Window, "")]
        [TestCase(Matter.PlayerFence, "ship")]
        [TestCase(Matter.Mist, "ship")]
        public void WhatStopsALine(Matter matter, string seen)
        {
            stage.Add("ship", new Vector3(100f, 0f, 0f), HALF);
            stage.Space.Add(new Vector3(49f, -90f, -90f), new Vector3(51f, 90f, 90f), matter);
            Assert.That(Shoot(), Is.EqualTo(seen));

            stage.Dispose();
            SetUp();
            stage.Add("ship", new Vector3(100f, 0f, 0f), HALF);
            Door("door", new Vector3(50f, 0f, 0f), matter);
            Assert.That(Shoot(), Is.EqualTo(seen.Length > 0 ? seen : "door"));
        }

        [Test]
        public void SomebodyInFrontHidesWhoIsBehindButNotTheLeader()
        {
            stage.Add("ship", new Vector3(100f, 0f, 0f), HALF);
            stage.Add("guard", new Vector3(60f, 0f, 0f), HALF);
            Assert.That(Shoot(), Is.EqualTo("guard"));

            stage.Level.Leader.PutAt(new Vector3(30f, 0f, 0f), Vector3.Zero);
            stage.Tell("photo_delete");
            Assert.That(Shoot(), Is.EqualTo("guard"));
        }

        // Two points of the box are still in the picture when the farther corners of its nearer side are.
        [TestCase(90f, 117f, 0f, "ship")]
        [TestCase(90f, 119f, 0f, "")]
        [TestCase(90f, -117f, 0f, "ship")]
        [TestCase(90f, 0f, 90f, "ship")]
        [TestCase(90f, 0f, 92f, "")]
        [TestCase(90f, 0f, -90f, "ship")]
        [TestCase(20f, 28f, 0f, "ship")]
        [TestCase(20f, 29f, 0f, "")]
        [TestCase(20f, 0f, 23f, "ship")]
        [TestCase(20f, 0f, 24f, "")]
        public void ThePictureEndsWhereItsAngleSays(float angle, float left, float up, string seen)
        {
            stage.Views[Holder.Walking] = new Eye(Vector3.Zero, Vector3.Zero, angle);
            stage.Add("ship", new Vector3(100f, left, up), HALF);
            Assert.That(Shoot(), Is.EqualTo(seen));
        }

        [TestCase(0f, 90f, 0f, 0f, 100f, 0f)]
        [TestCase(0f, -90f, 0f, 0f, -100f, 0f)]
        [TestCase(80f, 0f, 0f, 10f, 0f, -100f)]
        [TestCase(-60f, 90f, 0f, 0f, 50f, 87f)]
        [TestCase(0f, 0f, 30f, 100f, 45f, 105f)]
        public void TheEyeLooksByItsThreeAngles(float pitch, float yaw, float roll, float x, float y, float z)
        {
            stage.Views[Holder.Walking] = new Eye(Vector3.Zero, new Vector3(pitch, yaw, roll), 90f);
            stage.Add("ship", new Vector3(x, y, z), HALF);
            stage.Add("other", new Vector3(x, -y, z), HALF).Look.IsHidden = roll == 0f;
            Assert.That(Shoot(), Is.EqualTo("ship"));
        }

        [TestCase(90f, 1.2f, "")]
        [TestCase(90f, 3f, "ship")]
        [TestCase(20f, 8f, "")]
        [TestCase(20f, 10f, "ship")]
        public void WhatIsTooNearIsNotInIt(float angle, float ahead, string seen)
        {
            stage.Views[Holder.Walking] = new Eye(Vector3.Zero, Vector3.Zero, angle);
            stage.Add("ship", new Vector3(ahead, 0f, 0f), new Vector3(0.5f));
            Assert.That(Shoot(), Is.EqualTo(seen));
        }

        [Test]
        public void TheBoxStandsAroundItsPlaceAndDoesNotTurn()
        {
            Entity ship = stage.Add("ship", Vector3.Zero, HALF);
            ship.PutAt(new Vector3(100f, 160f, -50f), new Vector3(0f, -90f, 0f));
            ship.Lowest = new Vector3(-5f, -60f, 20f);
            ship.Highest = new Vector3(5f, 20f, 60f);
            Assert.That(Shoot(), Is.EqualTo("ship"));
        }

        // A thing that is a body of the map.
        private void Door(string className, Vector3 place, Matter matter)
        {
            Entity door = stage.Add(className, place, HALF);
            door.Look.Model = null;
            door.Look.Body = 3;
            door.Stops = Stops.Body;
            stage.Space.Add(place - HALF, place + HALF, matter, door);
        }

        private string Shoot()
        {
            stage.Tell("photo_on; photo_gotoslot 0");
            stage.Snap();
            return stage.Seen();
        }
    }
}

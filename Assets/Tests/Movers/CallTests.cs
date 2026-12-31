using System.Linq;
using System.Numerics;
using NUnit.Framework;
using Overdue.Levels;
using static Overdue.Tests.MoverLevel;

namespace Overdue.Tests
{
    /// <summary>Trains that come when they are called.</summary>
    public sealed class CallTests
    {
        private const float NEAR = 0.5f;
        private static readonly Vector3 FAR_OFF = new Vector3(0f, 900f, 0f);
        private static readonly Vector3 TO_PLACE = new Vector3(51f, 51f, 11f);

        private MoverLevel level;
        private Entity train, below, above;

        [SetUp]
        public void SetUp()
        {
            level = new MoverLevel();
            below = level.AddCorner("below", Vector3.Zero);
            above = level.AddCorner("above", new Vector3(0f, 0f, 200f), "sequence", "7:10");
            train = level.AddTrain(below, "targetname", "cabin", "noise", "begin.wav;go.wav;end.wav");
            level.Add("trigger_elevator", "targetname", "call", "target", "cabin");
        }

        [Test]
        public void ItGoesWhereWhatCallsItSays()
        {
            Entity leader = level.AddLeader(FAR_OFF);
            Entity zone = level.AddZone("trigger_multiple", FAR_OFF, "target", "call", "pathtarget", "Above");

            level.Run.Touch(zone, leader);
            level.PassUntil(() => IsAt(above), 25);
            level.Pass(50);

            Assert.That(IsAt(above));
            Assert.That(level.Machine.Heard.Select(one => one.Name), Is.EqualTo(new[] { "begin.wav", "end.wav" }));
            Assert.That(level.Requests.Asked, Is.Empty, "The corner has a sequence.");
            Assert.That(train.Hum, Is.Null);
        }

        // The game takes the flag for it only from what comes there by itself.
        [Test]
        public void OneThatWasCalledToTheEndOfItsWayCountsAsOnThere()
        {
            level.Pass(1);
            Assert.That(train.Mover.StaysOn, Is.False, "before its first way");
            level.Level.CalledCorner = "above";
            level.Run.UseNamed("call");
            level.PassUntil(() => IsAt(above), 25);
            level.Pass(3);
            Assert.That((train.Mover.IsOn, train.Mover.StaysOn), Is.EqualTo((false, true)));
        }

        [Test]
        public void OneThatGoesOnByItselfFromWhereItWasCalledToDoesNot()
        {
            Entity last = level.AddCorner("last", new Vector3(0f, 0f, 400f));
            level.AddCorner("between", new Vector3(0f, 0f, 200f), "target", "last");
            level.Level.CalledCorner = "between";
            level.Run.UseNamed("call");
            level.PassUntil(() => IsAt(last), 60);
            level.Pass(3);
            Assert.That((train.Mover.IsOn, train.Mover.StaysOn), Is.EqualTo((false, false)));
        }

        [Test]
        public void ItCanBeCalledAgainAndAgain()
        {
            Entity up = level.AddZone(
                "trigger_multiple", FAR_OFF, "targetname", "up", "target", "call", "pathtarget", "above");
            Entity down = level.AddZone(
                "trigger_multiple", FAR_OFF, "targetname", "down", "target", "call", "pathtarget", "below");

            for (int time = 0; time < 2; time++)
            {
                level.Use(up);
                level.PassUntil(() => IsAt(above), 25);
                level.Pass(3);
                level.Use(down);
                level.PassUntil(() => IsAt(below), 25);
                level.Pass(3);
            }
        }

        [Test]
        public void WhoIsNobodyCallsItToTheCornerThatTheLevelNames()
        {
            level.Level.CalledCorner = "above";

            level.Run.UseNamed("call");
            level.PassUntil(() => IsAt(above), 25);
        }

        // Scenes that ride a lift go by that: a tick earlier its floor is not where they look for it.
        [Test]
        public void ItIsHeardATickAfterTheCallAndGoesFromTheNextOneOn()
        {
            level.Level.CalledCorner = "above";
            level.Run.UseNamed("call");

            level.Pass(1);
            AssertNear(train.Place, TO_PLACE);
            Assert.That(level.Machine.Heard.Select(one => one.Name), Is.EqualTo(new[] { "begin.wav" }));

            level.Pass(1);
            AssertNear(train.Place, TO_PLACE + new Vector3(0f, 0f, 10f));
        }

        [Test]
        public void AThingThatNamesNoCornerDoesNotCallIt()
        {
            level.Level.CalledCorner = "above";
            level.AddZone("trigger_multiple", FAR_OFF, "targetname", "up", "target", "call");

            level.Run.UseNamed("up");
            level.Pass(30);

            Assert.That(IsAt(below));
        }

        [TestCase(null)]
        [TestCase("nowhere")]
        public void WithoutACornerItStays(string corner)
        {
            level.Level.CalledCorner = corner;

            level.Run.UseNamed("call");
            level.Pass(30);

            Assert.That(IsAt(below));
            Assert.That(level.Machine.Heard, Is.Empty);
        }

        [Test]
        public void ACallOnItsWayIsNotHeard()
        {
            level.Level.CalledCorner = "above";
            level.Run.UseNamed("call");
            level.Pass(5);

            level.Level.CalledCorner = "below";
            level.Run.UseNamed("call");
            level.PassUntil(() => IsAt(above), 25);
            level.Pass(50);

            Assert.That(IsAt(above));
        }

        [Test]
        public void ItStopsWhereTheCornerSaysSoAndCanBeCalledFromThere()
        {
            Entity low = level.AddCorner("low", new Vector3(500f, 0f, 0f), "wait", "-1", "target", "high");
            Entity high = level.AddCorner("high", new Vector3(500f, 0f, 150f), "wait", "-1", "target", "low");
            train = level.AddTrain(low, "targetname", "other");
            level.Add("trigger_elevator", "targetname", "callother", "target", "other");
            level.Level.CalledCorner = "high";

            level.Run.UseNamed("callother");
            level.PassUntil(() => IsAt(high), 20);
            level.Pass(50);
            Assert.That(IsAt(high));

            level.Level.CalledCorner = "low";
            level.Run.UseNamed("callother");
            level.PassUntil(() => IsAt(low), 20);
            level.Pass(50);
            Assert.That(IsAt(low));
        }

        [Test]
        public void ACallToWhereItStandsIsHeardEachTime()
        {
            level.Level.CalledCorner = "below";

            for (int time = 0; time < 2; time++)
            {
                level.Machine.Heard.Clear();
                level.Run.UseNamed("call");
                level.Pass(10);

                Assert.That(IsAt(below));
                Assert.That(level.Machine.Heard.Select(one => one.Name), Is.EqualTo(new[] { "begin.wav", "end.wav" }));
            }
        }

        [Test]
        public void AnyTrainOfTheNameWithoutAWayComesToo()
        {
            Entity other = level.AddPlatform("func_train", "targetname", "raft", "origin", "51 51 500");
            level.Add("trigger_elevator", "targetname", "callraft", "target", "raft");
            level.Level.CalledCorner = "above";

            level.Pass(5);
            AssertNear(other.Place, new Vector3(51f, 51f, 500f));

            level.Run.UseNamed("callraft");
            level.PassUntil(() => Vector3.Distance(other.Place - TO_PLACE, above.Place) < NEAR, 40);
        }

        private bool IsAt(Entity corner) => Vector3.Distance(train.Place - TO_PLACE, corner.Place) < NEAR;
    }
}

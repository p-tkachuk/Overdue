using System.Linq;
using System.Numerics;
using NUnit.Framework;
using Overdue.Levels;
using static Overdue.Tests.MoverLevel;

namespace Overdue.Tests
{
    /// <summary>A button, which goes in and comes out again.</summary>
    public sealed class PressedButtonTests
    {
        // It is 12 thick, and 4 of that are left when it is in.
        private static readonly Vector3 PRESSED = new Vector3(-8f, 0f, 0f);

        private MoverLevel level;
        private Entity leader;

        [SetUp]
        public void SetUp()
        {
            level = new MoverLevel();
            leader = level.AddLeader(new Vector3(100f, 0f, 0f));
        }

        [Test]
        public void TheLeaderPressesItByATouch()
        {
            Entity button = AddButton("message", "Hello");

            level.Run.Touch(button, leader);
            Assert.That(level.Requests.Asked, Is.Empty);
            AssertTook(level.PassUntil(() => IsAt(button, PRESSED)), 2);
            level.Pass(1);

            Assert.That(level.Requests.Asked, Is.EqualTo(new[] { "say Hello" }));
            Assert.That(level.Machine.Heard, Is.Empty);
        }

        [Test]
        public void ItComesOutAfterItsWait()
        {
            Entity button = AddButton();
            level.Use(button);
            level.PassUntil(() => IsAt(button, PRESSED));

            AssertTook(level.PassUntil(() => !IsAt(button, PRESSED)), 30);
            AssertTook(level.PassUntil(() => IsAt(button, Vector3.Zero)), 1);
        }

        [Test]
        public void WithAWaitBelowZeroItStays()
        {
            Entity button = AddButton("wait", "-1");
            level.Use(button);

            level.Pass(100);

            AssertNear(button.Place, PRESSED);
        }

        [Test]
        public void SpeedAndLipAreItsOwn()
        {
            Entity button = AddButton("speed", "10", "lip", "2");
            level.Use(button);

            AssertTook(level.PassUntil(() => IsAt(button, new Vector3(-10f, 0f, 0f))), 10);
        }

        [Test]
        public void ATouchDoesNotPressOneWithAName()
        {
            Entity button = AddButton("targetname", "start");

            level.Run.Touch(button, leader);
            level.Pass(10);
            AssertNear(button.Place, Vector3.Zero);

            level.Run.UseNamed("start");
            level.Pass(10);
            AssertNear(button.Place, PRESSED);
        }

        [Test]
        public void OthersDoNotPressItByATouch()
        {
            Entity button = AddButton();

            level.Run.Touch(button, level.AddWalker(new Vector3(200f, 0f, 0f)));
            level.Pass(10);

            AssertNear(button.Place, Vector3.Zero);
        }

        [Test]
        public void WhileItIsInPressingItDoesNothing()
        {
            Entity button = AddButton("target", "gate", "wait", "2");
            level.AddZone("trigger_multiple", new Vector3(0f, 900f, 0f), "targetname", "gate", "sequence", "5:10");
            level.Use(button);
            level.PassUntil(() => IsAt(button, PRESSED));
            level.Pass(10);

            level.Use(button);

            AssertTook(level.PassUntil(() => !IsAt(button, PRESSED)), 10);
            Assert.That(level.Requests.Asked, Has.Count.EqualTo(1));
        }

        [Test]
        public void WhileItComesOutItCanBePressedAgain()
        {
            Entity button = AddButton("wait", "1", "speed", "10");
            level.Use(button);
            level.PassUntil(() => IsAt(button, PRESSED));
            level.PassUntil(() => button.Place.X > -5f);

            level.Use(button);

            level.PassUntil(() => IsAt(button, PRESSED), 8);
        }

        private static bool IsAt(Entity button, Vector3 place) => Vector3.Distance(button.Place, place) < NEARLY;

        private Entity AddButton(params string[] words) => level.AddBody(
            "func_button", Vector3.Zero, new Vector3(10f, 60f, 20f), words.Concat(new[] { "angle", "180" }).ToArray());
    }
}

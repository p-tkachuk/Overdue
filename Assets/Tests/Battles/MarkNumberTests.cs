using System.Collections.Generic;
using System.Numerics;
using NUnit.Framework;
using Overdue.Battles;
using Overdue.Showing;

namespace Overdue.Tests
{
    /// <summary>
    /// The numbers that rise. The eye is at 0, 0, 0 with an angle of view of 90 degrees, so that a place as far to a
    /// side as ahead is 320 from the middle of the screen. The numbers begin 40 above where somebody stands.
    /// </summary>
    public class MarkNumberTests
    {
        private MarkStage stage;

        [SetUp]
        public void Prepare()
        {
            stage = new MarkStage();
            stage.Look(Vector3.Zero);
            stage.Gnaw.Body.PutAt(new Vector3(400f, -100f, 0f), Vector3.Zero);
            stage.Nib.Body.PutAt(new Vector3(400f, 201f, -141f), Vector3.Zero);
        }

        private Rising Rise(string text, RisingKind kind = RisingKind.Harm, Fighter over = null, float age = 1.75f)
        {
            var one = new Rising(over ?? stage.Gnaw, text, kind) { Age = age };
            stage.Battle.Rising.Add(one);
            return one;
        }

        private string Shown(float seconds = 0f)
        {
            stage.Frame(seconds);
            return stage.Numbers();
        }

        [Test]
        public void ItBeginsAboveTheMiddleOfHisBox()
        {
            Rise("12", age: 0f);
            Assert.That(Shown(), Is.EqualTo("_message \"12\" 400,208 1 1 1 0.00"));
        }

        [TestCase(0.5f, "400,198", "0.43")]
        [TestCase(0.99f, "400,189", "0.78")]
        [TestCase(1.75f, "400,173", "")]
        [TestCase(3f, "400,148", "0.43")]
        [TestCase(3.4f, "400,140", "0.09")]
        public void ItRisesAndFades(float age, string place, string alpha)
        {
            Rise("12", age: 0f);
            string color = alpha.Length == 0 ? string.Empty : " 1 1 1 " + alpha;
            Assert.That(Shown(age), Is.EqualTo($"_message \"12\" {place}{color}"));
        }

        [Test]
        public void ItIsOverAfterThreeAndAHalfSeconds()
        {
            Rising one = Rise("12", age: 0f);
            Rise("13", age: 1f);
            Rise("14", age: 0f);
            Shown(2f);
            Assert.That(stage.Battle.Rising.Count, Is.EqualTo(3));
            Assert.That(one.Age, Is.EqualTo(2f).Within(0.001f));
            Shown(0.5f);
            Assert.That(stage.Battle.Rising.Count, Is.EqualTo(2));
            Assert.That(stage.Battle.Rising[0], Is.SameAs(one));
            Shown(0.96875f);
            Assert.That(stage.Battle.Rising.Count, Is.EqualTo(2));
            Shown(0.03125f);
            Assert.That(stage.Battle.Rising, Is.Empty);
            Assert.That(stage.Numbers(), Is.Empty);
        }

        [Test]
        public void ItGoesOnWhileTheGameStandsStill()
        {
            Rising one = Rise("12", age: 0f);
            stage.Frame(1f, true);
            Assert.That(one.Age, Is.EqualTo(1f));
        }

        [TestCase(RisingKind.Harm, "")]
        [TestCase(RisingKind.Help, " 0 1 1 1.00")]
        [TestCase(RisingKind.NrgGiven, " 0 1 0 1.00")]
        [TestCase(RisingKind.NrgTaken, " 1 0 0 1.00")]
        [TestCase(RisingKind.Nothing, " 0.6 0.6 0.6 1.00")]
        public void ItsColourSaysWhatItTells(RisingKind kind, string color)
        {
            Rise("Miss", kind);
            Assert.That(Shown(), Is.EqualTo("_message \"Miss\" 400,173" + color));
        }

        [Test]
        public void TheOldestIsPaintedFirst()
        {
            Rise("1");
            Rise("2", over: stage.Nib);
            Rise("3");
            Assert.That(
                Shown(),
                Is.EqualTo("_message \"1\" 400,173; _message \"2\" 159,285; _message \"3\" 400,173"));
        }

        // Also cut towards 0 where it is beside the screen, and kept from 50 to 470 before it rises.
        [TestCase(400f, 416.1f, 0f, "-12,173")]
        [TestCase(400f, -100f, 300f, "400,15")]
        [TestCase(400f, -100f, -400f, "400,435")]
        public void ItsPlaceIsCutAndKeptOnTheScreen(float x, float y, float z, string place)
        {
            stage.Gnaw.Body.PutAt(new Vector3(x, y, z), Vector3.Zero);
            Rise("12");
            Assert.That(Shown(), Is.EqualTo($"_message \"12\" {place}"));
        }

        // A wide window shows also who stands there.
        [Test]
        public void ItIsSeenBesideTheScreen()
        {
            stage.Gnaw.Body.PutAt(new Vector3(400f, 440f, 0f), Vector3.Zero);
            Rise("12");
            Assert.That(Shown(), Is.EqualTo("_message \"12\" -32,173"));
            var before = new Cutout(Vector2.Zero, Vector2.One, Vector4.One);
            var painted = new List<Cutout> { before };
            stage.Marks.Paint(painted);
            Assert.That(painted, Has.Count.EqualTo(2));
            Assert.That(painted[0].IsFree, Is.False, "It is not one of the numbers.");
            Assert.That(painted[1].IsFree);
        }

        [TestCase(15f, 0f, 0f, 90f, "422,110")]
        [TestCase(0f, 0f, 20f, 90f, "409,163")]
        [TestCase(0f, 0f, 0f, 60f, "490,190")]
        [TestCase(-20f, 350f, 10f, 75f, "398,333")]
        public void ItIsSeenAsTheEyeIsTurned(float pitch, float yaw, float roll, float view, string place)
        {
            stage.Look(new Vector3(10f, 20f, 30f), new Vector3(pitch, yaw, roll), view);
            Rise("12");
            Assert.That(Shown(), Is.EqualTo($"_message \"12\" {place}"));
        }

        [TestCase(1.99f, false)]
        [TestCase(2.01f, true)]
        [TestCase(-400f, false)]
        public void TooNearOrBehindTheEyeItIsNotSeen(float ahead, bool isSeen)
        {
            stage.Gnaw.Body.PutAt(new Vector3(ahead, 0f, -40f), Vector3.Zero);
            Rising one = Rise("12", age: 0f);
            Assert.That(Shown(1f), isSeen ? Is.Not.Empty : Is.Empty);
            Assert.That(one.Age, Is.EqualTo(1f));
        }

        [Test]
        public void WithoutHisBodyItIsNotSeenAndGoesOn()
        {
            Rising one = Rise("12", age: 0f);
            stage.Battle.Level.Remove(stage.Gnaw.Body);
            Assert.That(Shown(1f), Is.Empty);
            stage.Gnaw.Body = null;
            Assert.That(Shown(1f), Is.Empty);
            Assert.That(one.Age, Is.EqualTo(2f));
        }

        [TestCase(Phase.Opening)]
        [TestCase(Phase.Closing)]
        public void ItIsThereInEveryPhase(Phase phase)
        {
            stage.Battle.Phase = phase;
            Rise("12");
            Assert.That(Shown(), Is.EqualTo("_message \"12\" 400,173"));
        }

        [Test]
        public void PaintingChangesNothing()
        {
            Rise("12", age: 0f);
            string first = Shown(1f);
            Assert.That(stage.Numbers(), Is.EqualTo(first));
            Assert.That(stage.Battle.Rising[0].Age, Is.EqualTo(1f));
        }

        [Test]
        public void WithoutItsFontThereIsNothing()
        {
            stage.Painter.Missing.Add("_message");
            Rise("12");
            Assert.That(Shown(), Is.Empty);
        }
    }
}

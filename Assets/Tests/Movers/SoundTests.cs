using System.Linq;
using System.Numerics;
using NUnit.Framework;
using Overdue.Levels;

namespace Overdue.Tests
{
    /// <summary>What is heard of doors and trains.</summary>
    public sealed class SoundTests
    {
        private MoverLevel level;

        [SetUp]
        public void SetUp() => level = new MoverLevel();

        [Test]
        public void ThreeNamesAreForSettingOutBeingUnderWayAndArriving()
        {
            Entity door = level.AddDoor("noise", "a/begin.wav;a/Go.wav;a/end.wav", "wait", "-1");

            level.Use(door);
            level.PassUntil(() => door.Place.X > 0f);
            AssertHeard(door, "a/begin.wav");
            Assert.That(door.Hum, Is.EqualTo("a/Go.wav"));

            level.PassUntil(() => door.Mover.Stage == Stage.Away);
            AssertHeard(door, "a/begin.wav", "a/end.wav");
            Assert.That(door.Hum, Is.Null);
        }

        // The name of no sound ends what still sounds: the game cuts the setting out short when it arrives.
        [Test]
        public void OneNameIsOnlyForSettingOutAndIsCutShortOnArriving()
        {
            Entity door = level.AddDoor("noise", "begin.wav", "wait", "-1");

            level.Use(door);
            level.PassUntil(() => door.Place.X > 0f);
            Assert.That(door.Hum, Is.Null);
            AssertHeard(door, "begin.wav");
            level.Pass(20);

            AssertHeard(door, "begin.wav", "");
        }

        [Test]
        public void ANameThatIsLeftOutIsNoGap()
        {
            Entity door = level.AddDoor("noise", ";go.wav;;end.wav", "wait", "-1");

            level.Use(door);
            level.PassUntil(() => door.Place.X > 0f);
            AssertHeard(door, "go.wav");
            Assert.That(door.Hum, Is.EqualTo("end.wav"));
        }

        [Test]
        public void TheWayBackSoundsTheSameWithoutASoundOfItsOwn()
        {
            Entity door = level.AddDoor("noise", "begin.wav;go.wav;end.wav", "wait", "1");
            level.Use(door);
            level.PassUntil(() => door.Mover.Stage == Stage.Returning);
            Assert.That(door.Hum, Is.EqualTo("go.wav"));
            level.PassUntil(() => door.Mover.Stage == Stage.Home);

            Assert.That(door.Hum, Is.Null);
            AssertHeard(door, "begin.wav", "end.wav", "begin.wav", "end.wav");
        }

        [Test]
        public void TheWayBackCanHaveASoundOfItsOwn()
        {
            Entity door = level.AddDoor("noise", "begin.wav;go.wav;end.wav", "noise2", "back.wav", "wait", "1");
            level.Use(door);
            level.PassUntil(() => door.Mover.Stage == Stage.Returning);
            Assert.That(door.Hum, Is.Null);
            level.PassUntil(() => door.Mover.Stage == Stage.Home);

            AssertHeard(door, "begin.wav", "end.wav", "back.wav", "");
        }

        [Test]
        public void OfATeamOnlyTheFirstIsHeard()
        {
            Entity first = level.AddDoor("team", "gate", "noise", "a.wav;b.wav;c.wav", "wait", "-1");
            Entity second = level.AddDoor("team", "gate", "noise", "d.wav;e.wav;f.wav", "wait", "-1");

            level.Use(second);
            level.PassUntil(() => first.Place.X > 0f);
            Assert.That(first.Hum, Is.EqualTo("b.wav"));
            Assert.That(second.Hum, Is.Null);
            level.Pass(20);

            AssertHeard(first, "a.wav", "c.wav");
        }

        [Test]
        public void OfATeamWhoseFirstIsSilentNothingIsHeard()
        {
            level.AddDoor("team", "gate");
            Entity second = level.AddDoor("team", "gate", "noise", "d.wav;e.wav;f.wav");

            level.Use(second);
            level.Pass(20);

            Assert.That(level.Machine.Heard, Is.Empty);
        }

        [Test]
        public void ATrainIsHeardAtEachCorner()
        {
            Entity first = level.AddCorner("one", new Vector3(0f, 0f, 0f), "target", "two");
            level.AddCorner("two", new Vector3(100f, 0f, 0f), "target", "three");
            level.AddCorner("three", new Vector3(200f, 0f, 0f));
            Entity train = level.AddTrain(first, "noise", "begin.wav;go.wav;end.wav");

            level.PassUntil(() => train.Place.X > 151f + 10f);
            Assert.That(train.Hum, Is.EqualTo("go.wav"));
            level.Pass(20);

            Assert.That(train.Hum, Is.Null);
            AssertHeard(train, "begin.wav", "end.wav", "begin.wav", "end.wav");
        }

        // The game ends the hum only when it arrives.
        [Test]
        public void ATrainThatAUseHaltsHumsOn()
        {
            Entity first = level.AddCorner("one", new Vector3(0f, 0f, 0f), "target", "two");
            level.AddCorner("two", new Vector3(1000f, 0f, 0f));
            Entity train = level.AddTrain(first, "spawnflags", "2", "noise", "begin.wav;go.wav;end.wav");
            level.PassUntil(() => train.Place.X > 151f + 10f);

            level.Use(train);
            level.Pass(5);

            Assert.That(train.Mover.IsOn, Is.False);
            Assert.That(train.Hum, Is.EqualTo("go.wav"));
            AssertHeard(train, "begin.wav");
        }

        // The game has it heard as setting out for the next corner before it finds that it is to stay.
        // The game has it set out for the next corner and arrive again in the same tick. Only the last is heard.
        [TestCase("begin.wav;go.wav;end.wav", "end.wav")]
        [TestCase("begin.wav;go.wav", "")]
        public void ATrainThatACornerStopsOnItsWayIsHeardArrivingAndHumsWhereItStands(string noise, string last)
        {
            Entity first = level.AddCorner("one", new Vector3(0f, 0f, 0f), "target", "two");
            level.AddCorner("two", new Vector3(100f, 0f, 0f), "target", "three", "wait", "-1");
            level.AddCorner("three", new Vector3(200f, 0f, 0f));
            Entity train = level.AddTrain(first, "noise", noise);

            level.Pass(100);

            Assert.That(train.Mover.IsOn, Is.False);
            Assert.That(train.Hum, Is.EqualTo("go.wav"));
            AssertHeard(train, "begin.wav", last);
        }

        private void AssertHeard(Entity source, params string[] names)
        {
            Assert.That(level.Machine.Heard.Select(sound => sound.Name), Is.EqualTo(names));
            Assert.That(level.Machine.Heard.All(sound => sound.Source == source), Is.True);
        }
    }
}

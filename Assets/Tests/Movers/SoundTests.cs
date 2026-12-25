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

        [Test]
        public void OneNameIsOnlyForSettingOut()
        {
            Entity door = level.AddDoor("noise", "begin.wav", "wait", "-1");

            level.Use(door);
            level.PassUntil(() => door.Place.X > 0f);
            Assert.That(door.Hum, Is.Null);
            level.Pass(20);

            AssertHeard(door, "begin.wav");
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

            AssertHeard(door, "begin.wav", "end.wav", "back.wav");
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

        private void AssertHeard(Entity source, params string[] names)
        {
            Assert.That(level.Machine.Heard.Select(sound => sound.Name), Is.EqualTo(names));
            Assert.That(level.Machine.Heard.All(sound => sound.Source == source), Is.True);
        }
    }
}

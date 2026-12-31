using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using NUnit.Framework;
using Overdue.Levels;

namespace Overdue.Tests
{
    public sealed class LevelTests
    {
        private static readonly IReadOnlyDictionary<string, string> NO_WORDS = new Dictionary<string, string>();

        private Level level;

        [SetUp]
        public void MakeLevel() => level = new Level(new EmptyMap("made up"));

        [Test]
        public void NumbersGoUpAndNeverComeBack()
        {
            Entity first = level.Add(3, NO_WORDS);
            Entity second = level.Add(NO_WORDS);
            Assert.That(second.Number, Is.EqualTo(4));

            level.Remove(second);

            Assert.That(level.Find(4), Is.Null);
            Assert.That(level.Find(3), Is.SameAs(first));
            Assert.That(level.Add(NO_WORDS).Number, Is.EqualTo(5));
            Assert.Throws<ArgumentException>(() => level.Add(5, NO_WORDS));
        }

        [Test]
        public void TheLevelCanChangeWhileItIsGoneThrough()
        {
            Entity[] made = Enumerable.Range(0, 5).Select(_ => level.Add(NO_WORDS)).ToArray();
            var met = new List<int>();
            foreach (Entity entity in level.Entities)
            {
                met.Add(entity.Number);
                if (entity == made[2])
                {
                    // One behind, itself and one ahead go, and a new one comes.
                    level.Remove(made[0]);
                    level.Remove(made[2]);
                    level.Remove(made[3]);
                    level.Add(NO_WORDS);
                }
            }

            Assert.That(met, Is.EqualTo(new[] { 0, 1, 2, 4, 5 }));
        }

        [Test]
        public void TheLeaderIsOneOfTheLevelAndGoesWithIt()
        {
            Entity leader = level.Add(NO_WORDS);
            level.Leader = leader;
            Assert.Throws<ArgumentException>(() => level.Leader = new Level(new EmptyMap("other")).Add(NO_WORDS));

            level.Remove(leader);

            Assert.That(level.Leader, Is.Null);
        }

        [Test]
        public void TheLastDriverInTheListDrivesAndTheOneBeforeGoesOnAfterIt()
        {
            Entity entity = level.Add(NO_WORDS);
            Assert.That(entity.Driver, Is.EqualTo(Driver.Nobody));

            entity.Take(Driver.Scene);
            entity.Take(Driver.Walk);
            Assert.That(entity.Driver, Is.EqualTo(Driver.Scene));

            entity.LetGo(Driver.Scene);
            Assert.That(entity.Driver, Is.EqualTo(Driver.Walk));
            entity.LetGo(Driver.Walk);
            Assert.That(entity.Driver, Is.EqualTo(Driver.Nobody));
        }

        [Test]
        public void AMoveIsDrawnFromWhereTheTickBeganAndOnlyInItsTick()
        {
            Entity entity = level.Add(NO_WORDS);
            entity.PutAt(new Vector3(1f), new Vector3(10f));
            level.Ticks++;
            Assert.That(entity.PlaceBefore, Is.EqualTo(new Vector3(1f)));

            entity.MoveTo(new Vector3(2f), new Vector3(20f));
            entity.MoveTo(new Vector3(3f), new Vector3(30f));
            Assert.That((entity.PlaceBefore, entity.Place), Is.EqualTo((new Vector3(1f), new Vector3(3f))));
            Assert.That((entity.AnglesBefore, entity.Angles), Is.EqualTo((new Vector3(10f), new Vector3(30f))));

            level.Ticks++;
            Assert.That(entity.PlaceBefore, Is.EqualTo(new Vector3(3f)));

            entity.MoveTo(new Vector3(4f), Vector3.Zero);
            entity.PutAt(new Vector3(9f), Vector3.Zero);
            Assert.That(entity.PlaceBefore, Is.EqualTo(new Vector3(9f)));
        }

        [Test]
        public void AGlideIsDrawnFromTheNextTickToTheOneAfter()
        {
            Entity entity = level.Add(NO_WORDS);
            entity.PutAt(new Vector3(1f), new Vector3(10f));
            level.Ticks++;

            entity.GlideTo(new Vector3(2f), new Vector3(20f));
            entity.GlideTo(new Vector3(3f), new Vector3(30f));
            Assert.That((entity.Place, entity.Angles), Is.EqualTo((new Vector3(3f), new Vector3(30f))), "at once");
            AssertDrawn(entity, 1f, 1f);

            level.Ticks++;
            AssertDrawn(entity, 1f, 3f);
            entity.GlideTo(new Vector3(7f), new Vector3(70f));
            AssertDrawn(entity, 1f, 3f);

            level.Ticks++;
            AssertDrawn(entity, 3f, 7f);
            level.Ticks++;
            AssertDrawn(entity, 7f, 7f);
        }

        [Test]
        public void WhoGlidesAndIsMovedOrPutElsewhereGoesOnFromWhereHeIsDrawn()
        {
            Entity entity = level.Add(NO_WORDS);
            entity.PutAt(new Vector3(1f), new Vector3(10f));
            level.Ticks++;
            entity.GlideTo(new Vector3(2f), new Vector3(20f));
            level.Ticks++;

            entity.MoveTo(new Vector3(5f), new Vector3(50f));
            AssertDrawn(entity, 1f, 5f);
            entity.GlideTo(new Vector3(6f), new Vector3(60f));
            AssertDrawn(entity, 1f, 5f);

            entity.PutAt(new Vector3(9f), new Vector3(90f));
            AssertDrawn(entity, 9f, 9f);
        }

        [Test]
        public void AStepIsDrawnAtOnceOnWhateverWayItIsMade()
        {
            Entity entity = level.Add(NO_WORDS);
            entity.PutAt(new Vector3(1f), new Vector3(10f));
            level.Ticks++;
            entity.StepTo(new Vector3(2f), new Vector3(20f));
            AssertDrawn(entity, 2f, 2f);

            level.Ticks++;
            entity.MoveTo(new Vector3(4f), new Vector3(40f));
            entity.StepTo(new Vector3(5f), new Vector3(50f));
            AssertDrawn(entity, 3f, 5f);

            entity.GlideTo(new Vector3(8f), new Vector3(80f));
            level.Ticks++;
            entity.StepTo(new Vector3(9f), new Vector3(90f));
            AssertDrawn(entity, 6f, 9f);
        }

        [Test]
        public void ItGrowsFromTheScaleWithWhichTheTickBeganAndOnlyInItsTick()
        {
            Entity entity = level.Add(NO_WORDS);
            Assert.That(entity.ScaleBefore, Is.EqualTo(Vector3.One), "In the first tick too");
            entity.Look.Scale = new Vector3(2f);
            level.Ticks++;

            entity.ScaleTo(new Vector3(3f));
            entity.ScaleTo(new Vector3(4f));
            Assert.That((entity.ScaleBefore, entity.Look.Scale), Is.EqualTo((new Vector3(2f), new Vector3(4f))));

            level.Ticks++;
            Assert.That(entity.ScaleBefore, Is.EqualTo(new Vector3(4f)));

            entity.ScaleTo(new Vector3(5f));
            entity.Look.Scale = new Vector3(6f);
            Assert.That(entity.ScaleBefore, Is.EqualTo(new Vector3(6f)), "Whoever writes it himself has it at once");
        }

        // Its angles are ten times its place in these tests.
        private static void AssertDrawn(Entity entity, float from, float to)
        {
            Assert.That((entity.PlaceBefore, entity.PlaceNext), Is.EqualTo((new Vector3(from), new Vector3(to))));
            Assert.That(
                (entity.AnglesBefore, entity.AnglesNext),
                Is.EqualTo((new Vector3(from * 10f), new Vector3(to * 10f))));
        }
    }
}

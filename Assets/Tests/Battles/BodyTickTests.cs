using System.Collections.Generic;
using System.Numerics;
using NUnit.Framework;
using Overdue.Battles;
using Overdue.Levels;

namespace Overdue.Tests
{
    /// <summary>How those go on who are on their way, and when they are there.</summary>
    internal sealed class BodyTickTests
    {
        private readonly List<string> there = new List<string>();
        private BodyStage stage;
        private Fighter rat;
        private Fighter dog;
        private Fighter vex;

        [SetUp]
        public void SetUp()
        {
            there.Clear();
            stage = new BodyStage();
            stage.AddSpot(1, new Vector3(100f, 100f, 5f), 45f);
            stage.AddSpot(2, new Vector3(0f, 200f, 5f), 90f);
            rat = stage.Bring(stage.Other("rat", stage.Spot(1)));
            dog = stage.Bring(stage.Other("dog", stage.Spot(2)));
            vex = stage.Bring(stage.Member("Vex", stage.Spot(2)));
        }

        [Test]
        public void EverybodyGoesOnOnceATickInTheOrderOfTheNumbers()
        {
            stage.Stage.Arrive(dog, () => { });
            stage.Stage.Arrive(vex, () => { });
            stage.Stage.Arrive(rat, () => { });

            string order = $"tick {vex.Body.Number}, tick {rat.Body.Number}, tick {dog.Body.Number}";
            Assert.AreEqual(order, Tick());
            Assert.AreEqual(order, Tick());
        }

        [Test]
        public void OneWhoIsThereIsToldOfOnceAndAtOnce()
        {
            stage.Stage.Arrive(dog, () => there.Add("dog"));
            stage.Stage.Arrive(rat, () => there.Add($"rat after {stage.Walks.Asked[^1]}"));
            stage.Walks.LetArrive(rat.Body);
            stage.Walks.LetArrive(dog.Body);

            Tick();
            Assert.AreEqual(new[] { $"rat after tick {rat.Body.Number}", "dog" }, there);
            Assert.AreEqual("", Tick());
            Assert.AreEqual(2, there.Count);
        }

        [Test]
        public void WhatHeHasDoneBeforeDoesNotCount()
        {
            stage.Stage.Step(rat, () => there.Add("first"));
            stage.Walks.LetArrive(rat.Body);
            Tick();
            stage.Stage.Step(rat, () => there.Add("second"));

            Assert.AreEqual($"tick {rat.Body.Number}", Tick());
            Assert.AreEqual(new[] { "first" }, there);
        }

        [Test]
        public void WhoIsSentAnewForgetsTheFirstWay()
        {
            stage.Stage.Step(rat, () => there.Add("first"));
            rat.Spot = stage.Spot(2);
            stage.Stage.Step(rat, () => there.Add("second"));
            stage.Walks.LetArrive(rat.Body);

            Assert.AreEqual($"tick {rat.Body.Number}", Tick());
            Assert.AreEqual(new[] { "second" }, there);
        }

        [Test]
        public void WhoIsSentInATickGoesOnWithTheNext()
        {
            stage.Stage.Step(dog, () => { });
            stage.Stage.Step(rat, () =>
            {
                stage.Stage.Step(rat, () => there.Add("rat"));
                stage.Stage.Step(dog, () => there.Add("dog"));
            });
            stage.Walks.LetArrive(rat.Body);

            Assert.AreEqual(
                $"tick {rat.Body.Number}, send {rat.Body.Number}, send {dog.Body.Number}", Tick());
            Assert.AreEqual($"tick {rat.Body.Number}, tick {dog.Body.Number}", Tick());
        }

        [Test]
        public void WhoseWayEndsInATickIsNotWalkedInItAnyMore()
        {
            stage.Stage.Step(rat, () => stage.Stage.Remove(dog));
            stage.Stage.Step(dog, () => there.Add("dog"));
            stage.Walks.LetArrive(rat.Body);

            Assert.AreEqual($"tick {rat.Body.Number}", Tick());
            Assert.AreEqual("", Tick());
            Assert.IsEmpty(there);
        }

        [Test]
        public void TheEndOfTheBattleCanComeInTheMiddleOfATick()
        {
            stage.Stage.Step(rat, () => stage.Stage.End());
            stage.Stage.Step(dog, () => there.Add("dog"));
            stage.Walks.LetArrive(rat.Body);

            Assert.DoesNotThrow(() => Tick());
            Assert.IsEmpty(there);
            Assert.AreEqual("", Tick());
        }

        [Test]
        public void WhomASceneHasWaitsUntilItLetsHimGo()
        {
            stage.Stage.Step(rat, () => there.Add("rat"));
            stage.Walks.LetArrive(rat.Body);
            rat.Body.Take(Driver.Scene);
            Assert.AreEqual("", Tick());

            rat.Body.LetGo(Driver.Scene);
            Assert.AreEqual($"tick {rat.Body.Number}", Tick());
            Assert.AreEqual(new[] { "rat" }, there);
        }

        [Test]
        public void AStepThatTakesTooLongEndsOnTheSpot()
        {
            rat.Body.PutAt(new Vector3(60f, 60f, 0f), new Vector3(0f, 30f, 0f));
            stage.Stage.Step(rat, () => there.Add($"rat at {rat.Body.Place.X} {rat.Body.Place.Y} {rat.Body.Place.Z}"));
            for (int left = 98; left > 0; left--)
            {
                Tick();
            }

            Assert.IsEmpty(there);
            rat.Spot = stage.Spot(2);
            Assert.AreEqual($"tick {rat.Body.Number}, stop {rat.Body.Number}", Tick());
            Assert.AreEqual(new[] { "rat at 100 100 5" }, there);
            Assert.AreEqual(rat.Body.Place, rat.Body.PlaceBefore, "He does not slide there.");
            Assert.AreEqual(30f, rat.Body.Angles.Y);
            Assert.AreEqual("", Tick());
        }

        [Test]
        public void TheTicksInWhichASceneHasHimCountToo()
        {
            stage.Stage.Step(rat, () => there.Add("rat"));
            Tick();
            rat.Body.Take(Driver.Scene);
            for (int left = 40; left > 0; left--)
            {
                Assert.AreEqual("", Tick());
            }

            rat.Body.LetGo(Driver.Scene);
            for (int left = 57; left > 0; left--)
            {
                Assert.AreEqual($"tick {rat.Body.Number}", Tick());
            }

            Assert.IsEmpty(there);
            Assert.AreEqual($"tick {rat.Body.Number}, stop {rat.Body.Number}", Tick());
            Assert.AreEqual(new[] { "rat" }, there);
        }

        [Test]
        public void OneWhomASceneKeepsIsPutOnTheSpotWhenItTakesTooLong()
        {
            stage.Stage.Step(dog, () => there.Add("dog"));
            stage.Stage.Step(rat, () => there.Add($"rat at {rat.Body.Place.X} {rat.Body.Place.Y} {rat.Body.Place.Z}"));
            rat.Body.Take(Driver.Scene);
            for (int left = 98; left > 0; left--)
            {
                Assert.AreEqual($"tick {dog.Body.Number}", Tick());
            }

            Assert.IsEmpty(there);
            stage.Walks.LetArrive(dog.Body);
            Assert.AreEqual($"stop {rat.Body.Number}, tick {dog.Body.Number}", Tick());
            Assert.AreEqual(new[] { "rat at 100 100 5", "dog" }, there);
            rat.Body.LetGo(Driver.Scene);
            Assert.AreEqual("", Tick());
        }

        [Test]
        public void TheFirstWayWaitsForASceneAsLongAsItTakes()
        {
            stage.Stage.Arrive(rat, () => there.Add("rat"));
            rat.Body.Take(Driver.Scene);
            for (int left = 200; left > 0; left--)
            {
                Assert.AreEqual("", Tick());
            }

            rat.Body.LetGo(Driver.Scene);
            stage.Walks.LetArrive(rat.Body);
            Assert.IsEmpty(there);
            Tick();
            Assert.AreEqual(new[] { "rat" }, there);
        }

        [Test]
        public void WhoIsThereInTheLastOfTheseTicksIsNotPutAnywhere()
        {
            rat.Body.PutAt(new Vector3(60f, 60f, 0f), Vector3.Zero);
            stage.Stage.Step(rat, () => there.Add("rat"));
            for (int left = 98; left > 0; left--)
            {
                Tick();
            }

            stage.Walks.LetArrive(rat.Body);
            Assert.AreEqual($"tick {rat.Body.Number}", Tick());
            Assert.AreEqual(new[] { "rat" }, there);
            Assert.AreEqual(new Vector3(60f, 60f, 0f), rat.Body.Place);
        }

        [Test]
        public void TheFirstWayMayTakeAsLongAsItTakes()
        {
            stage.Stage.Arrive(rat, () => there.Add("rat"));
            stage.Stage.Arrive(vex, () => there.Add("vex"));
            for (int left = 430; left > 0; left--)
            {
                Tick();
            }

            Assert.IsEmpty(there);
        }

        [Test]
        public void ANewBattleForgetsTheOneBefore()
        {
            stage.Stage.Step(rat, () => there.Add("rat"));
            var next = new BodyStage();
            stage.Stage.Begin(next.Battle, next.Walks);

            Assert.AreEqual("", Tick());
            Assert.IsEmpty(next.Walks.Asked);
            Assert.IsTrue(stage.Has(rat.Body));
        }

        private string Tick() => stage.Walks.TickOf(stage.Stage.Tick);
    }
}

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using NUnit.Framework;
using Overdue.Levels;
using Overdue.Models;
using Overdue.Showing;
using UnityEngine;
using Object = UnityEngine.Object;
using Vector2 = System.Numerics.Vector2;
using Vector3 = System.Numerics.Vector3;

namespace Overdue.Tests
{
    /// <summary>
    /// Making what things take, letting it go, and choosing looks: spec.md, 1 and 2.
    /// </summary>
    public sealed class ThingMakingTests
    {
        // A second way to write a model's name.
        private const string OTHERWISE = "written otherwise";

        private static readonly Vector3 PLACE = new Vector3(50, 0, 0);

        private DrawnLevel level;
        private bool hasCoat;

        [OneTimeSetUp]
        public void DrawOnce()
        {
            // What Unity makes for itself with the first picture is none of the view's.
            using DrawnLevel first = CrowdedLevels.Crowded();
            first.Draw();
        }

        [SetUp]
        public void Begin()
        {
            level = new DrawnLevel();
            hasCoat = false;
            level.Paint("red", 200, 0, 0);
            level.Paint("green", 0, 200, 0);
        }

        [TearDown]
        public void End() => level.Dispose();

        // ---- Getting ready

        [Test]
        public void ThingsArePreparedPieceByPiece()
        {
            using DrawnLevel crowded = CrowdedLevels.Crowded();
            int calls = 1;
            while (!crowded.View.Prepare(crowded.Level, 0f))
            {
                calls++;
                Assert.That(calls, Is.LessThan(100000));
            }

            Assert.That(calls, Is.GreaterThan(5), "Several pieces were made in one call.");
        }

        [Test]
        public void ModelsAndThenTheirPicturesAreAskedForAhead()
        {
            Entity thing = level.AddThing(MadeUpModel.Showing("red"), PLACE);
            thing.Look.Model += "!LOOK";
            Entity other = level.AddThing(MadeUpModel.Showing("green"), PLACE);
            level.Models.IsReady = false;
            level.Pictures.IsReady = false;
            Assert.That(PrepareUntilItWaits(), Is.False);
            Assert.That(level.Models.AskedAhead, Is.SupersetOf(new[] { "model 0", other.Look.Model }));
            Assert.That(level.Models.Asked, Is.Empty, "Get would wait for a model that is still being read.");
            level.Models.IsReady = true;
            Assert.That(PrepareUntilItWaits(), Is.False);
            Assert.That(level.Pictures.AskedAhead, Is.SupersetOf(new[] { "red", "green" }));
            level.Pictures.IsReady = true;
            level.Draw();
            DrawnLevel.AssertColor(level.Middle, 0, 200, 0);
        }

        [Test]
        public void AModelThatIsNotThereIsLeftOut()
        {
            level.AddThing(MadeUpModel.Showing("red"), PLACE).Look.Model = "not there";
            level.AddThing(new MadeUpModel { IsWithoutLook = true }.Add(CrowdedLevels.OneOf("red")), PLACE);
            level.AddThing(MadeUpModel.Showing("green"), new Vector3(60, 0, 0));
            level.Draw();
            DrawnLevel.AssertColor(level.Middle, 0, 200, 0);
        }

        // ---- What changes later

        [Test]
        public void AThingCanComeLaterAndLeave()
        {
            level.Draw();
            Entity thing = level.AddThing(MadeUpModel.Showing("red"), PLACE);
            level.Draw();
            DrawnLevel.AssertColor(level.Middle, 200, 0, 0);
            level.Level.Remove(thing);
            level.Draw();
            DrawnLevel.AssertColor(level.Middle, 0, 0, 0);
        }

        [Test]
        public void AThingCanGetAnotherModel()
        {
            Entity thing = level.AddThing(MadeUpModel.Showing("red"), PLACE);
            level.Draw();
            thing.Look.Model = level.Models.Add(
                new MadeUpModel().Add(CrowdedLevels.OneOf("green"), 80, 60).Add(CrowdedLevels.OneOf("green"), 80, 60));
            level.Draw();
            DrawnLevel.AssertColor(level.Middle, 0, 200, 0);
            DrawnLevel.AssertColor(level.At(0.2, 0.2), 0, 200, 0);
            thing.Look.Model = null;
            level.Draw();
            DrawnLevel.AssertColor(level.Middle, 0, 0, 0);
            thing.Look.Model = level.Models.Add(MadeUpModel.Showing("red"));
            level.Draw();
            DrawnLevel.AssertColor(level.Middle, 200, 0, 0);
        }

        [Test]
        public void WhatLeavesIsLetGo()
        {
            var things = new List<Entity>();
            MadeUpModel model = CrowdedLevels.Moving();
            level.AddThing(model, PLACE);
            level.Draw();
            int before = CountObjects();
            for (int round = 0; round < 3; round++)
            {
                for (int number = 0; number < 5; number++)
                {
                    things.Add(level.AddThing(model, PLACE + new Vector3(number, 0, 0)));
                }

                level.Draw();
                things.ForEach(level.Level.Remove);
                things.Clear();
                level.Draw();
            }

            // What things share may stay until the level goes: a mesh, some materials.
            Assert.That(CountObjects() - before, Is.LessThan(20));
            level.View.Drop();
            int empty = CountObjects();
            level.Prepare();
            level.View.Show(level.Shown, 0f);
            level.View.Drop();
            Assert.That(CountObjects(), Is.EqualTo(empty));
        }

        [Test]
        public void AfterDropNothingOfTheThingsIsLeft()
        {
            using DrawnLevel crowded = CrowdedLevels.Crowded();
            int before = CountObjects();
            for (int round = 0; round < 3; round++)
            {
                crowded.Prepare();
                crowded.View.Show(crowded.Shown, 0f);
                Assert.That(CountObjects(), Is.GreaterThan(before));
                crowded.View.Drop();
                Assert.That(CountObjects(), Is.EqualTo(before), $"in round {round}");
            }

            crowded.View.Prepare(crowded.Level, 0f);
            crowded.View.Drop();
            Assert.That(CountObjects(), Is.EqualTo(before), "in the middle of it");
        }

        [Test]
        public void APictureThatTheMapHasTooIsKeptOnce()
        {
            level.Map.Add(DrawnLevel.Look("red"), DrawnLevel.Wall(100));
            level.Draw();
            int before = Resources.FindObjectsOfTypeAll<Texture2D>().Length;
            level.AddThing(MadeUpModel.Showing("red"), PLACE);
            level.AddThing(MadeUpModel.With(new Pass("red", Blend.Adds)), PLACE);
            level.Draw();
            Assert.That(Resources.FindObjectsOfTypeAll<Texture2D>().Length, Is.EqualTo(before));
        }

        // ---- Looks

        [Test]
        public void ALookCanBeNamed()
        {
            MadeUpModel model = MadeUpModel.Showing("red");
            model.Others.Add("GREEN", new ModelLook(new[] { CrowdedLevels.OneOf("green") }));
            Entity thing = level.AddThing(model, PLACE);
            thing.Look.Model += "!GREEN";
            level.Draw();
            DrawnLevel.AssertColor(level.Middle, 0, 200, 0);
        }

        [Test]
        public void ALookIsChosenAsTheThingGetsAnotherModel()
        {
            MadeUpModel model = GreenInCoat();
            Entity thing = level.AddThing(model, PLACE);
            level.Draw();
            DrawnLevel.AssertColor(level.Middle, 200, 0, 0);

            // The condition alone changes nothing, and neither does being hidden for a while.
            hasCoat = true;
            level.Draw();
            thing.Look.IsHidden = true;
            level.Draw();
            thing.Look.IsHidden = false;
            level.Draw();
            DrawnLevel.AssertColor(level.Middle, 200, 0, 0);
            Assert.That(model.LooksAsked, Is.LessThanOrEqualTo(2), "It is not to be asked for all the time.");

            // Neither does the same model once more, nor another one that nobody has seen.
            string written = thing.Look.Model;
            thing.Look.Model = new string(written.ToCharArray());
            level.Draw();
            thing.Look.Model = OTHERWISE;
            thing.Look.Model = written;
            level.Draw();
            DrawnLevel.AssertColor(level.Middle, 200, 0, 0);

            // The same file counts as another one when it is written otherwise.
            level.Models.Add(OTHERWISE, model);
            thing.Look.Model = OTHERWISE;
            level.Draw();
            DrawnLevel.AssertColor(level.Middle, 0, 200, 0);
            hasCoat = false;
            level.Draw();
            DrawnLevel.AssertColor(level.Middle, 0, 200, 0);
        }

        [Test]
        public void WhatIsChosenToGetReadyDoesNotCount()
        {
            level.AddThing(GreenInCoat(), PLACE);
            level.Prepare();
            hasCoat = true;
            level.View.Show(level.Shown, 0f);
            hasCoat = false;
            level.View.Show(level.Shown, 0f);
            level.Render();
            level.Render();
            DrawnLevel.AssertColor(level.Middle, 0, 200, 0);
        }

        [Test]
        public void ALookIsChosenOnlyWhereTheThingCanBeSeen()
        {
            Entity thing = level.AddThing(GreenInCoat(), PLACE);
            level.Map.SeesBox = (lowest, highest) => false;
            level.Draw();
            hasCoat = true;
            level.Map.SeesBox = (lowest, highest) => true;
            level.Draw();
            DrawnLevel.AssertColor(level.Middle, 0, 200, 0);

            // It keeps that while it is out of sight.
            level.Map.SeesBox = (lowest, highest) => false;
            hasCoat = false;
            level.Draw();
            level.Map.SeesBox = (lowest, highest) => true;
            level.Draw();
            DrawnLevel.AssertColor(level.Middle, 0, 200, 0);

            // What it was given out of sight counts as it comes into it.
            level.Map.SeesBox = (lowest, highest) => false;
            level.Models.Add(OTHERWISE, level.Models.OfName(thing.Look.Model));
            thing.Look.Model = OTHERWISE;
            hasCoat = true;
            level.Draw();
            hasCoat = false;
            level.Map.SeesBox = (lowest, highest) => true;
            level.Draw();
            DrawnLevel.AssertColor(level.Middle, 200, 0, 0);
        }

        [Test]
        public void ALookIsChosenBehindTheEyeTooAndForOneThatIsHidden()
        {
            Entity behind = level.AddThing(GreenInCoat(), new Vector3(-50, 0, 0));
            Entity hidden = level.AddThing(GreenInCoat(), PLACE);
            hidden.Look.IsHidden = true;
            level.Draw();
            hasCoat = true;
            hidden.Look.IsHidden = false;
            level.Draw();
            DrawnLevel.AssertColor(level.Middle, 200, 0, 0);
            hidden.Look.IsHidden = true;
            behind.PutAt(PLACE, default);
            level.Draw();
            DrawnLevel.AssertColor(level.Middle, 200, 0, 0);
        }

        [Test]
        public void ALookWithoutAConditionIsChosenForGoodAsTheLevelIsGotReady()
        {
            level.Map.SeesBox = (lowest, highest) => false;
            foreach (string model in new[] { level.Models.Add(MadeUpModel.Showing("red")), "nobody has this model" })
            {
                Entity behind = level.AddThing(MadeUpModel.Showing("green"), new Vector3(-50, 0, 0));
                behind.Look.Model = model;
                behind.Look.IsHidden = true;
            }

            level.Prepare();
            level.Map.AskedBoxes.Clear();
            level.View.Show(level.Shown, 0f);
            Assert.That(level.Map.AskedBoxes, Is.Empty);
        }

        // Red without its coat, and green in it.
        private MadeUpModel GreenInCoat()
        {
            MadeUpModel model = MadeUpModel.Showing("red");
            model.WhenHolds = "coat==1";
            model.Others.Add(model.WhenHolds, new ModelLook(new[] { CrowdedLevels.OneOf("green") }));
            level.Holds = condition => hasCoat && condition == "coat==1";
            return model;
        }

        // Calls it until it has nothing left to do but to wait, which it has to say soon.
        private bool PrepareUntilItWaits()
        {
            bool isDone = false;
            for (int call = 0; call < 100 && !isDone; call++)
            {
                var watch = Stopwatch.StartNew();
                isDone = level.View.Prepare(level.Level, 60000f);
                Assert.That(watch.ElapsedMilliseconds, Is.LessThan(10000), "It waits by itself.");
            }

            return isDone;
        }

        // All that Unity keeps and nobody lets go of by itself.
        private static int CountObjects() => new[]
        {
            typeof(GameObject), typeof(Mesh), typeof(Material), typeof(Texture), typeof(ScriptableObject),
        }.Sum(type => Resources.FindObjectsOfTypeAll(type).Count(IsOurs));

        // The Editor makes things of its own when it likes to.
        private static bool IsOurs(Object thing) =>
            string.IsNullOrEmpty(UnityEditor.AssetDatabase.GetAssetPath(thing)) && !IsOfEditor(thing.GetType());

        private static bool IsOfEditor(Type type) =>
            (type.Namespace ?? string.Empty).StartsWith("UnityEditor", StringComparison.Ordinal)
            || type.Assembly.GetName().Name.Contains("Editor");
    }
}

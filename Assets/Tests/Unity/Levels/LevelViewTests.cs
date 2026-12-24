using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using Overdue.Levels;
using Overdue.Maps;
using Overdue.Showing;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;
using Vector3 = System.Numerics.Vector3;

namespace Overdue.Tests
{
    /// <summary>Making a level and letting it go: spec.md, 1.</summary>
    public sealed class LevelViewTests
    {
        /// <summary>How many faces the large level has.</summary>
        public const int MANY = 3000;

        [OneTimeSetUp]
        public void DrawOnce()
        {
            // What Unity makes for itself with the first picture is none of the view's.
            using DrawnLevel level = Large();
            level.Draw();
        }

        [Test]
        public void ItIsPreparedPieceByPiece()
        {
            using DrawnLevel level = Large();
            int calls = 1;
            while (!level.View.Prepare(level.Level, 0f))
            {
                calls++;
                Assert.That(calls, Is.LessThan(100000));
            }

            // Three pictures, and the faces with three looks.
            Assert.That(calls, Is.GreaterThan(5), "Several pieces were made in one call.");
            level.View.Show(level.Shown, 0f);
            Assert.That(level.Render().Count(color => color.r + color.g + color.b > 0), Is.GreaterThan(1000));
        }

        [Test]
        public void WithTimeEnoughItIsPreparedAtOnce()
        {
            using DrawnLevel level = Large();
            Assert.That(level.View.Prepare(level.Level, 60000f), Is.True);
        }

        [Test]
        public void NothingIsDrawnWhileItIsBeingPrepared()
        {
            using DrawnLevel level = Large();
            for (int call = 0; call < 5; call++)
            {
                Assert.That(level.View.Prepare(level.Level, 0f), Is.False);
            }

            Assert.That(level.Render().Count(color => color.r + color.g + color.b > 0), Is.Zero);
        }

        [Test]
        public void AfterDropNothingIsLeft()
        {
            using DrawnLevel level = Large();
            level.Level.Weather.Sky = new Sky(new[] { "red", "red", "red", "red", "red", "red" }, 0f, Vector3.Zero);
            level.Map.Fogs = new[]
            {
                new FogBody(1, Vector3.One, DrawnLevel.Wall(50).Select(place => new FogCorner(place, 1f)).ToArray(),
                    new[] { 0, 1, 2 }, 0f, new float[0]),
            };
            level.View.Drop();
            int before = CountObjects();
            for (int round = 0; round < 3; round++)
            {
                level.Prepare();
                level.View.Show(level.Shown, 0f);
                level.Render();
                Assert.That(CountObjects(), Is.GreaterThan(before));
                level.View.Drop();
                Assert.That(CountObjects(), Is.EqualTo(before), $"in round {round}");
                Assert.That(level.Render().Count(color => color.r + color.g + color.b > 0), Is.Zero);
            }

            // Also in the middle of it, and twice.
            level.View.Prepare(level.Level, 0f);
            level.View.Drop();
            level.View.Drop();
            Assert.That(CountObjects(), Is.EqualTo(before));
        }

        [Test]
        public void AfterDisposeNothingOfTheViewIsLeft()
        {
            int before = CountObjects();
            DrawnLevel level = Large();
            level.Draw();
            Assembly ours = level.View.GetType().Assembly;
            level.Dispose();
            Assert.That(CountObjects(), Is.EqualTo(before));
            Assert.That(CalledByUnity(ours), Is.Empty, "Unity still calls it.");
        }

        [Test]
        public void AnotherLevelCanFollow()
        {
            using DrawnLevel level = Large();
            level.Draw();
            level.View.Drop();
            level.Paint("blue", 0, 0, 255);
            var map = new MadeUpDrawnMap();
            map.Add(DrawnLevel.Look("blue"), DrawnLevel.Wall(100));
            var next = new Level(map) { Weather = new Weather { Sky = new Sky(new string[0], 0f, Vector3.Zero) } };
            while (!level.View.Prepare(next, 1000f))
            {
            }

            level.View.Show(level.Shown, 0f);
            level.Render();
            Assert.That(level.Count(color => color.b == 255 && color.r == 0),
                Is.EqualTo(DrawnLevel.WIDTH * DrawnLevel.HEIGHT));
        }

        /// <summary>Thousands of small faces, with light and three pictures.</summary>
        internal static DrawnLevel Large()
        {
            var level = new DrawnLevel();
            level.Paint("red", 255, 0, 0);
            level.Paint("green", 0, 255, 0);
            level.Pictures.Add("grate", MadeUpPictures.Stripes(
                16, new Color32(0, 0, 255, 255), new Color32(0, 0, 255, 0)));
            Surface[] looks =
            {
                DrawnLevel.Look("red"), DrawnLevel.Look("green", brightness: 0.5f),
                DrawnLevel.Look("grate", Cover.CutOut),
            };
            for (int number = 0; number < MANY; number++)
            {
                float left = 100 - number % 60 * 3;
                float top = 75 - number / 60 * 3;
                byte bright = (byte)(100 + number % 100);
                level.Map.Add(looks[number % looks.Length], DrawnLevel.Wall(100, left, left - 3, top, top - 3),
                    (across, down) => new[] { bright, bright, bright }, (2 + number % 5, 2 + number % 3));
            }

            return level;
        }

        // The methods of an assembly that wait for an event of Unity's drawing.
        private static string[] CalledByUnity(Assembly ours) =>
            new[] { typeof(RenderPipelineManager), typeof(Camera), typeof(Application) }
                .SelectMany(type => type.GetFields(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic))
                .Select(field => typeof(Delegate).IsAssignableFrom(field.FieldType) ? field.GetValue(null) : null)
                .OfType<Delegate>().SelectMany(all => all.GetInvocationList())
                .Where(one => one.Method.DeclaringType.Assembly == ours).Select(one => one.Method.Name).ToArray();

        // All that Unity keeps and nobody lets go of by itself.
        private static int CountObjects() => new Type[]
        {
            typeof(GameObject), typeof(Mesh), typeof(Material), typeof(Texture), typeof(ScriptableObject),
        }.Sum(type => Resources.FindObjectsOfTypeAll(type).Count(IsOurs));

        // The Editor makes things of its own when it likes to.
        private static bool IsOurs(Object thing) =>
            string.IsNullOrEmpty(UnityEditor.AssetDatabase.GetAssetPath(thing)) && !IsOfEditor(thing.GetType());

        private static bool IsOfEditor(Type type) => (type.Namespace ?? string.Empty).StartsWith(
            "UnityEditor", StringComparison.Ordinal) || type.Assembly.GetName().Name.Contains("Editor");
    }
}

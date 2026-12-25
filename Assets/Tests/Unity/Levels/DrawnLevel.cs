using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using NUnit.Framework;
using Overdue.Levels;
using Overdue.Maps;
using Overdue.Pictures;
using Overdue.Showing;
using Overdue.Unity.Levels;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;
using Vector2 = System.Numerics.Vector2;
using Vector3 = System.Numerics.Vector3;
using Vector4 = System.Numerics.Vector4;

namespace Overdue.Tests
{
    /// <summary>
    /// A made-up level and the picture that the view draws of it. If nothing else is said, the eye stands at (0, 0, 0)
    /// and looks along +X with an angle of 90 degrees, so that a wall at a distance of 100 fills the picture when it is
    /// 200 wide and 150 high.
    /// </summary>
    internal sealed class DrawnLevel : IDisposable
    {
        public const int WIDTH = 160;
        public const int HEIGHT = 120;

        private const float FIELD_OF_VIEW = 90f;

        // How far a colour may be off, of 255.
        private const int TOLERANCE = 3;

        private readonly GameObject lens = new GameObject("Made-up camera");
        private readonly RenderTexture target;
        private readonly Texture2D copy;
        private Color32[] pixels;

        /// <param name="samples">How many of them each pixel has: 1, or 4 for smooth edges (MSAA).</param>
        /// <param name="pointer">The name of the pointer's model; null for none.</param>
        public DrawnLevel(int width = WIDTH, int height = HEIGHT, int samples = 1, string pointer = null)
        {
            Level = new Level(Map) { Weather = new Weather { Sky = new Sky(new string[0], 0f, Vector3.Zero) } };
            target = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear)
            {
                // The pipeline's own number is only for what goes to the screen.
                antiAliasing = samples,
            };
            copy = new Texture2D(width, height, TextureFormat.RGBA32, false, true);
            Camera = lens.AddComponent<Camera>();
            Camera.targetTexture = target;
            Camera.enabled = false;
            Pictures.Add("missing", MadeUpPictures.Quarters(
                2, new Color32(255, 0, 255, 255), Color.black, Color.black, new Color32(255, 0, 255, 255)));
            View = LevelViewUnderTest.Create(
                Camera, Pictures, Pictures.Get("missing"),
                new ModelSource(Models, Models, Lights, condition => Holds(condition), pointer));
            Shown.Eye = new Eye(Vector3.Zero, Vector3.Zero, FIELD_OF_VIEW);
        }

        public MadeUpDrawnMap Map { get; } = new MadeUpDrawnMap();

        public MadeUpPictures Pictures { get; } = new MadeUpPictures();

        public MadeUpModels Models { get; } = new MadeUpModels();

        public MadeUpModelLights Lights { get; } = new MadeUpModelLights();

        /// <summary>Whether a condition of a model holds.</summary>
        public Func<string, bool> Holds { get; set; } = condition => false;

        public Level Level { get; }

        public Camera Camera { get; }

        public ILevelView View { get; }

        public Shown Shown { get; } = new Shown();

        public void Dispose()
        {
            LevelViewUnderTest.End(View);
            Object.DestroyImmediate(lens);
            Object.DestroyImmediate(target);
            Object.DestroyImmediate(copy);
        }

        // ---- Putting it together

        /// <summary>A look that shows one picture as it is.</summary>
        public static Surface Look(
            string picture, Cover cover = Cover.Solid, float brightness = 1f, float opacity = 1f, float drift = 0f) =>
            new Surface(new[] { picture }, 0f, cover, brightness, opacity, drift, false, 0f, false);

        /// <summary>
        /// The corners of a wall that stands across the view and looks at the eye, from left to right and from top to
        /// bottom as the eye sees it: +Y is on its left.
        /// </summary>
        public static Vector3[] Wall(
            float distance, float left = 100, float right = -100, float top = 75, float bottom = -75) => new[]
        {
            new Vector3(distance, left, top), new Vector3(distance, right, top), new Vector3(distance, right, bottom),
            new Vector3(distance, left, bottom),
        };

        /// <summary>Adds a picture of one colour, and gives it as a name.</summary>
        public string Paint(string name, byte red, byte green, byte blue, byte alpha = 255)
        {
            Pictures.Add(name, MadeUpPictures.Plain(new Color32(red, green, blue, alpha)));
            return name;
        }

        public Entity AddThing(int body)
        {
            Entity thing = Level.Add(new Dictionary<string, string>());
            thing.Look.Body = body;
            return thing;
        }

        /// <summary>
        /// Adds a thing with a model of its own, which is known by the name "model" and a number. Without angles a made-up
        /// model shows the eye its front.
        /// </summary>
        public Entity AddThing(MadeUpModel model, Vector3 place, Vector3 angles = default)
        {
            Entity thing = Level.Add(new Dictionary<string, string>());
            thing.Look.Model = Models.Add(model);
            thing.Lowest = new Vector3(-16);
            thing.Highest = new Vector3(16);
            thing.PutAt(place, angles);
            return thing;
        }

        public void SetSky(float degreesPerSecond, Vector3 axis, params string[] pictures) =>
            Level.Weather.Sky = new Sky(pictures, degreesPerSecond, axis);

        // ---- Drawing it

        public DrawnLevel Prepare()
        {
            for (int call = 0; !View.Prepare(Level, 1000f); call++)
            {
                Assert.That(call, Is.LessThan(1000), "Prepare never comes to an end.");
            }

            return this;
        }

        /// <summary>Shows the level as it stands and draws it. Before the first time it is prepared.</summary>
        public DrawnLevel Draw(float share = 0f)
        {
            bool isFirst = pixels == null;
            if (isFirst)
            {
                Prepare();
            }

            View.Show(Shown, share);
            if (isFirst)
            {
                // The Editor can leave something out of the first picture that it draws after a change of a shader. So
                // that one does not count. All later ones do: nothing may come a picture late.
                Render();
            }

            return Render();
        }

        /// <summary>Lets the camera draw once more, without a Show.</summary>
        public DrawnLevel Render() => RenderWith(Camera);

        /// <summary>Lets another camera draw, which stands where the view's does and is not the view's.</summary>
        public DrawnLevel RenderWithAnother()
        {
            var second = new GameObject("Another camera");
            try
            {
                Camera other = second.AddComponent<Camera>();
                other.CopyFrom(Camera);
                return RenderWith(other);
            }
            finally
            {
                Object.DestroyImmediate(second);
            }
        }

        private DrawnLevel RenderWith(Camera camera)
        {
            camera.Render();
            RenderTexture before = RenderTexture.active;
            RenderTexture.active = target;
            copy.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0, false);
            RenderTexture.active = before;
            pixels = copy.GetPixels32();
            return this;
        }

        // ---- Looking at it

        /// <summary>A pixel's colour, counted from the top left corner.</summary>
        public Color32 At(int across, int down) =>
            pixels[(target.height - 1 - down) * target.width + across];

        /// <summary>The colour at a place of the picture, from 0 to 1 to the right and down.</summary>
        public Color32 At(double across, double down) => At((int)(across * target.width), (int)(down * target.height));

        public Color32 Middle => At(0.5, 0.5);

        /// <summary>How many pixels fit.</summary>
        public int Count(Func<Color32, bool> fits) => pixels.Count(fits);

        /// <summary>
        /// The first row from the top whose pixel in a column fits; the picture's height when none does.
        /// </summary>
        public int FirstRow(int column, Func<Color32, bool> fits)
        {
            int row = 0;
            while (row < target.height && !fits(At(column, row)))
            {
                row++;
            }

            return row;
        }

        public static void AssertColor(
            Color32 actual, double red, double green, double blue, int tolerance = TOLERANCE, string about = null)
        {
            string message =
                $"{about} expected ({red:0}, {green:0}, {blue:0}), was ({actual.r}, {actual.g}, {actual.b})";
            Assert.That((int)actual.r, Is.EqualTo(red).Within(tolerance), message);
            Assert.That((int)actual.g, Is.EqualTo(green).Within(tolerance), message);
            Assert.That((int)actual.b, Is.EqualTo(blue).Within(tolerance), message);
        }
    }
}

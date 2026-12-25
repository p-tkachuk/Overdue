using System;
using System.Collections.Generic;
using Overdue.Pictures;
using Overdue.Showing;
using UnityEngine;
using Vector2 = System.Numerics.Vector2;
using Vector4 = System.Numerics.Vector4;

namespace Overdue.Tests
{
    /// <summary>
    /// A made-up screen over a made-up level, as large as the game's own if nothing else is said. The level is empty
    /// and black at first.
    /// </summary>
    internal sealed class DrawnScreen : IDisposable
    {
        public static readonly Vector4 WHITE = Vector4.One;
        public static readonly Vector4 RED = new Vector4(1, 0, 0, 1);
        public static readonly Vector4 GREEN = new Vector4(0, 1, 0, 1);

        private readonly List<Cutout> cutouts = new List<Cutout>();
        private bool isDrawn;

        /// <param name="samples">How many of them each pixel has: 1, or 4 for smooth edges (MSAA).</param>
        public DrawnScreen(int width = 640, int height = 480, int samples = 1)
        {
            Level = new DrawnLevel(width, height, samples);
            View = InterfaceViewUnderTest.Create(Level.Camera);
            Level.Shown.Cutouts = cutouts;
        }

        public DrawnLevel Level { get; }

        public IInterfaceView View { get; }

        public Shown Shown => Level.Shown;

        /// <summary>What is on the screen. A test fills it.</summary>
        public List<Cutout> Cutouts => cutouts;

        public void Dispose()
        {
            InterfaceViewUnderTest.End(View);
            Level.Dispose();
        }

        // ---- Putting it together

        public void Add(float left, float top, float right, float bottom, Vector4 color) =>
            cutouts.Add(new Cutout(new Vector2(left, top), new Vector2(right, bottom), color));

        public void Add(Picture picture, float left, float top, float right, float bottom, Vector4? color = null) =>
            cutouts.Add(new Cutout(picture, new Vector2(left, top), new Vector2(right, bottom), color ?? WHITE));

        /// <summary>Adds a part of a picture.</summary>
        /// <param name="part">Left, top, right and bottom, in the picture's pixels.</param>
        public void Add(
            Picture picture, float left, float top, float right, float bottom, (float, float, float, float) part,
            PlayedPicture played = null) =>
            cutouts.Add(new Cutout(
                picture, new Vector2(left, top), new Vector2(right, bottom), new Vector2(part.Item1, part.Item2),
                new Vector2(part.Item3, part.Item4), WHITE, played));

        /// <summary>A picture by its pixels' colours, a string for each row, as <see cref="ColorOf"/> has them.</summary>
        public static Picture Draw(params string[] rows) => MadeUpPictures.Of(
            rows[0].Length, rows.Length, (across, down) => ColorOf(rows[down][across]));

        /// <summary>
        /// r, g, b and w are red, green, blue and white; a point is nothing, but green if it were seen.
        /// </summary>
        public static Color32 ColorOf(char letter) => letter switch
        {
            'r' => new Color32(255, 0, 0, 255),
            'g' => new Color32(0, 255, 0, 255),
            'b' => new Color32(0, 0, 255, 255),
            'w' => new Color32(255, 255, 255, 255),
            '.' => new Color32(0, 255, 0, 0),
            _ => new Color32(0, 0, 0, 255),
        };

        // ---- Drawing it

        public DrawnScreen Draw()
        {
            if (!isDrawn)
            {
                Level.Prepare();
            }

            Level.View.Show(Shown, 0f);
            View.Show(Shown);
            if (!isDrawn)
            {
                // As in DrawnLevel: the Editor can leave something out of its very first picture.
                Level.Render();
                isDrawn = true;
            }

            Level.Render();
            return this;
        }

        /// <summary>Draws while the level's view has no level yet, or not all of it.</summary>
        public void DrawWithoutLevel()
        {
            Level.View.Show(Shown, 0f);
            View.Show(Shown);
            Level.Render();
            Level.Render();
        }

        // ---- Looking at it

        /// <summary>A pixel of the picture, counted from the upper left one.</summary>
        public Color32 At(int across, int down) => Level.At(across, down);

        public void AssertAt(int across, int down, char letter) =>
            AssertAt(across, down, ColorOf(letter).r, ColorOf(letter).g, ColorOf(letter).b);

        public void AssertAt(int across, int down, double red, double green, double blue, int tolerance = 2) =>
            DrawnLevel.AssertColor(At(across, down), red, green, blue, tolerance, $"At {across}, {down}");
    }
}

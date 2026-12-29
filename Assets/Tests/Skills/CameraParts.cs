using System;
using System.Collections.Generic;
using System.Globalization;
using System.Numerics;
using Overdue.Leading;
using Overdue.Levels;
using Overdue.Painting;
using Overdue.Pictures;
using Overdue.Showing;

namespace Overdue.Tests
{
    /// <summary>
    /// Has every picture and every font, and can say afterwards what each cutout is: "crosshair 312 232", or
    /// "_bigfont 32 32 1: 0 1 0 0.5" for a text with its colour. A colour that changes nothing is not said. The
    /// pictures of the camera itself are as large as they have to be to cover the screen; all others have one pixel.
    /// </summary>
    internal sealed class CameraPainter : IPainter
    {
        private const string FOLDER = "graphics/photo/";
        private const string CAMERA = "camera_";
        private const int PART = 256;
        private const int LAST_PART = 128;

        private readonly Dictionary<Picture, string> said = new Dictionary<Picture, string>();

        /// <summary>What one of the cutouts is; for one that is not from here its place.</summary>
        public string Say(in Cutout one) => said.TryGetValue(one.Picture, out string what)
            ? what : FormattableString.Invariant(
                $"photograph {one.First.Place.X} {one.First.Place.Y} {one.Third.Place.X} {one.Third.Place.Y}");

        public IFont Font(string name) => new Letters(this, name);

        public bool Picture(List<Cutout> to, string name, Vector2 from, Vector2? size, Vector4 color)
        {
            string shown = name.StartsWith(FOLDER) ? name.Substring(FOLDER.Length) : "in another folder " + name;
            string stretched = size == null ? "" : " stretched";
            bool isCamera = shown.StartsWith(CAMERA);
            int width = !isCamera ? 1 : from.X == 2 * PART ? LAST_PART : PART;
            var picture = new Picture(width, isCamera ? PART : 1, new byte[width * (isCamera ? PART : 1) * 4], false);
            Add(to, FormattableString.Invariant($"{shown} {from.X} {from.Y}{stretched}"), color, picture, from);
            return true;
        }

        public bool Part(
            List<Cutout> to, string name, Vector2 from, Vector2 partFrom, Vector2 size, Vector4? color = null) =>
            throw new NotSupportedException();

        public bool Frame(List<Cutout> to, string name, Vector2 from, Vector2 size) =>
            throw new NotSupportedException();

        public void GoTo(string name, int frame) => throw new NotSupportedException();

        public void Advance(float seconds) => throw new NotSupportedException();

        private void Add(List<Cutout> to, string what, in Vector4 color) =>
            Add(to, what, color, new Picture(1, 1, new byte[4], false), Vector2.Zero);

        private void Add(List<Cutout> to, string what, in Vector4 color, Picture picture, Vector2 from)
        {
            said[picture] = color == Vector4.One ? what : what + ": " + string.Join(" ", new[]
            {
                color.X, color.Y, color.Z, color.W,
            }.AsTexts());
            to.Add(new Cutout(picture, from, from + new Vector2(picture.Width, picture.Height), color));
        }

        private sealed class Letters : IFont
        {
            private readonly CameraPainter painter;
            private readonly string name;

            public Letters(CameraPainter painter, string name)
            {
                this.painter = painter;
                this.name = name;
            }

            public int Height => 16;

            public int Width(string text) => throw new NotSupportedException();

            public int Line(List<Cutout> to, string text, int x, int y, Vector4 color)
            {
                painter.Add(to, $"{name} {x} {y} {text}", color);
                return 0;
            }

            public int Cut(List<Cutout> to, string text, int x, int y, int width, Vector4 color) =>
                throw new NotSupportedException();

            public void Middle(List<Cutout> to, string text, int x, int y, int width, int height, Vector4 color) =>
                throw new NotSupportedException();

            public int Flow(List<Cutout> to, string text, in TextRoom room, Vector4 color, int shown = int.MaxValue) =>
                throw new NotSupportedException();
        }
    }

    internal static class CameraNumbers
    {
        /// <summary>Numbers as texts, with at most two places.</summary>
        public static string[] AsTexts(this float[] numbers) =>
            Array.ConvertAll(numbers, one => one.ToString("0.##", CultureInfo.InvariantCulture));
    }

    /// <summary>Notes each angle that is set.</summary>
    internal sealed class CameraLens : ILens
    {
        public float Angle { get; private set; } = 90f;

        public int Sets { get; private set; }

        public void Set(float angle, float seconds = 0f, bool isSmooth = false)
        {
            if (seconds != 0f)
            {
                throw new NotSupportedException("It is set at once.");
            }

            Angle = angle;
            Sets++;
        }
    }

    /// <summary>Keeps who wants a picture until the frame is over.</summary>
    internal sealed class CameraMachine : IMachine
    {
        private readonly List<Action<Picture>> waiting = new List<Action<Picture>>();

        /// <summary>The size of every picture that was asked for.</summary>
        public List<(int Width, int Height)> Asked { get; } = new List<(int Width, int Height)>();

        public void Photograph(int width, int height, Action<Picture> taken)
        {
            Asked.Add((width, height));
            waiting.Add(taken);
        }

        public void Develop(Picture picture)
        {
            Action<Picture>[] all = waiting.ToArray();
            waiting.Clear();
            Array.ForEach(all, taken => taken(picture));
        }

        public void Play(SoundCue cue) => throw new NotSupportedException();

        public void Hush(Entity source) => throw new NotSupportedException();

        public void MovePointer(Vector2 place) => throw new NotSupportedException();

        public void Quit() => throw new NotSupportedException();
    }
}

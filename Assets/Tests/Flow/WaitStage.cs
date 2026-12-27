using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using NUnit.Framework;
using Overdue.Flow;
using Overdue.Painting;
using Overdue.Pictures;
using Overdue.Showing;
using Overdue.Stories;
using Overdue.Timing;

namespace Overdue.Tests
{
    /// <summary>The picture of the wait with a made-up painter, and the frames of Play.</summary>
    internal sealed class WaitStage
    {
        private readonly List<Cutout> seen = new List<Cutout>();
        private readonly IWaitPicture wait;

        /// <param name="isFirstOver">Whether the first wait of the program is over already.</param>
        public WaitStage(bool isFirstOver = true)
        {
            Texts.Texts["OneMoment"] = "Hm. ~";
            wait = FlowUnderTest.CreateWaitPicture(Painter, Texts, Clock);
            if (isFirstOver)
            {
                BeginWithoutStory();
            }
        }

        public WaitPainter Painter { get; } = new WaitPainter();

        public MadeUpTables Texts { get; } = new MadeUpTables();

        public Clock Clock { get; } = new Clock();

        public Story Story { get; } = new Story();

        /// <summary>What the last frame showed over the black, from the back to the front.</summary>
        public List<string> Seen { get; private set; }

        /// <summary>A wait begins, and its first frame is seen.</summary>
        public WaitStage Begin(bool isBetweenScenes = false) => BeginWith(Story, isBetweenScenes);

        public WaitStage BeginWithoutStory() => BeginWith(null, false);

        /// <summary>A frame, so many seconds after the last one. The time of the game stands still.</summary>
        public WaitStage Frame(float seconds)
        {
            Clock.Advance(seconds, true, false);
            return Look();
        }

        /// <summary>Whether anything is seen whose note begins like this.</summary>
        public bool Shows(string start) => Seen.Any(note => note.StartsWith(start, StringComparison.Ordinal));

        /// <summary>What a kind of note says at each of these seconds since the wait began.</summary>
        public string[] At(string start, params float[] seconds)
        {
            var notes = new List<string>();
            float last = 0f;
            foreach (float second in seconds)
            {
                Frame(second - last);
                last = second;
                notes.Add(Seen.FirstOrDefault(note => note.StartsWith(start, StringComparison.Ordinal)));
            }

            return notes.ToArray();
        }

        private WaitStage BeginWith(Story story, bool isBetweenScenes)
        {
            // It may be long since the frame before, but that was not in this wait.
            Clock.Advance(3f, false, false);
            wait.Begin(story, isBetweenScenes);
            return Look();
        }

        private WaitStage Look()
        {
            seen.Clear();
            wait.Paint(seen);
            Assert.That(seen, Is.Not.Empty, "Nothing is painted.");
            Cutout black = seen[0];
            Assert.That(
                (black.Picture, black.IsFree, black.First.Color), Is.EqualTo(((Picture)null, true, Vector4.UnitW)),
                "Black over all of the window comes first.");
            Assert.That(black.First.Place.X, Is.LessThan(-1000f));
            Assert.That(seen.Skip(1).All(one => one.First.Color == Vector4.One), "Everything else is white.");
            Seen = seen.Skip(1).Select(Painter.NoteOf).ToList();
            return this;
        }
    }

    /// <summary>
    /// Has every picture that is not named as missing, and a font whose lines are 9 high. What it paints is noted by
    /// the width of the picture, which is another one each time.
    /// </summary>
    internal sealed class WaitPainter : IPainter
    {
        private readonly List<string> notes = new List<string>();

        public HashSet<string> Missing { get; } = new HashSet<string>();

        public string NoteOf(Cutout cutout) => notes[cutout.Picture.Width - 1];

        public IFont Font(string name) => Missing.Contains(name) ? null : new WaitFont(this, name);

        public bool Picture(List<Cutout> to, string name, Vector2 from, Vector2? size, Vector4 color)
        {
            Assert.That(size, Is.Null, "It has its own size.");
            return Note(to, name, $"{name} at {from.X}, {from.Y}", color);
        }

        public bool Part(
            List<Cutout> to, string name, Vector2 from, Vector2 partFrom, Vector2 size, Vector4? color = null) => Note(
            to, name, $"{name} at {from.X}, {from.Y} from {partFrom.X}, {partFrom.Y} size {size.X}, {size.Y}",
            color ?? Vector4.One);

        public bool Frame(List<Cutout> to, string name, Vector2 from, Vector2 size) =>
            throw new NotSupportedException();

        public void GoTo(string name, int frame) => throw new NotSupportedException();

        public void Advance(float seconds) => throw new NotSupportedException("Play asks for it.");

        public bool Note(List<Cutout> to, string name, string note, Vector4 color)
        {
            if (string.IsNullOrEmpty(name) || Missing.Contains(name))
            {
                return false;
            }

            notes.Add(note);
            var picture = new Picture(notes.Count, 1, new byte[notes.Count * Pictures.Picture.PIXEL_SIZE], false);
            to.Add(new Cutout(picture, Vector2.Zero, Vector2.One, color));
            return true;
        }
    }

    internal sealed class WaitFont : IFont
    {
        private readonly WaitPainter painter;
        private readonly string name;

        public WaitFont(WaitPainter painter, string name)
        {
            this.painter = painter;
            this.name = name;
        }

        public int Height => 9;

        public int Width(string text) => 8 * text.Length;

        public int Line(List<Cutout> to, string text, int x, int y, Vector4 color)
        {
            if (text.Length > 0)
            {
                painter.Note(to, name, $"\"{text}\" in {name} at {x}, {y}", color);
            }

            return Width(text);
        }

        public int Cut(List<Cutout> to, string text, int x, int y, int width, Vector4 color) =>
            throw new NotSupportedException();

        public void Middle(List<Cutout> to, string text, int x, int y, int width, int height, Vector4 color) =>
            throw new NotSupportedException();

        public int Flow(List<Cutout> to, string text, in TextRoom room, Vector4 color, int shown = int.MaxValue) =>
            throw new NotSupportedException("It breaks lines that stay whole here.");
    }
}

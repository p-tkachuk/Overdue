using System;
using System.Collections.Generic;
using System.Globalization;
using System.Numerics;
using Overdue.Files;
using Overdue.Painting;
using Overdue.Settings;
using Overdue.Showing;
using Overdue.Stories;
using Overdue.Timing;

namespace Overdue.Skills
{
    /// <summary>
    /// What lies over the level while the photo camera is out. All of it is painted from the back to the front.
    /// </summary>
    internal sealed class CameraScreen
    {
        private const string FOLDER = "graphics/photo/";

        // What the camera itself looks like is in six pictures, three beside each other and three below them.
        private const int PARTS_IN_ROW = 3;
        private const int PART_SIZE = 256;

        // The mark of the first place. The others are to the right of it.
        private const int MARKS_LEFT = 384;
        private const int MARKS_TOP = 452;
        private const int MARK_WIDTH = 16;

        private const string FONT_OF_NUMBER = "_bigfont";
        private const string FONT_OF_HINT = "anox7";
        private const string HINT = "PhotoKeyHint";
        private const int HINT_LEFT = 32;
        private const int HINT_TOP = 440;

        // How often in a second of the game's time the number is clear and strong again.
        private const double PULSES = 2.0;

        private static readonly string[] CAMERA_WHEN_EMPTY =
        {
            FOLDER + "camera_1b", FOLDER + "camera_2b", FOLDER + "camera_3b", FOLDER + "camera_4b",
            FOLDER + "camera_5b", FOLDER + "camera_6b",
        };

        private static readonly string[] CAMERA_WHEN_FILLED =
        {
            FOLDER + "camera_1a", FOLDER + "camera_2a", FOLDER + "camera_3a", FOLDER + "camera_4a",
            FOLDER + "camera_5a", FOLDER + "camera_6a",
        };

        private static readonly Vector2 CROSSHAIR = new Vector2(312f, 232f);
        private static readonly Vector2 PHOTOGRAPH = new Vector2(192f, 144f);
        private static readonly Vector2 PHOTOGRAPH_SIZE = new Vector2(256f, 192f);
        private static readonly Vector2 ZOOM_IN = new Vector2(620f, 224f);
        private static readonly Vector2 ZOOM_OUT = new Vector2(620f, 272f);
        private static readonly Vector2 BEFORE = new Vector2(224f, 456f);
        private static readonly Vector2 BEHIND = new Vector2(320f, 456f);
        private static readonly Vector2 TAKE_OR_DELETE = new Vector2(272f, 456f);
        private static readonly Vector2 KEYS = new Vector2(26f, 376f);

        private readonly IPainter painter;
        private readonly IGameTexts texts;
        private readonly Clock clock;
        private readonly Choices choices;

        public CameraScreen(IPainter painter, IGameTexts texts, Clock clock, Choices choices)
        {
            this.painter = painter;
            this.texts = texts;
            this.clock = clock;
            this.choices = choices;
        }

        /// <param name="isHelpShown">Whether the picture with the keys is seen.</param>
        public void Paint(List<Cutout> to, Photographs photographs, ShownPlace place, bool isHelpShown)
        {
            Photograph shown = photographs[place.Number];
            PaintCamera(to, shown != null);
            if (shown == null)
            {
                Add(to, FOLDER + "crosshair", CROSSHAIR);
            }
            else
            {
                to.Add(new Cutout(shown.Picture, PHOTOGRAPH, PHOTOGRAPH + PHOTOGRAPH_SIZE, Vector4.One));
            }

            PaintMarks(to, photographs, place);
            PaintNumber(to, place.Number, shown != null);
            Add(to, FOLDER + "zoom_in", ZOOM_IN);
            Add(to, FOLDER + "zoom_out", ZOOM_OUT);
            Add(to, FOLDER + "prev_pic", BEFORE);
            Add(to, FOLDER + "next_pic", BEHIND);
            Add(to, shown == null ? FOLDER + "snapshot" : FOLDER + "delete", TAKE_OR_DELETE);
            if (isHelpShown)
            {
                Add(to, FOLDER + "photo_key", KEYS);
            }
            else
            {
                painter.Font(FONT_OF_HINT)?.Line(to, texts.Text(HINT), HINT_LEFT, HINT_TOP, Vector4.One);
            }
        }

        private void PaintCamera(List<Cutout> to, bool isFilled)
        {
            string[] parts = isFilled ? CAMERA_WHEN_FILLED : CAMERA_WHEN_EMPTY;
            for (int part = 0; part < parts.Length; part++)
            {
                var from = new Vector2(part % PARTS_IN_ROW, part / PARTS_IN_ROW) * PART_SIZE;
                if (Add(to, parts[part], from) && choices.HasSmoothPictures)
                {
                    CameraSides.Paint(to, to[to.Count - 1]);
                }
            }
        }

        private void PaintMarks(List<Cutout> to, Photographs photographs, ShownPlace shown)
        {
            for (int place = 0; place < Photographs.COUNT; place++)
            {
                Add(to, photographs[place] == null ? FOLDER + "slot_empty" : FOLDER + "slot_filled", MarkOf(place));
            }

            if (shown.IsLit)
            {
                Add(to, FOLDER + "slot_highlight", MarkOf(shown.Number));
            }
        }

        // Green on an empty place, and red on a photograph.
        private void PaintNumber(List<Cutout> to, int place, bool isFilled)
        {
            const int LEFT_WHEN_EMPTY = 32, TOP_WHEN_EMPTY = 32, LEFT_WHEN_FILLED = 202, TOP_WHEN_FILLED = 154;

            double clear = (1.0 + Math.Cos(clock.Now * PULSES * 2.0 * Math.PI)) / 2.0;
            var alpha = (float)(1.0 - clear * clear);
            string number = (place + 1).ToString(CultureInfo.InvariantCulture);
            IFont font = painter.Font(FONT_OF_NUMBER);
            if (isFilled)
            {
                font?.Line(to, number, LEFT_WHEN_FILLED, TOP_WHEN_FILLED, new Vector4(1f, 0f, 0f, alpha));
            }
            else
            {
                font?.Line(to, number, LEFT_WHEN_EMPTY, TOP_WHEN_EMPTY, new Vector4(0f, 1f, 0f, alpha));
            }
        }

        private static Vector2 MarkOf(int place) => new Vector2(MARKS_LEFT + MARK_WIDTH * place, MARKS_TOP);

        // In its own size and its own colours. Says whether there is such a picture.
        private bool Add(List<Cutout> to, string picture, Vector2 from) =>
            painter.Picture(to, picture, from, null, Vector4.One);
    }
}

using System.Collections.Generic;
using System.Numerics;
using Overdue.Painting;
using Overdue.Showing;
using Overdue.Stories;

namespace Overdue.Flow
{
    /// <summary>The usual wait: a panel with a picture of the map, its name, and hints that take turns.</summary>
    internal sealed class MapWait : IWaitFace
    {
        private const string FOLDER = "gameflow/mainmenu/";
        private const string FONT = "_anox6";

        // The texts of the story that tell of the map.
        private const string MAP_PICTURE = "MapLoadImage$";
        private const string MAP_NAME = "MapLoadDestination$";

        private static readonly IReadOnlyList<string> HINTS = new[]
        {
            "MapLoadInfo0$", "MapLoadInfo1$", "MapLoadInfo2$", "MapLoadInfo3$", "MapLoadInfo4$",
        };

        // Four seconds.
        private const int STEPS_OF_HINT = 8;

        private const char LINE_FEED = '\n';

        // The panel is put together from four pictures.
        private const int PANEL_LEFT = 122, PANEL_RIGHT = 361, PANEL_TOP = 50, PANEL_BOTTOM = 306;

        // The picture of the map, and the ornaments that lie over its lower part.
        private const int MAP_LEFT = 176, MAP_TOP = 180, ORNAMENTS_TOP = 226;

        private const int LIGHT_LEFT = 224, LIGHT_TOP = 59;
        private const int HINT_LEFT = 180, HINT_TOP = 378;
        private const int NAME_LEFT = 285, NAME_TOP = 127;

        private readonly IPainter painter;
        private readonly Story story;

        /// <param name="story">Null when there is none. Then nothing of the map is seen.</param>
        public MapWait(IPainter painter, Story story)
        {
            this.painter = painter;
            this.story = story;
        }

        public void Paint(List<Cutout> to, int step)
        {
            PaintPicture(to, FOLDER + "mm_upright.tga", PANEL_RIGHT, PANEL_TOP);
            PaintPicture(to, FOLDER + "mm_downright.tga", PANEL_RIGHT, PANEL_BOTTOM);
            PaintPicture(to, FOLDER + "mm_upleft.tga", PANEL_LEFT, PANEL_TOP);
            PaintPicture(to, FOLDER + "mm_downleft.tga", PANEL_LEFT, PANEL_BOTTOM);
            PaintPicture(to, TextOf(MAP_PICTURE), MAP_LEFT, MAP_TOP);
            PaintPicture(to, FOLDER + "mm_littlebits.pcx", MAP_LEFT, ORNAMENTS_TOP);
            if (step % 2 == 0)
            {
                PaintPicture(to, FOLDER + "mm_redlight.tga", LIGHT_LEFT, LIGHT_TOP);
            }

            PaintText(to, TextOf(HINTS[step / STEPS_OF_HINT % HINTS.Count]), HINT_LEFT, HINT_TOP);
            PaintText(to, TextOf(MAP_NAME), NAME_LEFT, NAME_TOP);
        }

        private string TextOf(string name) => story?.Variables.Text(name);

        private void PaintPicture(List<Cutout> to, string name, int x, int y)
        {
            if (!string.IsNullOrEmpty(name))
            {
                painter.Picture(to, name, new Vector2(x, y), null, Vector4.One);
            }
        }

        // Not by IFont.Flow, which would break long lines.
        private void PaintText(List<Cutout> to, string text, int x, int y)
        {
            IFont font = painter.Font(FONT);
            if (font == null || text == null)
            {
                return;
            }

            foreach (string line in text.Split(LINE_FEED))
            {
                font.Line(to, line, x, y, Vector4.One);
                y += font.Height;
            }
        }
    }
}

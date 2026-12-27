using System.Collections.Generic;
using System.Numerics;
using Overdue.Files;
using Overdue.Flow;
using Overdue.Painting;
using Overdue.Settings;
using Overdue.Showing;

namespace Overdue.Menus
{
    /// <summary>
    /// Paints the columns, and below them what there is to tell of the chosen row. All that stands below the head moves
    /// down with the height of the fonts.
    /// </summary>
    internal sealed class ModPainting
    {
        private const string HEAD_FONT = "_main12", LABEL_FONT = "_anox10", NAME_FONT = "anoxthin";
        private const string FANCY = "u_usefancy2dgraphics";

        private const string FOLDER = "graphics/interface/fatstat/";
        private const string SHEEN = FOLDER + "fs_alphasquare.tga", USUAL_GAME = FOLDER + "fs_apegame.tga",
            SCENE = FOLDER + "fs_viewcine.tga";

        private const int LEFT = 208, TOP = 255, WIDTH = 406, HEIGHT = 202;

        // The strip of the head, and its title in it.
        private const int HEAD_MARGIN = 10, TITLE_MIDDLE = 427, TITLE_TOP = 260;

        // The place of the picture. It ends at the same height whatever the font.
        private const int PICTURE_LEFT = 395, PICTURE_TOP = 275, PICTURE_WIDTH = 217, PICTURE_END = 455;

        // The tops of the texts, to which come the heights of the fonts above them.
        private const int LABEL_LEFT = 215, TEXT_LEFT = 223, TEXT_RIGHT = 382;
        private const int TEXT_TOP = 270, DESCRIPTION_TOP = 279, SCENE_TITLE_TOP = 282, LAST_LINE = 441;

        private static readonly Vector4 SHEEN_COLOR = new Vector4(1f, 1f, 1f, 0.9f);

        private readonly IPainter painter;
        private readonly IPanels panels;
        private readonly IGameTexts texts;
        private readonly ISettings settings;
        private readonly ModColumns columns;
        private readonly ModOffers offers;

        public ModPainting(
            IPainter painter, IPanels panels, IGameTexts texts, ISettings settings, ModColumns columns,
            ModOffers offers)
        {
            this.painter = painter;
            this.panels = panels;
            this.texts = texts;
            this.settings = settings;
            this.columns = columns;
            this.offers = offers;
        }

        /// <param name="withKeys">The control that has the keys; null for none.</param>
        public void PaintUnder(List<Cutout> to, Control withKeys)
        {
            bool isFancy = settings.Number(FANCY) != 0f;
            foreach (ModColumn column in columns.All)
            {
                panels.Column(to, column.Panel, isFancy);
            }

            ModColumn chosen = columns.Chosen;
            if (chosen == null)
            {
                return;
            }

            panels.Panel(to, new Vector2(LEFT, TOP), new Vector2(WIDTH, HEIGHT));
            if (isFancy)
            {
                painter.Picture(to, SHEEN, chosen.Panel.From, chosen.Panel.Size, SHEEN_COLOR);
            }

            PickList list = chosen.List;
            panels.Panel(
                to, new Vector2(list.X, list.Y), new Vector2(list.Width, list.Height), isLit: withKeys == list);
            PaintBelow(to, chosen == columns.Games);
        }

        public void PaintOver(List<Cutout> to)
        {
            foreach (ModColumn column in columns.All)
            {
                panels.ColumnName(to, column.Panel);
            }
        }

        private static void Write(List<Cutout> to, IFont font, string text, int x, int y, Vector4 color) =>
            font?.Line(to, text, x, y, color);

        private static void Flow(List<Cutout> to, IFont font, string text, int y) =>
            font?.Flow(to, text, new TextRoom(TEXT_LEFT, TEXT_RIGHT, TEXT_LEFT, y, LAST_LINE), Vector4.One);

        private void PaintBelow(List<Cutout> to, bool isOfGames)
        {
            IFont headFont = painter.Font(HEAD_FONT);
            int head = headFont?.Height ?? 0;
            to.Add(new Cutout(
                new Vector2(LEFT, TOP), new Vector2(LEFT + WIDTH, TOP + head + HEAD_MARGIN), ModColors.HEAD));
            string title = texts.Text(isOfGames ? "ArcadeGame" : "ViewCinematic");
            Write(to, headFont, title, TITLE_MIDDLE - (headFont?.Width(title) ?? 0) / 2, TITLE_TOP, Vector4.One);

            var from = new Vector2(PICTURE_LEFT, head + PICTURE_TOP);
            var size = new Vector2(PICTURE_WIDTH, PICTURE_END - from.Y);
            panels.Panel(to, from, size);
            if (isOfGames)
            {
                // The picture comes last, so that a long name ends under it.
                ModGame game = offers.ChosenGame;
                PaintGame(to, game, head);
                if (string.IsNullOrEmpty(game?.Picture) || !painter.Picture(to, game.Picture, from, size, Vector4.One))
                {
                    painter.Picture(to, USUAL_GAME, from, size, Vector4.One);
                }
            }
            else
            {
                painter.Picture(to, SCENE, from, size, Vector4.One);
                PaintScene(to, offers.ChosenScene, head);
            }
        }

        /// <param name="game">Null when none is chosen.</param>
        private void PaintGame(List<Cutout> to, ModGame game, int head)
        {
            IFont labelFont = painter.Font(LABEL_FONT), nameFont = painter.Font(NAME_FONT);
            int label = labelFont?.Height ?? 0, name = nameFont?.Height ?? 0;
            Write(to, labelFont, texts.Text("SelectedGame"), LABEL_LEFT, head + TEXT_TOP, ModColors.CYAN);
            Write(
                to, nameFont, game == null ? texts.Text("NoneSelected") : game.Name, TEXT_LEFT,
                head + label + TEXT_TOP, Vector4.One);
            if (!string.IsNullOrEmpty(game?.Description))
            {
                Flow(to, nameFont, game.Description, head + label + name + DESCRIPTION_TOP);
            }
        }

        /// <param name="scene">Null when none is chosen, of which nothing is said.</param>
        private void PaintScene(List<Cutout> to, SeenScene scene, int head)
        {
            if (scene == null)
            {
                return;
            }

            IFont font = painter.Font(LABEL_FONT);
            string label = texts.Text("SelectedCinematic", columns.Scenes.List.Chosen);
            Write(to, font, label, LABEL_LEFT, head + TEXT_TOP, ModColors.CYAN);
            Flow(to, font, scene.Title, head + (font?.Height ?? 0) + SCENE_TITLE_TOP);
        }
    }
}

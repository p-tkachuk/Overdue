using System.Collections.Generic;
using System.Numerics;
using Overdue.Painting;
using Overdue.Showing;

namespace Overdue.Menus
{
    /// <summary>Paints the box of a question: a face that grows out of the bars on black, and a text in it.</summary>
    internal sealed class QuestionFace
    {
        /// <summary>The colour of the text, and of what is written on the answers.</summary>
        public static readonly Vector4 TEXT = new Vector4(0f, 240f / FULL, 1f, 1f);

        private const string FACE = "fs_justfacelg", DARK_FACE = "fs_justfaceblk", FONT = "_main12";

        // The alpha of what nothing is seen through.
        private const float FULL = 255f;

        // Red, green and blue behind the face.
        private const float BACK = 1f / FULL;

        // Where the face is and how large, and how much further and larger when it has grown.
        private const float LEFT = 8f, LEFT_GROWN = 152.625f, TOP = 160f, TOP_GROWN = -79.375f;
        private const float SIZE = 128f, SIZE_GROWN = 352f;

        private const int TEXT_LEFT = 200, TEXT_TOP = 160, TEXT_WIDTH = 240, TEXT_HEIGHT = 110;
        private const int TITLE_MIDDLE = 320, TITLE_TOP = 50;

        private readonly MenuTools tools;

        public QuestionFace(MenuTools tools)
        {
            this.tools = tools;
        }

        /// <summary>Adds the black, which hides the menu's back wherever that goes, and the face.</summary>
        /// <param name="grown">From 0, as it begins, to 1.</param>
        public void PaintBack(List<Cutout> to, float grown)
        {
            int first = to.Count;
            to.Add(new Cutout(
                Vector2.Zero, new Vector2(Cutout.SCREEN_WIDTH, Cutout.SCREEN_HEIGHT),
                new Vector4(BACK, BACK, BACK, Alpha(grown))));
            Cutout.Send(to, first, WindowSides.All);
            PaintFace(to, FACE, grown, 1f);
        }

        /// <summary>Adds what makes the grown face dark, and the text and the title over it.</summary>
        /// <param name="darkness">From 0 to 1.</param>
        /// <param name="strength">How much of the text is seen, from 0 to 1.</param>
        public void PaintText(List<Cutout> to, Question question, float darkness, float strength)
        {
            PaintFace(to, DARK_FACE, 1f, darkness);
            IFont font = tools.Painter.Font(FONT);
            Vector4 color = TEXT;
            color.W = Alpha(strength);
            font.Middle(to, question.Text, TEXT_LEFT, TEXT_TOP, TEXT_WIDTH, TEXT_HEIGHT, color);
            if (question.Title != null)
            {
                font.Line(
                    to, question.Title, TITLE_MIDDLE - font.Width(question.Title) / 2, TITLE_TOP, color);
            }
        }

        // One of the 256 that there are.
        private static float Alpha(float share) => (int)(FULL * share) / FULL;

        private void PaintFace(List<Cutout> to, string picture, float grown, float alpha)
        {
            var from = new Vector2((int)(LEFT + LEFT_GROWN * grown), (int)(TOP + TOP_GROWN * grown));
            var size = new Vector2((int)(SIZE + SIZE_GROWN * grown));
            tools.Painter.Picture(to, MenuTools.PathOf(picture), from, size, new Vector4(1f, 1f, 1f, alpha));
        }
    }
}

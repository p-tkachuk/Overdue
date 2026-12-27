using System.Collections.Generic;
using System.Numerics;
using Overdue.Files;
using Overdue.Painting;
using Overdue.Showing;

namespace Overdue.Flow
{
    /// <summary>
    /// The wait with which the program begins: a line in the letters of the console, and dots behind it.
    /// </summary>
    internal sealed class FirstWait : IWaitFace
    {
        private const string TEXT = "OneMoment";
        private const char DOT = '.';
        private const int MOST_DOTS = 5;

        // The picture of the letters: so many in a row, and so many pixels wide and high is each.
        private const string LETTERS = "graphics/fonts/conchars.pcx";
        private const int LETTERS_IN_ROW = 16;
        private const int LETTER_SIZE = 8;

        // So many places behind each letter is the same one in another colour.
        private const int TO_OTHER_COLOR = 128;

        private const int LEFT = 260;
        private const int TOP = 240;

        private readonly IPainter painter;
        private readonly IGameTexts texts;

        public FirstWait(IPainter painter, IGameTexts texts)
        {
            this.painter = painter;
            this.texts = texts;
        }

        public void Paint(List<Cutout> to, int step)
        {
            string line = texts.Text(TEXT) + new string(DOT, step % (MOST_DOTS + 1));
            for (int index = 0; index < line.Length; index++)
            {
                int place = line[index] + TO_OTHER_COLOR;
                painter.Part(
                    to, LETTERS, new Vector2(LEFT + index * LETTER_SIZE, TOP),
                    new Vector2(place % LETTERS_IN_ROW, place / LETTERS_IN_ROW) * LETTER_SIZE,
                    new Vector2(LETTER_SIZE));
            }
        }
    }
}

using System.Collections.Generic;
using System.Numerics;
using Overdue.Files;
using Overdue.Painting;
using Overdue.Showing;

namespace Overdue.Battles
{
    /// <summary>Paints the plate of one of the party, with his face and what he has gained.</summary>
    internal sealed class ResultPlate
    {
        public const int WIDTH = 128;

        private const int TOP = 80;

        private const int FACE_LEFT = 32, FACE_TOP = 38, NAME_LEFT = 32, NAME_TOP = 116;

        // All but the name is a little further in.
        private const int FIGURES_LEFT = 37;
        private const int LEVEL_TOP = 140, EXPERIENCE_TOP = 154, GAIN_WORD_TOP = 180, GAIN_TOP = 194;
        private const int NEXT_WORD_TOP = 220, MISSING_TOP = 234;

        private readonly IPainter painter;
        private readonly IGameTexts texts;

        // What stands above his gain, and above what he still needs.
        private string gain;
        private string next;

        public ResultPlate(IPainter painter, IGameTexts texts)
        {
            this.painter = painter;
            this.texts = texts;
        }

        /// <summary>The pages are opened. It asks for the texts that are the same for all.</summary>
        public void Open()
        {
            gain = texts.Text("XpGain");
            next = texts.Text("Next");
        }

        /// <param name="sinceOpen">The seconds since the pages were opened.</param>
        public void Paint(List<Cutout> to, ResultMember member, int left, double sinceOpen)
        {
            painter.Picture(to, ResultLook.PLATE, new Vector2(left, TOP), null, Vector4.One);
            painter.Picture(
                to, member.Face, new Vector2(left + FACE_LEFT, TOP + FACE_TOP), null, Vector4.One);
            IFont letters = painter.Font(ResultLook.FONT);
            if (letters == null)
            {
                return;
            }

            float share = ResultFade.Come(sinceOpen);
            var coming = new Vector4(Vector3.One, share * share);
            int inside = left + FIGURES_LEFT;
            letters.Line(to, member.Name, left + NAME_LEFT, TOP + NAME_TOP, ResultLook.YELLOW);
            letters.Line(to, member.Level, inside, TOP + LEVEL_TOP, coming);
            letters.Line(to, member.Experience, inside, TOP + EXPERIENCE_TOP, coming);
            letters.Line(to, gain, inside, TOP + GAIN_WORD_TOP, ResultLook.YELLOW);
            letters.Line(to, member.Gain, inside, TOP + GAIN_TOP, coming);
            letters.Line(to, next, inside, TOP + NEXT_WORD_TOP, ResultLook.YELLOW);
            letters.Line(to, member.Missing, inside, TOP + MISSING_TOP, coming);
        }
    }
}

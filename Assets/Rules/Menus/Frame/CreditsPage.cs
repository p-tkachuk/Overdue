using System;
using System.Collections.Generic;
using System.Linq;
using Overdue.Files;
using Overdue.Painting;
using Overdue.Showing;
using Overdue.Timing;

namespace Overdue.Menus
{
    /// <summary>The page of the main menu on which the names of those who made the game rise.</summary>
    public sealed class CreditsPage : IMenuPage
    {
        private const string USUAL = "gameflow/anox_credits.txt", LAST = "gameflow/anox_end_credits.txt";

        // The number of the story that is above 0 at the end of the game.
        private const string IS_END = "anox_play_end_credits";

        // Where the first line begins, how far the lines are apart, and how far they rise in a second.
        private const float BEGIN = 455f, APART = 20f, SPEED = 30f;

        // Between these a line is seen.
        private const float TOP = 40f, FOOT = 480f;

        // Where a line is brightest, how far from there nothing is left of it, and the alpha of what is all there.
        private const int BRIGHTEST = 260, REACH = 220, FULL = 255;

        private readonly IGameFiles files;
        private readonly IGameTexts texts;
        private readonly IPainter painter;
        private readonly Clock clock;
        private CreditLine[] lines = Array.Empty<CreditLine>();
        private float first = BEGIN;

        public CreditsPage(IGameFiles files, IGameTexts texts, IPainter painter, Clock clock)
        {
            this.files = files;
            this.texts = texts;
            this.painter = painter;
            this.clock = clock;
        }

        public string Name => texts.Text("Credits");

        public string Help => texts.Text("ViewTheCreditsListForAnachronox");

        public bool CanOpen => lines.Length > 0;

        public Control First => null;

        public Control Last => null;

        public void Open(IMenuDesk desk)
        {
            byte[] file = null;
            bool isThere = desk.Story.Variables.Number(IS_END) > 0.0 && files.TryRead(LAST, out file);
            isThere = isThere || files.TryRead(USUAL, out file);
            lines = isThere ? Read(file) : Array.Empty<CreditLine>();
        }

        public void Show(int item) => first = BEGIN;

        public void Hide()
        {
        }

        public void Frame()
        {
            first -= SPEED * clock.RealSeconds;
            if (!Enumerable.Range(0, lines.Length).Any(line => IsSeen(PlaceOf(line))))
            {
                first = BEGIN;
            }
        }

        public bool Press(string key, HeldKeys held) => false;

        public bool MayLeave(bool closes, Action go) => true;

        public void PaintUnder(List<Cutout> to)
        {
            for (int line = 0; line < lines.Length; line++)
            {
                float place = PlaceOf(line);
                if (IsSeen(place))
                {
                    int y = (int)place;
                    int alpha = FULL * (REACH - Math.Abs(y - BRIGHTEST)) / REACH;
                    lines[line].Paint(to, painter, y, (float)alpha / FULL);
                }
            }
        }

        public void PaintOver(List<Cutout> to)
        {
        }

        // Each byte is the letter of its number.
        private static CreditLine[] Read(byte[] file) =>
            new string(Array.ConvertAll(file, letter => (char)letter))
                .Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries)
                .Select(line => new CreditLine(line)).ToArray();

        private static bool IsSeen(float place) => place > TOP && place < FOOT;

        private float PlaceOf(int line) => first + APART * line;
    }
}

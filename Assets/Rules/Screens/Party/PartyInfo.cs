using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Numerics;
using Overdue.Files;
using Overdue.Showing;
using Overdue.Stories;

namespace Overdue.Screens
{
    /// <summary>The box that says how long has been played, what money there is, and where the party is.</summary>
    internal sealed class PartyInfo
    {
        // Numbers and texts of the story.
        private const string PLANET = "current_planet", AREA = "MapLoadDestination$";

        private const int MOST_LINES = 5;
        private const int LEFT = 61, TOP = 275, LABEL_WIDTH = 117, VALUE_LEFT = 180, LINE_WIDTH = 149;

        private const long THOUSAND = 1000;

        private readonly PartyPen pen;
        private readonly IGameTexts texts;

        // As they were when the menu opened.
        private IReadOnlyList<string> area = Array.Empty<string>();

        public PartyInfo(PartyPen pen, IGameTexts texts)
        {
            this.pen = pen;
            this.texts = texts;
        }

        /// <summary>The menu opens. The area is the one that the story names now.</summary>
        public void Open(Story story) => area = LinesOf(story.Variables.Text(AREA) ?? string.Empty);

        public void Paint(List<Cutout> to, Story story, Vector2 from, Vector2 size)
        {
            pen.Box(to, from, size, texts.Text("PartyInfo"));
            int step = pen.HeightOf(PartyPen.LARGE) + 1, top = TOP;
            PaintRow(to, top, "TimeElapsed", Time(story.Played / THOUSAND));
            top += step;
            string money = story.Party.Money.ToString(CultureInfo.InvariantCulture);
            PaintRow(to, top, "PartyCashLabel", "$" + money);
            top += step;
            PaintRow(to, top, "PlanetLabel", PlanetOf((int)story.Variables.Number(PLANET)));
            top += step;
            PaintLabel(to, top, "AreaLabel");
            foreach (string line in area)
            {
                pen.WriteWithin(to, line, VALUE_LEFT, top, LINE_WIDTH, PartyPen.CYAN);
                top += step;
            }
        }

        // A dialog can also write a line break in two letters.
        private static IReadOnlyList<string> LinesOf(string text) =>
            text.Replace("\\n", "\n").Replace("\\N", "\n").Split('\n').Where(line => line.Length > 0)
                .Take(MOST_LINES).ToArray();

        private string PlanetOf(int number) => number switch
        {
            1 => "Anachronox",
            2 => "Sender Station",
            3 => "Sunder",
            4 => "Democratus",
            5 => "Verilent Hive",
            6 => "Hephaestus",
            7 => "Krapton",
            8 => "Whitendon",
            9 => "Limbus",
            20 => "Commiteon",
            21 => "Doren",
            22 => "Tensil",
            23 => "Ballotine",
            _ => texts.Text("UnknownArea"),
        };

        private string Time(long seconds)
        {
            TimeSpan time = TimeSpan.FromSeconds(seconds);
            if (time.Days > 0)
            {
                return time.Hours > 0
                    ? texts.Text("DaysAndHours", time.Days, time.Hours, time.Minutes, time.Seconds)
                    : texts.Text("DaysAndMinutes", time.Days, time.Minutes, time.Seconds);
            }

            return time.ToString(time.Hours > 0 ? "h\\:mm\\:ss" : "m\\:ss", CultureInfo.InvariantCulture);
        }

        private void PaintRow(List<Cutout> to, int top, string label, string value)
        {
            PaintLabel(to, top, label);
            pen.Write(to, value, VALUE_LEFT, top, PartyPen.CYAN);
        }

        private void PaintLabel(List<Cutout> to, int top, string label) =>
            pen.WriteWithin(to, texts.Text(label), LEFT, top, LABEL_WIDTH, PartyPen.CYAN);
    }
}

using System.Collections.Generic;
using System.Numerics;
using Overdue.Painting;
using Overdue.Parties;
using Overdue.Settings;
using Overdue.Showing;

namespace Overdue.Battles
{
    /// <summary>The plaques of the party side by side, with all that slides with them.</summary>
    internal sealed class PlaqueRow
    {
        private const string PLAQUE = ScreenPictures.FOLDER + "battle_plaque.tga";
        private const string CROSSED = ScreenPictures.FOLDER + "icon_bouge_not.bmp";
        private const int WIDTH = 200, HEIGHT = 100;
        private const int CROSSED_LEFT = 82, CROSSED_TOP = 41;

        private readonly IPainter painter;
        private readonly IGameRecords records;
        private readonly Choices choices;
        private readonly PlaqueGauge gauge = new PlaqueGauge();
        private readonly PlaqueEffects effects;
        private readonly List<Plaque> plaques = new List<Plaque>();

        public PlaqueRow(IPainter painter, IGameRecords records, Choices choices)
        {
            this.painter = painter;
            this.records = records;
            this.choices = choices;
            effects = new PlaqueEffects(painter, choices);
        }

        /// <summary>All begins anew: they come from below, and their bars are where they belong at once.</summary>
        /// <param name="party">Who has a plaque, from the left to the right.</param>
        public void Begin(IReadOnlyList<Fighter> party)
        {
            plaques.Clear();
            for (int at = 0; at < party.Count; at++)
            {
                var home = new Vector2(PlaquePlaces.Left(at, party.Count), PlaquePlaces.TOP);
                plaques.Add(new Plaque(
                    party[at], new PlaqueSlide(PlaquePlaces.Start(at), home), painter, records, choices));
            }
        }

        /// <param name="seconds">Of the game's time, for the bars alone.</param>
        public void Frame(float seconds)
        {
            foreach (Plaque one in plaques)
            {
                one.Frame(seconds);
            }
        }

        /// <param name="choice">For the bouge that is shown, and for what a choice would cost.</param>
        public void Paint(List<Cutout> to, IPlayersChoice choice)
        {
            // The picture of a plaque has holes, through which one sees the gauge and the bars.
            for (int at = 0; at < plaques.Count; at++)
            {
                Plaque one = plaques[at];
                PlaqueBox.Add(to, one.X, one.Y, WIDTH, HEIGHT, PlaqueColor.BLACK);
                gauge.Paint(to, one.X, one.Y, one.Who.Gauge);
                one.PaintBars(to, choice.ShownBouge[at], choice.Asked == one.Who ? choice.Cost : default);
            }

            foreach (Plaque one in plaques)
            {
                PaintPicture(to, PLAQUE, one.X, one.Y);
            }

            foreach (Plaque one in plaques)
            {
                PaintPicture(to, one.Portrait, one.X, one.Y);
            }

            for (int at = 0; at < plaques.Count; at++)
            {
                if (!plaques[at].CanPaySkill(choice.ShownBouge[at]))
                {
                    PaintPicture(to, CROSSED, plaques[at].X + CROSSED_LEFT, plaques[at].Y + CROSSED_TOP);
                }
            }

            foreach (Plaque one in plaques)
            {
                effects.Paint(to, one.X, one.Y, one.Who.Effects);
            }
        }

        private void PaintPicture(List<Cutout> to, string name, int x, int y) =>
            painter.Picture(to, name, new Vector2(x, y), null, Vector4.One);
    }
}

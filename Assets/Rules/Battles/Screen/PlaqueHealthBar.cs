using System;
using System.Globalization;
using System.Numerics;
using Overdue.Painting;
using Overdue.Settings;

namespace Overdue.Battles
{
    /// <summary>The bar of somebody's health. Its end stands for the shields that are up.</summary>
    internal sealed class PlaqueHealthBar
    {
        private const int HEALTH_OF_SHIELD = 10;
        private const float GREEN_FROM = 0.75f;
        private const float YELLOW_FROM = 0.25f;

        private const string FONT = "prochars2";
        private const int NUMBER_TOP = 3;
        private const float NUMBER_INSIDE_FROM = 0.65f;
        private const double HALF = 0.5;

        private readonly PlaqueShade shielded = new PlaqueShade(0x000000, 0x202020, 0x202020, 0x000000);
        private readonly PlaqueShade edge = new PlaqueShade(0x000000, 0x404040, 0x202020, 0x000000);
        private readonly PlaqueShade beyond = new PlaqueShade(0x000000, 0x00A000, 0x003000, 0x000000);
        private readonly Vector4 outerGain = PlaqueColor.Of(0x003000);
        private readonly Vector4 innerGain = PlaqueColor.Of(0x00A000);
        private readonly Vector4 numberInside = new Vector4(0.01f, 0.01f, 0.01f, 1f);

        private readonly Fighter who;
        private readonly IPainter painter;
        private readonly Choices choices;
        private readonly PlaqueRunningValue shown;

        // The shown health as it is written, kept from frame to frame.
        private int number;
        private string text;

        public PlaqueHealthBar(Fighter who, IPainter painter, Choices choices)
        {
            this.who = who;
            this.painter = painter;
            this.choices = choices;
            shown = new PlaqueRunningValue(who.Member.Health);
            number = Rounded();
            text = Written();
        }

        public void Run(float seconds)
        {
            shown.Run(who.ToldHealth, who.Member.MostHealth, seconds);
            int now = Rounded();
            if (now != number)
            {
                number = now;
                text = Written();
            }
        }

        public void Paint(in PlaqueBarPen pen)
        {
            pen.Ground();
            float health = shown.Value, told = who.ToldHealth, most = who.Member.MostHealth;
            if (most <= 0f || health <= 0f)
            {
                return;
            }

            if (choices.MendsBattles)
            {
                // Dialogs can give somebody more than he can have. The number alone tells of that.
                health = Math.Min(health, most);
                told = Math.Min(told, most);
            }

            int open = (int)(most - HEALTH_OF_SHIELD * who.Member.Shields);
            PlaqueShade shade = ShadeOf(health, open);
            pen.Strip(1, PlaqueBarPen.Pixels(Math.Min(health, open), most) - 2, shade);
            PaintShields(pen, health, open, most);
            PaintChange(pen, PlaqueBarPen.Pixels(told, most), PlaqueBarPen.Pixels(health, most));
            PaintNumber(pen, PlaqueBarPen.Share(health, most), shade.Upper);
        }

        private static PlaqueShade ShadeOf(float health, int open) =>
            health >= GREEN_FROM * open ? PlaqueShade.GREEN
            : health >= YELLOW_FROM * open ? PlaqueShade.YELLOW
            : PlaqueShade.RED;

        private void PaintShields(in PlaqueBarPen pen, float health, int open, float most)
        {
            float openShare = PlaqueBarPen.Share(open, most);
            int end = PlaqueBarPen.PixelsOf(openShare);
            pen.Strip(end, PlaqueBarPen.PixelsOf((float)(1f - openShare)), shielded);
            if (health <= open)
            {
                pen.Strip(end, 1, edge);
            }
            else
            {
                float more = (float)(PlaqueBarPen.Share(health, most) - openShare);
                pen.Strip(end - 1, PlaqueBarPen.PixelsOf(more) + 1, beyond);
            }
        }

        // What he has lost or got already, and the bar has still to run through.
        private void PaintChange(in PlaqueBarPen pen, int now, int then)
        {
            if (now < then)
            {
                pen.Lines(now, then - now, PlaqueColor.BLACK, PlaqueColor.BLACK);
            }
            else if (now > then)
            {
                pen.Lines(then, now - then, outerGain, innerGain);
            }
        }

        // It stands where there is more room for it, in the bar or behind it. Each half is cut by itself.
        private void PaintNumber(in PlaqueBarPen pen, float share, in Vector4 bright)
        {
            IFont font = painter.Font(FONT);
            if (font == null)
            {
                return;
            }

            bool isInside = share >= NUMBER_INSIDE_FROM;
            int end = PlaqueBarPen.PixelsOf(share);
            int middle = isInside ? end / 2 : end + (PlaqueBarPen.LENGTH - end) / 2;
            font.Line(
                pen.To, text, pen.X + middle - font.Width(text) / 2, pen.Y + NUMBER_TOP,
                isInside ? numberInside : bright);
        }

        private int Rounded() => (int)Math.Floor(shown.Value + HALF);

        private string Written() => number.ToString(CultureInfo.InvariantCulture);
    }
}

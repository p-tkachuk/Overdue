using System.Collections.Generic;
using Overdue.Painting;
using Overdue.Parties;
using Overdue.Settings;
using Overdue.Showing;

namespace Overdue.Battles
{
    /// <summary>What the player sees of one of the party in a battle: where his plaque is, and its three bars.</summary>
    internal sealed class Plaque
    {
        private const string PORTRAIT = ScreenPictures.FOLDER + "character_", PORTRAIT_ENDING = "_plaque.tga";
        private const int BAR_LEFT = 102;
        private const int HEALTH_TOP = 4, NRG_TOP = 23, BOUGE_TOP = 42;

        private readonly PlaqueSlide slide;
        private readonly PlaqueHealthBar health;
        private readonly PlaqueNrgBar nrg;
        private readonly PlaqueBougeBar bouge;

        public Plaque(Fighter who, PlaqueSlide slide, IPainter painter, IGameRecords records, Choices choices)
        {
            Who = who;
            this.slide = slide;
            health = new PlaqueHealthBar(who, painter, choices);
            nrg = new PlaqueNrgBar(who);
            bouge = new PlaqueBougeBar(who, records);
            Portrait = PORTRAIT + who.Record.Name.ToLowerInvariant() + PORTRAIT_ENDING;
        }

        public Fighter Who { get; }

        /// <summary>The path of his picture.</summary>
        public string Portrait { get; }

        /// <summary>Its left side now.</summary>
        public int X => slide.X;

        /// <summary>Its top now.</summary>
        public int Y => slide.Y;

        /// <param name="seconds">Of the game's time, for the bars alone.</param>
        public void Frame(float seconds)
        {
            slide.Frame();
            health.Run(seconds);
            nrg.Run(seconds);
        }

        /// <param name="shownBouge">The bouge that his bar shows.</param>
        public bool CanPaySkill(float shownBouge) => bouge.CanPay(shownBouge);

        /// <param name="cost">What a choice for him would cost; all 0 for none.</param>
        public void PaintBars(List<Cutout> to, float shownBouge, ChoiceCost cost)
        {
            health.Paint(PenAt(to, HEALTH_TOP));
            nrg.Paint(PenAt(to, NRG_TOP), cost);
            bouge.Paint(PenAt(to, BOUGE_TOP), shownBouge, cost);
        }

        private PlaqueBarPen PenAt(List<Cutout> to, int top) => new PlaqueBarPen(to, X + BAR_LEFT, Y + top);
    }
}

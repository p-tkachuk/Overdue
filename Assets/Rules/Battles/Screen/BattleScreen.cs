using System.Collections.Generic;
using Overdue.Painting;
using Overdue.Parties;
using Overdue.Settings;
using Overdue.Showing;
using Overdue.Stories;
using Overdue.Timing;

namespace Overdue.Battles
{
    /// <summary>
    /// What lies over the level in a battle: the plaques of the party, the marks at whom it is aimed, and the line of
    /// help with the news. How the player chooses is <see cref="IPlayersChoice"/>, to which all is handed on first.
    /// </summary>
    public sealed class BattleScreen : IBattleScreen
    {
        private readonly IPlayersChoice choice;
        private readonly Clock clock;
        private readonly PlaqueRow plaques;
        private readonly ScreenMarks marks;
        private readonly ScreenNews news;
        private readonly ScreenHelpLine line;

        // Null before the first one.
        private Battle battle;

        /// <param name="choice">How the player chooses. Nobody else hands on to it.</param>
        /// <param name="records">For what the skills cost.</param>
        /// <param name="clock">For the bars, the marks and the news.</param>
        /// <param name="choices">What the player has chosen in the start menu.</param>
        public BattleScreen(
            IPlayersChoice choice, IPainter painter, IPanels panels, IGameRecords records, Clock clock, Choices choices)
        {
            this.choice = choice;
            this.clock = clock;
            plaques = new PlaqueRow(painter, records, choices);
            marks = new ScreenMarks(choice, painter, clock);
            news = new ScreenNews(clock);
            line = new ScreenHelpLine(news, painter, panels);
        }

        private bool IsSeen => battle != null && (battle.Phase == Phase.Arriving || battle.Phase == Phase.Fighting);

        public void Begin(Battle battle, ICourse course, Party party)
        {
            choice.Begin(battle, course, party);
            this.battle = battle;
            battle.TellBars();
            battle.News.Clear();
            news.Drop();
            plaques.Begin(choice.Party);
        }

        public bool Press(string key) => choice.Press(key);

        public void Frame(bool isPointers)
        {
            choice.Frame(isPointers);
            if (IsSeen)
            {
                plaques.Frame(clock.Seconds);
                news.Frame(battle.News, !string.IsNullOrEmpty(choice.Help));
            }
        }

        public void Paint(List<Cutout> to)
        {
            if (IsSeen)
            {
                marks.PaintReason(to);
                plaques.Paint(to, choice);
                marks.Paint(to, battle.AimedAt);
                choice.Paint(to);
                line.Paint(to, choice.Help);
            }
            else if (battle?.Phase == Phase.Closing)
            {
                line.PaintRest(to);
            }
        }
    }
}

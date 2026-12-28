using System;
using System.Collections.Generic;
using System.Linq;
using Overdue.Files;
using Overdue.Painting;
using Overdue.Parties;
using Overdue.Showing;
using Overdue.Stories;
using Overdue.Timing;

namespace Overdue.Battles
{
    /// <summary>
    /// The pages behind a battle that was won: what each of the party gains, and what the beaten have left. What they
    /// tell is kept from when they were opened, as the party gets it meanwhile.
    /// </summary>
    public sealed class BattleResults : IBattleResults
    {
        private const string NEXT_PAGE = "MOUSE1";

        private const string LEVEL_SOUND = "player/level_up.wav";

        private readonly IGameTexts texts;
        private readonly IMembers members;
        private readonly IMachine machine;
        private readonly Clock clock;
        private readonly ResultBooty booty;
        private readonly ResultPainter painter;

        private IReadOnlyList<ResultMember> told = Array.Empty<ResultMember>();
        private IReadOnlyList<ResultPage> pages = Array.Empty<ResultPage>();

        // The number of the page that is up.
        private int page;
        private Action then;

        // By the time that really passes.
        private double openedAt;
        private double turnedAt;

        /// <param name="members">For the levels.</param>
        /// <param name="machine">For the sound of a new level.</param>
        public BattleResults(IPainter painter, IGameTexts texts, IMembers members, IMachine machine, Clock clock)
        {
            this.texts = texts;
            this.members = members;
            this.machine = machine;
            this.clock = clock;
            booty = new ResultBooty(texts);
            this.painter = new ResultPainter(painter, texts);
        }

        public bool IsOpen { get; private set; }

        public void Open(Battle battle, Party party, Action then)
        {
            told = Enumerable.Range(0, Party.MOST).Select(party.At).Where(one => one != null)
                .Select(one => Tell(one, battle.Booty.Experience)).ToArray();
            var first = new ResultPage(texts.Text("ExperienceEarned"), told.Select(one => one.Line).ToArray());
            pages = booty.PagesOf(battle.Booty).Prepend(first).ToArray();
            painter.Open();
            page = 0;
            this.then = then;
            openedAt = turnedAt = clock.RealNow;
            IsOpen = true;
        }

        public void Close() => IsOpen = false;

        public bool Press(string key)
        {
            if (!IsOpen || key != NEXT_PAGE)
            {
                return false;
            }

            page++;
            turnedAt = clock.RealNow;
            if (page == pages.Count)
            {
                IsOpen = false;
                then();
            }

            return true;
        }

        public void Paint(List<Cutout> to)
        {
            if (IsOpen)
            {
                painter.Paint(to, told, pages[page], clock.RealNow - openedAt, clock.RealNow - turnedAt);
            }
        }

        // He hears of a new level now, so nobody has to tell him later.
        private ResultMember Tell(Member member, int gain)
        {
            var one = new ResultMember(member, gain, members, texts);
            if (one.Rises)
            {
                machine.Play(SoundCue.Everywhere(LEVEL_SOUND));
                member.ToldLevel = Math.Max(member.ToldLevel, one.NewLevel);
            }

            return one;
        }
    }
}

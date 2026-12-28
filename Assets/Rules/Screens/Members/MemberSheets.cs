using System.Collections.Generic;
using System.Numerics;
using Overdue.Files;
using Overdue.Mystech;
using Overdue.Painting;
using Overdue.Parties;
using Overdue.Showing;
using Overdue.Stories;
using Overdue.Timing;

namespace Overdue.Screens
{
    /// <summary>What the party's page shows of its members in bars and figures.</summary>
    public sealed class MemberSheets : IMemberSheets
    {
        private readonly ShownMember shown;
        private readonly ShieldRow shields;
        private readonly FigureSheet figures;
        private readonly SkillSheet skills;
        private readonly PartySheet party;
        private readonly MemberGauges gauges;

        public MemberSheets(
            IPainter painter, IPanels panels, IGameTexts texts, IMembers members, IThings things, IGameRecords records,
            IDevices devices, ISpells spells, Clock clock)
        {
            var pen = new SheetPen(painter, panels);
            var bars = new MemberBars(panels, texts);
            var gear = new WornGear(records, things);
            var reader = new RowNumbersReader(members, things, devices, spells, gear);
            shown = new ShownMember(gear, clock);
            shields = new ShieldRow(shown, bars, texts);
            figures = new FigureSheet(shown, reader, members, bars, pen, panels, texts);
            skills = new SkillSheet(shown, new SkillChart(panels, records, pen), pen, panels, texts);
            party = new PartySheet(bars, pen, panels, texts);
            gauges = new MemberGauges(bars, panels);
        }

        public NumberSlider Shields => shields.Slider;

        public void Show(Story story, Member member)
        {
            shown.Show(story, member);
            shields.Update();
        }

        public void Compare(Member changed, Slot slot)
        {
            shown.Compare(changed, slot);
            shields.Update();
        }

        public void Frame() => shields.Update();

        public void PaintFigures(List<Cutout> to) => figures.Paint(to);

        public void PaintSkills(List<Cutout> to) => skills.Paint(to);

        public void PaintParty(List<Cutout> to, Story story) => party.Paint(to, story);

        public void PaintGauges(List<Cutout> to, Vector2 from, Member member) => gauges.Paint(to, from, member);
    }
}

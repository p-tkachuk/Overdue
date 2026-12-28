using System.Linq;
using System.Numerics;
using Overdue.Painting;
using Overdue.Parties;
using Overdue.Screens;
using Overdue.Stories;
using Overdue.Timing;

namespace Overdue.Tests
{
    /// <summary>
    /// The sheets of members with everything around them made up. Ada wears a weapon, a device, a shield cell and a
    /// ring, and the player knows all figures. The game's own time stands still.
    /// </summary>
    internal sealed class SheetStage
    {
        public const string BATTLE = "whack_has_taught_you_well", MAGIC = "mystech_active";

        public const string GREEN = "(0 48 0, 0 160 0, 0 255 0)", RED = "(48 0 0, 160 0 0, 255 0 0)";
        public const string DARK_GREEN = "(0 32 0, 0 64 0, 0 160 0)", GREY = "(160 160 160)";

        /// <summary>The figures of a bar, or one of six words in their place.</summary>
        public const string GRADES = "Both Grade0/Grade1/Grade2/Grade3/Grade4/Grade5";

        private const float SECOND = 1f;

        public SheetStage()
        {
            Things.Add("club", ("slot", "Weapon"), ("weapon_rating", "3"));
            Things.Add("spear", ("slot", "Weapon"), ("weapon_rating", "6"));
            Things.Add("wonder", ("slot", "Weapon"), ("weapon_rating", "7"));
            Things.Add("box", ("slot", "Mystech"), ("power", "45"), ("harmony", "99"), ("affinity", "5"));
            Things.Add("crate", ("slot", "Mystech"), ("power", "60"), ("harmony", "98"), ("affinity", "0"));
            Things.Add("cell", ("slot", "Shield"), ("all", "2"));
            Things.Add("barrel", ("slot", "Shield"), ("all", "9"));
            Things.Add("ring", ("slot", "Aux"), ("all", "1"));
            Things.Add("band", ("slot", "Aux"), ("all", "-6"));
            foreach (string variable in new[] { BATTLE, MAGIC })
            {
                Story.Variables.Set(variable, 1.0);
            }

            Sheets = new MemberSheets(
                Painter, Painter, new SheetTexts(), new SheetMembers(), Things, Things, Things, Things, Clock);
        }

        public SheetPainter Painter { get; } = new SheetPainter();

        public SheetThings Things { get; } = new SheetThings();

        public Clock Clock { get; } = new Clock();

        public Story Story { get; } = new Story();

        public IMemberSheets Sheets { get; }

        public NumberSlider Slider => Sheets.Shields;

        /// <summary>What the slider's bar looks like.</summary>
        public string Shields => SheetPainter.Say(Slider.Bar);

        /// <summary>The box of the figures, a line for each thing in it.</summary>
        public string[] Figures => Painter.Read(Sheets.PaintFigures);

        public string[] Skills => Painter.Read(Sheets.PaintSkills);

        /// <summary>What lies over the bar with NRG.</summary>
        public string[] OverNrg => Figures.Where(line => line.StartsWith("bar 455,204: ")).Skip(1).ToArray();

        /// <summary>Ada with these things on, in this order. Without a cell she has neither NRG nor shields.</summary>
        public static Member Ada(params string[] worn)
        {
            bool hasCell = worn.Contains("cell") || worn.Contains("barrel");
            var member = new Member("Ada")
            {
                Level = 4,
                Experience = 1870,
                Attributes = new Attributes(10f, 21f, 42f),
                BodyBonus = 3,
                MindBonus = 1,
                Health = 60.5f,
                MostHealth = 80f,
                Nrg = hasCell ? 35.7f : 0f,
                MostNrg = hasCell ? 80f : 0f,
                NrgAtOnce = hasCell ? 20 : 0,
                Shields = hasCell ? 30 : 0,
                MostShields = hasCell ? 60 : 0,
            };
            foreach (string name in worn)
            {
                member.Worn.Add(new Thing(name));
            }

            return member;
        }

        /// <summary>Ada with one thing of each kind.</summary>
        public static Member FullAda() => Ada("ring", "club", "cell", "box");

        /// <summary>Somebody with battle skills that cost so much, in this order.</summary>
        public Member Skilled(string name, params int[] costs)
        {
            var member = new Member(name);
            foreach (int cost in costs)
            {
                Things.Add("Trick " + cost, ("bouge_cost", cost.ToString()));
                member.Skills.Add("Trick " + cost);
            }

            return member;
        }

        /// <summary>Shows a member, and lets the bars fill up.</summary>
        public SheetStage Show(Member member)
        {
            Sheets.Show(Story, member);
            return Pass(SECOND);
        }

        /// <summary>Another member is compared from now on.</summary>
        public SheetStage Compare(Member changed, Slot slot)
        {
            Sheets.Compare(changed, slot);
            return this;
        }

        public SheetStage Pass(float seconds)
        {
            Clock.Advance(seconds, true, true);
            Sheets.Frame();
            return this;
        }

        /// <summary>The one row of the figures with this title, without its place.</summary>
        public string Row(string title)
        {
            string line = Figures.Single(one => one.Contains($", {title} ("));
            return line.Substring(line.IndexOf(": ") + 2);
        }

        public string[] Party() => Painter.Read(to => Sheets.PaintParty(to, Story));

        public string[] Gauges(Member member) =>
            Painter.Read(to => Sheets.PaintGauges(to, new Vector2(146f, 383f), member));
    }
}

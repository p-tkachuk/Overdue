using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Overdue.Battles;
using Overdue.Files;
using Overdue.Levels;
using Overdue.Parties;
using Overdue.Pictures;
using Overdue.Showing;
using Overdue.Stories;
using Overdue.Timing;

namespace Overdue.Tests
{
    /// <summary>
    /// A made-up battle that is won. Vex leads the party, Oda and Tam have joined before and after him, with 1500, 900
    /// and 2950 of experience. Each level takes 1000. A text is its name and what stands in it.
    /// </summary>
    internal sealed class ResultStage : IGameTexts, IMembers, IMachine
    {
        public const string CLICK = "MOUSE1";

        private const int STEP = 1000;

        private readonly Clock clock = new Clock();
        private readonly Battle battle = new Battle("cellar1", new Level(null), null);

        public ResultStage(int members = 3)
        {
            Results = new BattleResults(Painter, this, this, this, clock);
            string[] names = members == 1 ? new[] { "Vex" } : new[] { "Oda", "Vex", "Tam" };
            foreach (string name in names)
            {
                int experience = name == "Oda" ? 900 : name == "Vex" ? 1500 : 2950;
                int level = LevelAt(experience);
                Party.Members.Add(new Member(name) { Experience = experience, Level = level, ToldLevel = level });
            }

            Party.Leader = Party.Find("Vex");
        }

        public BattleResults Results { get; }

        public MarkPainter Painter { get; } = new MarkPainter();

        public Party Party { get; } = new Party();

        /// <summary>The sounds that were asked for.</summary>
        public List<SoundCue> Heard { get; } = new List<SoundCue>();

        /// <summary>The names of the texts that were asked for.</summary>
        public HashSet<string> Asked { get; } = new HashSet<string>();

        /// <summary>How often the pages have said that all was seen.</summary>
        public int Ends { get; private set; }

        public IReadOnlyList<string> Differing => throw new NotSupportedException();

        /// <summary>What one of the beaten leaves: money, and things such as "Rope" or "3 Rope".</summary>
        public void Drop(int money, params string[] things) => battle.Booty.Drops.Add(new Drop(
            money,
            things.Select(one => one.Split(' ', 2))
                .Select(one => one.Length == 1
                    ? new DroppedThings(one[0]) : new DroppedThings(one[1], int.Parse(one[0])))
                .ToArray()));

        public void Open(int experience = 100)
        {
            battle.Booty.Experience = experience;
            Results.Open(battle, Party, () => Ends++);
        }

        public void Open(Action then) => Results.Open(battle, Party, then);

        /// <summary>Only the real time goes on.</summary>
        public void Wait(float seconds) => clock.Advance(seconds, true, true);

        /// <summary>All that is painted.</summary>
        public string[] Paint() => Painter.Read(Results.Paint);

        /// <summary>
        /// The texts on the panel, each once, without their places. The time is up at which all of it is there.
        /// </summary>
        public string Page()
        {
            Wait(1f);
            return string.Join("; ", Paint()
                .Where(one => one.StartsWith("_battle ") && (one.Contains("\" 179,") || one.Contains("\" 187,")))
                .Select(one => one.Split('"')[1])
                .Distinct());
        }

        public string Text(string name, params object[] values)
        {
            Asked.Add(name);
            return values.Length == 0 ? name : $"{name} {string.Join(" ", values)}";
        }

        public bool HasText(string name) => true;

        public int ExperienceAt(float level) => (int)((level - 1f) * STEP);

        public int LevelAt(int experience) => experience / STEP + 1;

        public void Play(SoundCue cue) => Heard.Add(cue);

        public byte[] Table(string name) => throw new NotSupportedException();

        public Member Meet(Party party, string name) => throw new NotSupportedException();

        public bool Join(Party party, string name) => throw new NotSupportedException();

        public void Leave(Party party, string name) => throw new NotSupportedException();

        public bool Lead(Party party, string name) => throw new NotSupportedException();

        public void LeadNext(Party party) => throw new NotSupportedException();

        public Attributes AttributesAt(string name, int level) => throw new NotSupportedException();

        public void SetLevel(Member member, int level) => throw new NotSupportedException();

        public void RaiseAll(Party party, float level) => throw new NotSupportedException();

        public void Gain(Member member, int experience) => throw new NotSupportedException();

        public void WorkOut(Member member) => throw new NotSupportedException();

        public void Limit(Party party) => throw new NotSupportedException();

        public BattleFigures Figures(
            Attributes attributes, int bodyBonus, int mindBonus, IEnumerable<Effect> effects) =>
            throw new NotSupportedException();

        public bool Learn(Party party, string skill) => throw new NotSupportedException();

        public void Forget(Party party, string skill) => throw new NotSupportedException();

        public void Hush(Entity source) => throw new NotSupportedException();

        public void MovePointer(Vector2 place) => throw new NotSupportedException();

        public void Photograph(int width, int height, Action<Picture> taken) => throw new NotSupportedException();

        public void Quit() => throw new NotSupportedException();
    }
}

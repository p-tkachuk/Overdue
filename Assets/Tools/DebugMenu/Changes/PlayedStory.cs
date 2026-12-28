using System;
using Overdue.Asking;
using Overdue.Files;
using Overdue.Mystech;
using Overdue.Parties;
using Overdue.Play;
using Overdue.Stories;

namespace Overdue.Tools.DebugMenu
{
    /// <summary>
    /// The story that the menu changes, and the ways to change it. They go through the rules of the game's parts, so the
    /// game can always go on with it. Each change says why it was not made, or gives null.
    /// </summary>
    internal sealed class PlayedStory
    {
        /// <summary>Why something cannot change while somebody fights.</summary>
        public const string NOT_IN_A_BATTLE = "Not in a battle.";

        /// <param name="isInBattle">Whether a battle goes on under the menu.</param>
        /// <param name="isWalking">Whether nothing but walking does: no conversation, no scene and no battle.</param>
        public PlayedStory(Parts parts, Story story, bool isInBattle, bool isWalking)
        {
            Story = story;
            IsInBattle = isInBattle;
            IsWalking = isWalking;
            Records = parts.Party.Records;
            Members = parts.Party.Members;
            Things = parts.Party.Things;
            Devices = parts.Magic.Devices;
            Bugs = parts.Magic.Bugs;
            Spells = parts.Spells;
            Texts = parts.Texts;
            Commands = parts.DialogCommands;

            People = new PeopleChanges(this);
            Figures = new FigureChanges(this);
            Gear = new GearChanges(this);
            Skills = new SkillChanges(this);
            Goods = new GoodsChanges(this);
            Bench = new DeviceChanges(this);
            Box = new BugChanges(this);
        }

        public Story Story { get; }

        public Party Party => Story.Party;

        public bool IsInBattle { get; }

        public bool IsWalking { get; }

        public IGameRecords Records { get; }

        public IMembers Members { get; }

        public IThings Things { get; }

        public IDevices Devices { get; }

        public IBugs Bugs { get; }

        public ISpells Spells { get; }

        public IGameTexts Texts { get; }

        /// <summary>What a dialog can call.</summary>
        public ICommands Commands { get; }

        public PeopleChanges People { get; }

        public FigureChanges Figures { get; }

        public GearChanges Gear { get; }

        public SkillChanges Skills { get; }

        public GoodsChanges Goods { get; }

        public DeviceChanges Bench { get; }

        public BugChanges Box { get; }

        /// <summary>What a thing is for, and of a device what is inside it.</summary>
        public string Describe(Thing thing) => Devices.Look(thing) != null
            ? Bench.Describe(thing) : GoodsChanges.Describe(Records.Find(thing.Name));

        /// <summary>Whether two names mean the same: case does not count.</summary>
        public static bool IsSame(string one, string other) =>
            string.Equals(one, other, StringComparison.OrdinalIgnoreCase);

        /// <summary>The number, but not below the least and not above the most.</summary>
        public static int Between(long number, int least, int most) => (int)Math.Max(least, Math.Min(most, number));
    }
}

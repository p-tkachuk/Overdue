using System;
using System.Collections.Generic;
using System.Linq;

namespace Overdue.Battles
{
    /// <summary>The commands: which are there, which are dim, and which cannot be given at all.</summary>
    internal sealed class ChoiceCommands
    {
        /// <summary>From the left, also by their numbers.</summary>
        public static readonly IReadOnlyList<ChoiceCommand> ALL = new[]
        {
            new ChoiceCommand(Deed.Attack, "beat", "SelectBeatAttack"),
            new ChoiceCommand(Deed.Move, "move", "SelectMovement"),
            new ChoiceCommand(Deed.Item, "item", "SelectUseItem"),
            new ChoiceCommand(Deed.Mystech, "mystech", "SelectMystech"),
            new ChoiceCommand(Deed.Skill, "skill", "SelectSkill"),
            new ChoiceCommand(Deed.Use, "action", "SelectAction"),
        };

        private const string USE = "event_use";

        // With one of these on him nobody does what the player says.
        private static readonly IReadOnlyList<string> WITHOUT_WILL = new[] { "nuts", "psyslave" };

        private readonly ChoiceState state;
        private readonly ChoiceGear gear;
        private readonly ChoicePlaces places;
        private readonly ChoiceSkills skills;
        private readonly ChoiceBouge bouge;

        public ChoiceCommands(
            ChoiceState state, ChoiceGear gear, ChoicePlaces places, ChoiceSkills skills, ChoiceBouge bouge)
        {
            this.state = state;
            this.gear = gear;
            this.places = places;
            this.skills = skills;
            this.bouge = bouge;
        }

        /// <summary>Whether somebody has any at all. Their numbers can be given to him all the same.</summary>
        public static bool AreFor(Fighter one) =>
            !one.IsDead && !one.Effects.Any(effect => WITHOUT_WILL.Contains(effect.Name));

        public bool IsThere(Deed deed, Fighter one) => deed switch
        {
            Deed.Attack => IsAllowed("beat_allowed"),
            Deed.Mystech => IsAllowed("mystech_allowed") && gear.DeviceOf(one) != null,
            Deed.Use => state.Battle.Spots.Any(CanBeUsed),
            _ => true,
        };

        public bool IsDim(Deed deed, Fighter one) => state.Battle.Barred.Contains(deed) || deed switch
        {
            Deed.Item => !gear.HasAnyEffect(state.Carried),
            Deed.Skill => !skills.HasOneFor(one, bouge.WholeOf(one)),
            _ => Fails(deed, one),
        };

        /// <summary>Whether it cannot be given, not even by its number.</summary>
        public bool Fails(Deed deed, Fighter one) => deed switch
        {
            Deed.Move => places.For(one).Count == 0,
            Deed.Skill => !skills.HasOneFor(one, one.Member.Bouge),
            Deed.Use => !CanBeUsed(one.Spot),
            _ => false,
        };

        private static bool CanBeUsed(Spot spot) => spot?.Block.Words.ContainsKey(USE) == true;

        private bool IsAllowed(string word) =>
            !state.Battle.Layout.Arena.Word(word).StartsWith("0", StringComparison.Ordinal);
    }

    /// <summary>One of the commands.</summary>
    internal sealed class ChoiceCommand
    {
        /// <param name="picture">What stands for it in the names of its pictures.</param>
        /// <param name="words">The text that says what it is.</param>
        public ChoiceCommand(Deed deed, string picture, string words)
        {
            Deed = deed;
            Picture = picture;
            Words = words;
        }

        public Deed Deed { get; }

        public string Picture { get; }

        public string Words { get; }
    }
}

using System.Collections.Generic;
using System.Linq;
using Overdue.Parties;

namespace Overdue.Battles
{
    /// <summary>What the record of a thing or a skill says of using it: to whom, how far, and to what end.</summary>
    internal sealed class ChoiceUses
    {
        private const string TARGET = "use_target";

        private static readonly IReadOnlyList<string> KIND = new[]
        {
            "add_hp", "add_nrg", "resurrect", "haste", "fatimascreen", "myssphere", "stealth", "firefury",
        };

        private static readonly IReadOnlyList<string> WIDE = new[] { "radial", "party" };

        private static readonly IReadOnlyList<string> OPENING = new[] { "see_hp" };

        private readonly IThings things;
        private readonly IFighterEffects effects;

        public ChoiceUses(IThings things, IFighterEffects effects)
        {
            this.things = things;
            this.effects = effects;
        }

        /// <summary>Whether it is for the enemies.</summary>
        public static bool IsForEnemies(GameRecord record) => record.Is(TARGET, "monster");

        /// <summary>Whether somebody can use it on somebody, and it would do something for that one now.</summary>
        public bool IsFor(GameRecord record, Fighter user, Fighter target) =>
            IsAllowed(record, user, target) && effects.IsOfUse(target, record);

        /// <summary>Whether it does good.</summary>
        public bool IsKind(GameRecord record) => HasAny(record, KIND);

        /// <summary>Whether it reaches others than the one it is aimed at.</summary>
        public bool HasArea(GameRecord record) => HasAny(record, WIDE);

        /// <summary>Whether somebody is laid open in a turn, so that the player only looks at him.</summary>
        /// <param name="turn">Null for none.</param>
        public bool LaysOpen(Turn turn) => turn?.Deed == Deed.Skill && HasAny(turn.Record, OPENING);

        private static bool IsAllowed(GameRecord record, Fighter user, Fighter target) =>
            target.Side == Side.Enemy
                ? IsForEnemies(record)
                : record.Is(TARGET, "party") || (record.Is(TARGET, "self") && target == user);

        private bool HasAny(GameRecord record, IReadOnlyList<string> names) =>
            things.Effects(record.Text("effect")).Any(effect => names.Contains(effect.Name));
    }
}

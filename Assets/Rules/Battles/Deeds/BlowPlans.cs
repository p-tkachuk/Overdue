using System;
using System.Collections.Generic;
using System.Linq;
using Overdue.Parties;

namespace Overdue.Battles
{
    /// <summary>Says what a blow carries and which script shows it, by the records of the game's data.</summary>
    internal sealed class BlowPlans
    {
        private const string PLAIN_BEAT = "_atak0_", PLAIN_SHOT = "_atak1_", NO_WEAPON = "none", MISSED = "_miss";

        // Keys of the record of a blow.
        private const string BEAT = "beatscript", SHOT = "rangescript", USES_VIEW = "usecamera";
        private const string BEAT_EFFECTS = "beateffect", SHOT_EFFECTS = "rangeeffect";

        // Keys of a skill's record, and of a weapon's.
        private const string RANGE = "attack_range", FROM_BESIDE = "melee", TAKES_WEAPON = "merge_with_weapon";
        private const string CHANCE_FACTOR = "tohit_multiplier", DAMAGE_FACTOR = "dmg_multiplier";
        private const string WEAPON_BEATS = "damage", WEAPON_SHOOTS = "range_damage";

        private readonly IThings things;
        private readonly DeedWeapons weapons;
        private readonly BlowScripts scripts;

        public BlowPlans(IThings things, DeedWeapons weapons, BlowScripts scripts)
        {
            this.things = things;
            this.weapons = weapons;
            this.scripts = scripts;
        }

        /// <summary>What somebody does with his weapon, or with what he has instead.</summary>
        /// <param name="isBeat">Whether he strikes from beside. Else he shoots from afar.</param>
        public BlowPlan Plain(Fighter by, Spot spot, bool isBeat)
        {
            string way = isBeat ? PLAIN_BEAT : PLAIN_SHOT;
            string script = DeedClass.Script(by, DeedClass.Of(by) + way + (weapons.Of(by)?.Name ?? NO_WEAPON));
            return new BlowPlan(by, spot, new Blow(Array.Empty<Effect>()))
            {
                Script = script,
                ScriptOfMiss = script + MISSED,
                HasView = DeedClass.IsCharacter(by),
            };
        }

        /// <summary>A blow that has a record of its own.</summary>
        /// <param name="isBeat">As for a plain one.</param>
        public BlowPlan Special(Fighter by, Spot spot, bool isBeat, GameRecord record)
        {
            string script = scripts.Of(by, record.Text(isBeat ? BEAT : SHOT));
            return new BlowPlan(by, spot, new Blow(things.Effects(record.Text(isBeat ? BEAT_EFFECTS : SHOT_EFFECTS))))
            {
                Script = script,
                ScriptOfMiss = script + MISSED,
                HasView = DeedClass.IsCharacter(by) || record.Number(USES_VIEW) != 0f,
            };
        }

        /// <summary>A battle skill that strikes. A miss is not shown in another way.</summary>
        public BlowPlan Skill(Turn turn)
        {
            GameRecord skill = turn.Record;
            var blow = new Blow(
                CarriedBy(turn.Who, skill), skill.Number(CHANCE_FACTOR, 1f), skill.Number(DAMAGE_FACTOR, 1f));
            string script = DeedSkill.ScriptAt(turn.At, skill);
            return new BlowPlan(turn.Who, turn.At.Spot, blow)
            {
                Script = script, ScriptOfMiss = script, HasView = true, Target = turn.At.Body,
            };
        }

        // Some take with them what the weapon does.
        private IReadOnlyList<Effect> CarriedBy(Fighter who, GameRecord skill)
        {
            IReadOnlyList<Effect> own = things.Effects(skill.Text(DeedSkill.EFFECT));
            GameRecord weapon = skill.Number(TAKES_WEAPON) != 0f ? weapons.Of(who) : null;
            return weapon == null
                ? own
                : own.Concat(things.Effects(
                    weapon.Text(skill.Is(RANGE, FROM_BESIDE) ? WEAPON_BEATS : WEAPON_SHOOTS))).ToArray();
        }
    }
}

using System;
using System.Collections.Generic;
using System.Linq;
using Overdue.Parties;
using Overdue.Stories;

namespace Overdue.Battles
{
    /// <summary>
    /// Carries out the use of things that the party carries. They work at once. One script shows how somebody uses it,
    /// and a second one what it does to the other.
    /// </summary>
    internal sealed class ItemDeeds
    {
        private const string USE_SCRIPT = "battle/items/item_use";

        // Keys of the record of a thing.
        private const string EFFECT = "effect", SCRIPT = "use_script";

        // Names of effects.
        private const string REVIVES = "resurrect", HARM = "hp", HEALTH = "add_hp", NRG = "add_nrg";

        // One of the party comes back to life by scripts of his own.
        private const string RISES_ALONE = "Democratus", HIS_SCRIPT = "_democratus";

        private readonly Party party;
        private readonly Battle battle;
        private readonly IThings things;
        private readonly IFighterEffects effects;
        private readonly IStage stage;
        private readonly IBattleView view;
        private readonly RunningDeeds deeds;
        private readonly DeedNumbers numbers;
        private readonly DeedScripts scripts;
        private readonly ShotEntries entries;
        private readonly DeedEnd end;

        public ItemDeeds(
            Party party, Battle battle, IThings things, IFighterEffects effects, IStage stage, IBattleView view,
            RunningDeeds deeds, DeedNumbers numbers, DeedScripts scripts, ShotEntries entries, DeedEnd end)
        {
            this.party = party;
            this.battle = battle;
            this.things = things;
            this.effects = effects;
            this.stage = stage;
            this.view = view;
            this.deeds = deeds;
            this.numbers = numbers;
            this.scripts = scripts;
            this.entries = entries;
            this.end = end;
        }

        /// <param name="at">Dead or alive, and he himself too.</param>
        public void Use(RunningDeed deed, Fighter who, Fighter at, GameRecord item)
        {
            if (things.Take(party, item.Name) == 0)
            {
                deeds.End(deed);
                return;
            }

            deeds.Occupy(deed, new[] { who, at });
            IReadOnlyList<Effect> all = things.Effects(item.Text(EFFECT));
            bool revives = all.Any(one => one.Name == REVIVES);
            bool wasDead = at.IsDead;
            Effect shown = effects.Put(at, all, lasts: true)
                .FirstOrDefault(one => one.Name == HEALTH || one.Name == NRG || one.Name == HARM);
            if (wasDead && revives)
            {
                Raise(at);
            }

            string script = item.Text(SCRIPT) + (revives && RisesAlone(at) ? HIS_SCRIPT : string.Empty);
            scripts.Play(
                deed, USE_SCRIPT, hasView: true, (who.Body, at.Body), () => ShowOn(deed, at, script, shown));
        }

        private static bool RisesAlone(Fighter who) =>
            string.Equals(who.Record.Name, RISES_ALONE, StringComparison.OrdinalIgnoreCase);

        // The battle takes note of him again, and he waits as long for his turn as anybody who comes to it.
        private void Raise(Fighter who)
        {
            who.Gauge = 0f;
            who.SecondsDead = 0f;
            who.HasFallen = false;
            stage.Raise(who);
        }

        /// <param name="shown">Has no name when nothing is to rise.</param>
        private void ShowOn(RunningDeed deed, Fighter at, string script, Effect shown)
        {
            if (at.Spot != null)
            {
                view.LookAt(at.Spot);
            }

            scripts.Play(deed, script, hasView: false, (at.Body, at.Body), () => Close(deed, at, shown));
        }

        private void Close(RunningDeed deed, Fighter at, Effect shown)
        {
            var number = (int)shown.Amount;
            if (number != 0)
            {
                RisingKind kind = shown.Name == HARM ? RisingKind.Harm : RisingKind.Help;
                battle.Rising.Add(new Rising(at, numbers.Harm(at, number), kind));
            }

            entries.Tell(deed, at.Spot);
            end.Close(deed);
        }
    }
}

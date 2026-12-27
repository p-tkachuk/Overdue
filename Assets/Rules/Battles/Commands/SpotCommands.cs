using System;
using System.Collections.Generic;
using System.Globalization;
using Overdue.Asking;
using Overdue.Parties;

namespace Overdue.Battles
{
    /// <summary>The commands for those who are in a battle, most of whom are named by the spot they are on.</summary>
    internal sealed class SpotCommands
    {
        // The two effects that count for the number that rises.
        private const string HARM = "hp";
        private const string HEALING = "add_hp";

        // What a word begins with that stands for nobody.
        private const string NOBODY = "null";

        private readonly IThings things;
        private readonly IFighterEffects effects;
        private readonly IBattleView view;

        public SpotCommands(IThings things, IFighterEffects effects, IBattleView view)
        {
            this.things = things;
            this.effects = effects;
            this.view = view;
        }

        public void AddTo(AddBattleCommand add)
        {
            add("battle_affectnodeoccupant", Affect);
            add("battle_unaffectnodeoccupant", TakeOff);
            add("battle_swapoccupants", Exchange);
            add("battle_swapplayers", Swap);
            add("battle_removefrombattle", Remove);
            add("battle_resettimer", EmptyGauge);
            add("battle_focusonnode", LookAt);
        }

        private void Affect(ICall call, FoughtBattle battle)
        {
            Fighter who = WhoIsOn(call, battle);
            if (who == null)
            {
                return;
            }

            IReadOnlyList<Effect> all = things.Effects(call.Text(1));
            double harm = HarmOf(all);
            if (harm != 0.0)
            {
                string number = Math.Abs(harm).ToString("0", CultureInfo.InvariantCulture);
                battle.Record.Rising.Add(new Rising(who, number, harm < 0.0 ? RisingKind.Help : RisingKind.Harm));
            }

            effects.Put(who, all, false);
            battle.Record.TellBars();
        }

        // Below 0 when it is more healing than harm. A whole number is made of it behind every step.
        private static double HarmOf(IReadOnlyList<Effect> all)
        {
            double harm = 0.0;
            foreach (Effect effect in all)
            {
                if (effect.Name == HARM)
                {
                    harm = Math.Truncate(harm + effect.Amount);
                }
                else if (effect.Name == HEALING)
                {
                    harm = Math.Truncate(harm - effect.Amount);
                }
            }

            return harm;
        }

        private void TakeOff(ICall call, FoughtBattle battle)
        {
            Fighter who = WhoIsOn(call, battle);
            if (who != null)
            {
                effects.TakeOff(who, call.Text(1).ToLowerInvariant());
                battle.Record.TellBars();
            }
        }

        private static void Exchange(ICall call, FoughtBattle battle)
        {
            Spot one = battle.SpotOf(call, 0);
            Spot other = battle.SpotOf(call, 1);
            if (one != null && other != null && one != other)
            {
                battle.Course.Exchange(one, other);
            }
        }

        private static void Swap(ICall call, FoughtBattle battle)
        {
            string who = call.Text(0);
            string with = call.Text(1);
            if (who.Length > 0 && with.Length > 0)
            {
                battle.Course.Swap(who, with.StartsWith(NOBODY, StringComparison.OrdinalIgnoreCase) ? null : with);
            }
        }

        private static void Remove(ICall call, FoughtBattle battle)
        {
            Fighter who = battle.FighterOf(call, 0);
            if (who != null)
            {
                battle.Course.Remove(who);
            }
        }

        private static void EmptyGauge(ICall call, FoughtBattle battle)
        {
            Fighter who = battle.FighterOf(call, 0);
            if (who != null)
            {
                who.Gauge = 0f;
            }
        }

        private void LookAt(ICall call, FoughtBattle battle)
        {
            Spot spot = battle.SpotOf(call, 0);
            if (spot != null)
            {
                view.LookAt(spot);
            }
        }

        // By the first argument. Null for nobody, and when there is no such spot.
        private static Fighter WhoIsOn(ICall call, FoughtBattle battle)
        {
            Spot spot = battle.SpotOf(call, 0);
            return spot == null ? null : battle.Record.At(spot);
        }
    }
}

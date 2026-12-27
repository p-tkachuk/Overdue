using System;
using System.Collections.Generic;
using Overdue.Asking;

namespace Overdue.Battles
{
    /// <summary>The commands for the course of a battle, its time, and what the player can choose in it.</summary>
    internal sealed class CourseCommands
    {
        private static readonly IReadOnlyDictionary<string, Deed> DEEDS =
            new Dictionary<string, Deed>(StringComparer.OrdinalIgnoreCase)
            {
                ["beat"] = Deed.Attack,
                ["move"] = Deed.Move,
                ["item"] = Deed.Item,
                ["mystech"] = Deed.Mystech,
                ["skill"] = Deed.Skill,
                ["action"] = Deed.Use,
            };

        public void AddTo(AddBattleCommand add)
        {
            add("battle_endintro", (call, battle) => battle.Course.EndOpening());
            add("battle_endturn", (call, battle) => battle.Course.EndTurn());
            add("battle_endbattle", (call, battle) => battle.Course.End(Outcome.Ended));
            add("battle_stoptime", (call, battle) => battle.Record.Stops++);
            // A dialog may start the time when none has stopped it.
            add("battle_starttime", (call, battle) => battle.Record.Stops = Math.Max(battle.Record.Stops - 1, 0));
            add("battle_setnumbosses", (call, battle) => battle.Record.Bosses = call.Whole(0));
            add("updatebattlebars", (call, battle) => battle.Record.TellBars());
            add("battle_choice_disable", (call, battle) =>
            {
                if (TryGetDeed(call, battle, out Deed deed))
                {
                    battle.Record.Barred.Add(deed);
                }
            });
            add("battle_choice_enable", (call, battle) =>
            {
                if (TryGetDeed(call, battle, out Deed deed))
                {
                    battle.Record.Barred.Remove(deed);
                }
            });
        }

        private static bool TryGetDeed(ICall call, FoughtBattle battle, out Deed deed)
        {
            string word = call.Text(0);
            bool isThere = DEEDS.TryGetValue(word, out deed);
            if (!isThere)
            {
                battle.LogMissing(call, $"choice \"{word}\"");
            }

            return isThere;
        }
    }
}

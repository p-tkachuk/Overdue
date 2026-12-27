using System;
using System.Collections.Generic;
using System.Linq;
using Overdue.Asking;

namespace Overdue.Battles
{
    /// <summary>
    /// The commands that answer how a battle stands. Dialogs of the maps ask some of them too, so while no battle goes
    /// on, for which each of them gets null, they answer that there is nobody.
    /// </summary>
    internal sealed class BattleAnswers
    {
        // The answers for nobody, which are not the same everywhere.
        private const double NOBODY = 0.0;
        private const double NOBODY_ACTS = -1.0;
        private const double NO_HEALTH = -1.0;

        // The words of a monster in the level that can be the name a dialog asks for.
        private static readonly IReadOnlyList<string> NAMES = new[] { "targetname", "message", "sequence" };

        public void AddTo(AddBattleCommand add)
        {
            add("battle_getturnentuid", (call, battle) => call.Answer(0, WhoActs(battle)?.Number ?? NOBODY_ACTS));
            add("battle_getturncharname", (call, battle) =>
                call.Answer(0, WhoActs(battle)?.Record.Name ?? string.Empty));
            add("battle_getattachednodeuid", (call, battle) => call.Answer(1, OtherOf(call.Whole(0), battle)));
            add("battle_gethandlefromuid", (call, battle) => call.Answer(1, EntityOf(call.Whole(0), battle)));
            add("battle_getuidfromkey", (call, battle) =>
                call.Answer(2, BlockWith(call.Text(0), call.Text(1), battle)));
            add("battle_gethitpoints", (call, battle) => call.Answer(1, HealthOf(call.Text(0), battle)));
            add("battle_isnodeoccupied", AnswerWhetherTaken);
        }

        private static Fighter WhoActs(FoughtBattle battle) => battle?.Record.Turn?.Who;

        // For a spot who is on it, and for a fighter on which he is.
        private static double OtherOf(int number, FoughtBattle battle)
        {
            Spot spot = battle?.Record.SpotOf(number);
            return spot != null
                ? battle.Record.At(spot)?.Number ?? NOBODY
                : battle?.FighterOf(number)?.Spot?.Block.Number ?? NOBODY;
        }

        private static double EntityOf(int number, FoughtBattle battle) =>
            (battle?.Record.SpotOf(number)?.Entity ?? battle?.FighterOf(number)?.Body)?.Number ?? NOBODY;

        private static double BlockWith(string key, string value, FoughtBattle battle) =>
            battle?.Record.Layout.Blocks.FirstOrDefault(block => Has(block.Words, key, value))?.Number ?? NOBODY;

        // Of the first who has the name. One of the party never has it.
        private static double HealthOf(string name, FoughtBattle battle) =>
            battle?.Record.Fighters.FirstOrDefault(one => one.Side != Side.Party && IsCalled(one, name))
                ?.Member.Health ?? NO_HEALTH;

        private static bool IsCalled(Fighter one, string name)
        {
            IReadOnlyDictionary<string, string> words = one.Body?.Words;
            return words != null && NAMES.Any(key => Has(words, key, name));
        }

        private static bool Has(IReadOnlyDictionary<string, string> words, string key, string value) =>
            words.TryGetValue(key, out string found)
            && string.Equals(found, value, StringComparison.OrdinalIgnoreCase);

        // For a spot that there is not the variable stays as it is.
        private static void AnswerWhetherTaken(ICall call, FoughtBattle battle)
        {
            Spot spot = battle?.SpotOf(call, 0);
            if (spot != null)
            {
                call.Answer(1, battle.Record.At(spot) == null ? 0.0 : 1.0);
            }
        }
    }
}

using Overdue.Asking;
using Overdue.Parties;

namespace Overdue.Battles
{
    /// <summary>The command by which somebody in a battle has another one come, in the place of a deed.</summary>
    internal sealed class NewcomerCommand
    {
        private const int RECORD = 0, SPOT = 1, SCRIPT = 2, ANSWER = 3;

        // The answer when nobody has come.
        private const double NOBODY = -1.0;

        private readonly IGameRecords records;

        public NewcomerCommand(IGameRecords records)
        {
            this.records = records;
        }

        public void AddTo(AddBattleCommand add) => add("battle_spawnmonster", Bring);

        private void Bring(ICall call, FoughtBattle battle)
        {
            if (call.Count <= SPOT)
            {
                return;
            }

            Fighter newcomer = NewcomerOf(call, battle);
            call.Answer(ANSWER, newcomer?.Number ?? NOBODY);

            // Whoever wanted to bring him in has done nothing with his turn.
            if (newcomer == null && !battle.IsOver)
            {
                battle.Course.EndTurn();
            }
        }

        private Fighter NewcomerOf(ICall call, FoughtBattle battle)
        {
            string name = call.Text(RECORD);
            GameRecord record = records.Find(name);
            if (record == null)
            {
                battle.LogMissing(call, $"record \"{name}\"");
                return null;
            }

            string script = call.Text(SCRIPT);
            return battle.Course.Bring(record, call.Text(SPOT), script.Length > 0 ? script : null, null);
        }
    }
}

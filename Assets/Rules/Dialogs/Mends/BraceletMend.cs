using System.Collections.Generic;
using System.Linq;
using static Overdue.Dialogs.Written;

namespace Overdue.Dialogs
{
    /// <summary>
    /// Lets the party give a bracelet back to the one who lost it. The dialogs have that talk, but only for her as she
    /// is until the door is open behind which the bracelet lies. With this she has it also as she is afterwards, and
    /// then goes on with what she has to say there, as the story needs that.
    /// </summary>
    internal static class BraceletMend
    {
        private const string FILE = "rowdys";

        private const string BRACELET = "Valesta's Bracelet", CARRIED = "@gotbracelet";

        // It is 1 from when the door is open until she has asked after her friend.
        private const string HAS_NOT_ASKED = "met_deanamo_v";

        // The entries by their bank and their numbers in it: her talk afterwards, whether to give it back, and what
        // she gives for it. The last is ours: where one goes on who keeps it.
        private const int BANK = 5;
        private const int HER_TALK = 601, WHETHER = 470, HER_THANKS = 474, KEEPS_IT = 471;

        // And as the files write them: where she asks after her friend, and her talk before the door is open.
        private const string ASKS = "5:0420", GIVE_BACK = "5:0470", TALK_BEFORE = "5:0402", NOWHERE = "0:0";
        private const int TALK_BEFORE_NUMBER = 50402;

        /// <summary>Nothing changes if one of the entries is not as it is known.</summary>
        public static void Apply(MendedFile file)
        {
            if (!file.Is(FILE) || file.Has(BANK, KEEPS_IT))
            {
                return;
            }

            List<WindowChoice> answers = file.Window(BANK, WHETHER)?.Choices;
            int keeps = answers?.FindIndex(one => one.Entry == TALK_BEFORE_NUMBER) ?? -1;
            if (keeps < 0 || !Goes(file, HER_TALK, ASKS) || !Goes(file, HER_THANKS, NOWHERE))
            {
                return;
            }

            file.Change(BANK, HER_TALK, one => one.GoesTo(ASKS)
                ? new[]
                {
                    Line($"is_in_inventory \"{BRACELET}\" {CARRIED}"),
                    If(Is(CARRIED, Operator.More, 0), Goto(GIVE_BACK)), one,
                }
                : Just(one));
            file.Change(BANK, HER_THANKS, one => one.GoesTo(NOWHERE) ? new[] { AskIfSheHasNot(), one } : Just(one));
            file.Put(BANK, KEEPS_IT, AskIfSheHasNot(), Goto(TALK_BEFORE));
            answers[keeps] = new WindowChoice(answers[keeps].Text, file.Switch(BANK, KEEPS_IT).Number);
        }

        private static SwitchCommand AskIfSheHasNot() => If(Is(HAS_NOT_ASKED, Operator.Equal, 1), Goto(ASKS));

        private static bool Goes(MendedFile file, int number, string entry) =>
            file.Switch(BANK, number)?.AllCommands().Any(one => one.GoesTo(entry)) == true;
    }
}

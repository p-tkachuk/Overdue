using System.Collections.Generic;
using System.Linq;
using static Overdue.Dialogs.Written;

namespace Overdue.Dialogs
{
    /// <summary>
    /// Has the picture of a skill that has got better go from the lower degree to the higher one also when somebody had
    /// the higher one before the picture came up. And it comes up for the one of the party for whom there was only a box
    /// of text.
    /// </summary>
    internal static class SkillPanelMend
    {
        private const string DEGREE = "world_skill_level";
        private const string PICTURE = "3000:10";

        // The entry that shows the picture grow, by its bank and number; and what is asked of one who leads the party.
        private const int PICTURES = 3000, GROWS = 11;
        private const float LEADS = 3f;

        // An entry of ours, in the bank of the box.
        private const int BANK = 70, BOX = 335, OURS = 9335;

        public static void Apply(MendedFile file)
        {
            if (file.Is("global02"))
            {
                file.Change(PICTURES, GROWS, one => one.Says("playsound") ? new[] { Set(DEGREE, 1), one } : Just(one));
            }
            else if (file.Is("hephpoor") && file.Window(BANK, BOX) is WindowEntry box && box.Next == null
                && !file.Has(BANK, OURS))
            {
                // The picture is of whoever leads, and gives him the degree.
                file.Put(BANK, OURS, If(Is("func_charinparty[paco]", Operator.Equal, LEADS), Goto(PICTURE)));
                box.Next = $"{BANK}:{OURS}";
            }
        }
    }
}

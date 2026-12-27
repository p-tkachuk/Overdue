using Overdue.Dialogs;
using Overdue.Holding;
using Overdue.Levels;
using Overdue.Settings;

namespace Overdue.Skills
{
    /// <summary>
    /// Holds somebody while he takes something: he does nothing else, nobody is in his way, there is no pointer, and no
    /// menu opens.
    /// </summary>
    internal sealed class TakerHold
    {
        private const string POINTER = "forcecursormode";
        private const float NO_POINTER = 1f;
        private const string NO_MENUS = "anox_interface_active";

        private readonly Entity taker;
        private readonly Holds holds;
        private readonly ISettings settings;
        private readonly IDialogsRun dialogs;
        private readonly string pointerBefore;

        // Whether he led the party as it began. Only then the leader is held for it.
        private readonly bool isLeader;

        public TakerHold(Entity taker, bool isLeader, Holds holds, ISettings settings, IDialogsRun dialogs)
        {
            this.taker = taker;
            this.isLeader = isLeader;
            this.holds = holds;
            this.settings = settings;
            this.dialogs = dialogs;

            taker.Walk ??= new WalkState();
            taker.Walk.IsKept = true;
            if (isLeader)
            {
                holds.Take(Holder.Talk, Things.Leader);
            }

            taker.Walk.PassesOthers = true;
            pointerBefore = settings.Text(POINTER);
            settings.Set(POINTER, NO_POINTER);
            dialogs.Set(NO_MENUS, 1);
        }

        /// <summary>Others are in his way again.</summary>
        public void MeetOthers()
        {
            if (taker.Walk != null)
            {
                taker.Walk.PassesOthers = false;
            }
        }

        /// <summary>All is as before, and he goes by how he moves.</summary>
        public void LetGo()
        {
            MeetOthers();
            if (taker.Walk != null)
            {
                taker.Walk.IsKept = false;
            }

            if (isLeader)
            {
                holds.LetGo(Holder.Talk, Things.Leader);
            }

            taker.Animation.Clear();
            settings.Set(POINTER, pointerBefore);
            dialogs.Set(NO_MENUS, 0);
        }
    }
}

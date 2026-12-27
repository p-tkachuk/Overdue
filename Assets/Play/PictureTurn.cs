using System;
using Overdue.Holding;
using Overdue.Levels;
using Overdue.Settings;
using Overdue.Showing;

namespace Overdue.Play
{
    /// <summary>What is seen in a frame: the level, and over it windows and menus, all of it equally bright.</summary>
    internal sealed class PictureTurn
    {
        // How long Unity's side may work on a level in one frame, so that the picture of the wait still moves.
        private const float PREPARE_MILLISECONDS = 8f;

        // The player's setting for how bright the picture is.
        private const string BRIGHTNESS = "u_gl_gamma";

        private readonly Shown shown;
        private readonly ISettings settings;
        private readonly ILevelView level;
        private readonly IInterfaceView over;

        /// <param name="shown">What is to be seen. The parts write it; here only the brightness is added.</param>
        /// <param name="level">Null as long as nothing draws a level.</param>
        /// <param name="over">Null as long as nothing draws what lies over it.</param>
        public PictureTurn(Shown shown, ISettings settings, ILevelView level, IInterfaceView over)
        {
            this.shown = shown;
            this.settings = settings;
            this.level = level;
            this.over = over;
        }

        /// <summary>Makes the picture of a level ready, for a part of a frame. Asked again until it is.</summary>
        /// <returns>Whether it is.</returns>
        public bool Prepare(Level next) => level == null || level.Prepare(next, PREPARE_MILLISECONDS);

        /// <summary>
        /// Takes the view of who has it now. Who fills the picture or is not in it goes only for the leader's own.
        /// </summary>
        public void Choose(Holder holder, Views views, LeaderTurn leader)
        {
            bool isLeaders = holder == Holder.Walking;
            shown.Eye = views[holder];
            shown.Near = isLeaders ? leader.Near : Array.Empty<Entity>();
            shown.Unseen = isLeaders ? leader.Unseen : null;
        }

        /// <summary>Asked once in a frame, without a level too.</summary>
        /// <param name="share">How far the time is from the last tick to the next, from 0 to 1.</param>
        public void Show(float share)
        {
            shown.Gamma = Brightness();
            level?.Show(shown, share);
            over?.Show(shown);
        }

        /// <summary>
        /// Takes the pictures of the level that were asked for. To be asked behind <see cref="Show"/>. As long as nothing
        /// draws a level there are none.
        /// </summary>
        public void Develop(Machine machine)
        {
            while (machine.TryPhotograph(out Photograph wanted))
            {
                if (level != null)
                {
                    wanted.Taken(level.Photograph(wanted.Width, wanted.Height));
                }
            }
        }

        /// <summary>
        /// Asked as a level is left. What the parts have put over it goes; the windows see to their own.
        /// </summary>
        public void Leave()
        {
            shown.Patches.Clear();
            shown.Veil = default;
            shown.IsVeilAdded = false;
            shown.WaterSwell = 0f;
            level?.Drop();
        }

        // What the slider cannot be moved to is no brightness to play with, such as 0 for one that is no number.
        private float Brightness()
        {
            float chosen = settings.Number(BRIGHTNESS);
            bool isInRange = !settings.TryRange(BRIGHTNESS, out float lowest, out float highest)
                || (chosen >= lowest && chosen <= highest);
            return isInRange ? chosen : settings.Start(BRIGHTNESS);
        }
    }
}

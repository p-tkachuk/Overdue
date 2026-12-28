using Overdue.Holding;
using Overdue.Sounds;

namespace Overdue.Battles
{
    /// <summary>
    /// What the battles of a level have taken away from it: the player's things, and its music. One for the level, as
    /// some of it stays taken when a battle is over.
    /// </summary>
    internal sealed class TakenFromLevel
    {
        private readonly Holds holds;
        private readonly IMusic music;
        private bool isMusicPaused;

        public TakenFromLevel(Holds holds, IMusic music)
        {
            this.holds = holds;
            this.music = music;
        }

        /// <summary>Whether the level was left. Nothing that comes late may change anything then.</summary>
        public bool IsLevelLeft { get; private set; }

        public void Take(Things things) => holds.Take(Holder.Battle, things);

        public void LetGo(Things things) => holds.LetGo(Holder.Battle, things);

        public void PauseMusic()
        {
            isMusicPaused = true;
            music.Pause();
        }

        public void ResumeMusic()
        {
            isMusicPaused = false;
            music.Resume();
        }

        /// <summary>The level is left, and gets back what it does not have again already.</summary>
        public void LeaveLevel()
        {
            IsLevelLeft = true;
            if (isMusicPaused)
            {
                ResumeMusic();
            }

            LetGo(Things.Keys | Things.Pointer | Things.Leader | Things.View);
        }
    }
}

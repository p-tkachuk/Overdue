using System.Numerics;
using Overdue.Levels;

namespace Overdue.Showing
{
    /// <summary>
    /// What only the computer can do. Kept by the Unity side, and in tests by a list that notes it; asked by every part
    /// that wants something done once. What lasts is not asked for: it stands in the level's record or in
    /// <see cref="Shown"/>.
    /// </summary>
    public interface IMachine
    {
        /// <summary>Plays a sound once.</summary>
        void Play(SoundCue cue);

        /// <summary>Ends what somebody or something is heard with.</summary>
        void Hush(Entity source);

        /// <summary>Puts the pointer somewhere on the screen of 640 by 480.</summary>
        void MovePointer(Vector2 place);

        /// <summary>Ends the program.</summary>
        void Quit();
    }
}

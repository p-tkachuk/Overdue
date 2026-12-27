using System;
using System.Numerics;
using Overdue.Levels;
using Overdue.Pictures;

namespace Overdue.Showing
{
    /// <summary>
    /// What somebody wants done once. Kept by Play, which hands it on: a sound to the part Sounds, the rest to App. In
    /// tests it is a list that notes it. What lasts is not asked for: it stands in the level's record or in
    /// <see cref="Shown"/>.
    /// </summary>
    public interface IMachine
    {
        /// <summary>Begins a sound.</summary>
        void Play(SoundCue cue);

        /// <summary>Ends what somebody or something is heard with.</summary>
        void Hush(Entity source);

        /// <summary>Puts the pointer somewhere on the screen of 640 by 480.</summary>
        void MovePointer(Vector2 place);

        /// <summary>
        /// Takes a picture of the level as the next frame shows it, without anything that lies over it: for a saved
        /// game and for the photo camera. It has all that is seen on a screen of 640 by 480, squeezed into its size.
        /// </summary>
        /// <param name="taken">Gets the picture, before the frame after that one begins.</param>
        void Photograph(int width, int height, Action<Picture> taken);

        /// <summary>Ends the program.</summary>
        void Quit();
    }
}

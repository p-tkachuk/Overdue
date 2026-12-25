namespace Overdue.Showing
{
    /// <summary>
    /// Makes the computer play what is heard. Kept by Unity/Sounds, and in tests by one that does nothing; asked by
    /// Play.
    /// </summary>
    public interface ISoundOutput
    {
        /// <summary>
        /// Plays what is heard in this frame. Asked in every frame, also without a level and while the game stands
        /// still, after the part Sounds has written it.
        /// </summary>
        void Play(Heard heard);

        /// <summary>
        /// A level has been left, and nobody sees the frames for a moment: what is kept of sounds that nobody hears
        /// any more may be let go of now. What is still heard, such as music, goes on.
        /// </summary>
        void Drop();
    }
}

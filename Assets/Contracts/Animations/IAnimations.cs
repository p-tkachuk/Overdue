using Overdue.Levels;

namespace Overdue.Animations
{
    /// <summary>
    /// Which frame of his model everybody shows. Kept by the part Animations, one for the program; asked by Play as a
    /// level is entered, and by Scenes and Saves for the numbers that their files have for sequences.
    /// </summary>
    public interface IAnimations
    {
        /// <summary>
        /// Takes up a level, one just made or one of a save, and gives everybody in it what he shows at first.
        /// </summary>
        IAnimationsRun Enter(Level level);

        /// <summary>
        /// The name of a sequence that a file gives as a number and a letter: "walk_b" for the number of "walk".
        /// </summary>
        /// <returns>Null for a number that stands for nothing.</returns>
        string NameOf(int number, char letter);

        /// <summary>The number that files have for what is done in a sequence, such as "walk_b"; 0 for none.</summary>
        int NumberOf(string sequence);
    }

    /// <summary>
    /// The animations of one level. It is dropped with the level, and asked from the thread that the level runs on.
    /// </summary>
    public interface IAnimationsRun
    {
        /// <summary>
        /// One frame: goes on by <see cref="Timing.Clock.Seconds"/> with what everybody plays, and writes what he shows
        /// into <see cref="Look.Moment"/>. Asked by Play after all have moved and before anything is drawn.
        /// </summary>
        void Frame();

        /// <summary>
        /// How long it takes somebody to play a sequence once, in seconds; 0 when his model has nothing for it. Asked
        /// by Battles, which go on when a blow is over.
        /// </summary>
        float SecondsOf(Entity entity, string sequence);

        /// <summary>
        /// Whether somebody walked or ran in the last frame, for the sound of his steps. It is false for one who plays
        /// what he was asked for, however he moves.
        /// </summary>
        /// <param name="share">How much of two steps, one of each foot, is done, from 0 to below 1; else 0.</param>
        bool IsWalking(Entity entity, out float share);
    }
}

using Overdue.Levels;

namespace Overdue.Sounds
{
    /// <summary>
    /// One place for music, with one track at a time. Kept by the part Sounds, twice for the program: one plays the
    /// music of the levels, and goes on from one to the next; the other plays that of a battle while the first pauses.
    /// </summary>
    public interface IMusic
    {
        /// <summary>Whether a track waits for <see cref="Resume"/>, or is on its way there.</summary>
        bool IsPaused { get; }

        /// <summary>
        /// How often <see cref="Pause"/> was asked. Who has asked and finds a higher number later knows that somebody
        /// else wants the silence too.
        /// </summary>
        int Pauses { get; }

        /// <summary>
        /// Takes up a level, whose <see cref="Level.Music"/> this place then keeps. Not asked for a battle's.
        /// </summary>
        void Enter(Level level);

        /// <summary>Lets go of the level. What plays goes on.</summary>
        void Leave();

        /// <summary>Begins a track while the one before goes away.</summary>
        /// <param name="name">As the game's data writes it; empty for none.</param>
        void Play(string name, float volume = 1f, bool isLooped = true);

        /// <summary>The track goes away.</summary>
        /// <param name="seconds">
        /// How long the whole way from its volume to nothing takes; 0 for at once. Null for as long as this place has it.
        /// </param>
        void End(float? seconds = null);

        /// <summary>The track goes away too, and waits there for <see cref="Resume"/>.</summary>
        void Pause();

        /// <summary>A track that waits comes back, from where it was.</summary>
        void Resume();

        /// <summary>One frame. Asked by Play before that of <see cref="ISounds"/>, with the same halt.</summary>
        void Frame(Halt halt);
    }
}

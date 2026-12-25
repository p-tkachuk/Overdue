using System.Collections.Generic;
using Overdue.Levels;

namespace Overdue.Sounds
{
    /// <summary>The voices of scenes, with the mouths that move to them. Kept by the part Sounds, asked by Scenes.</summary>
    public interface IVoices
    {
        /// <summary>Has a voice and all that belongs to it read, for one that will be needed soon.</summary>
        /// <param name="scene">As for <see cref="Speak"/>.</param>
        void Ahead(string scene);

        /// <summary>Begins a voice.</summary>
        /// <param name="scene">The file that says who speaks what, as the game's data writes it.</param>
        /// <param name="faces">Whose mouths move, in the order of that file; null for one who has none.</param>
        /// <returns>A number for it that no other voice gets; 0 when there is nothing to hear and to see.</returns>
        int Speak(string scene, IReadOnlyList<Entity> faces);

        /// <summary>Ends a voice at once, and shuts the mouths that moved to it. A number of none does nothing.</summary>
        void End(int number);

        /// <summary>One frame. Asked by Play before those of <see cref="IFaces"/> and <see cref="ISounds"/>.</summary>
        void Frame(Halt halt);

        /// <summary>
        /// Ends them all, as the level ends. Asked before <see cref="IFaces.Leave"/>, as it still shuts the mouths.
        /// </summary>
        void Leave();
    }
}

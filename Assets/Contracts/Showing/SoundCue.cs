using Overdue.Levels;

namespace Overdue.Showing
{
    /// <summary>A sound that is to be heard once.</summary>
    public readonly struct SoundCue
    {
        /// <param name="name">As the game's data writes it.</param>
        /// <param name="source">
        /// Who or what is heard. How loud it is and how far it is heard stand in the entity's words, and a body is
        /// heard from its middle.
        /// </param>
        public SoundCue(string name, Entity source)
        {
            Name = name;
            Source = source;
        }

        public string Name { get; }

        public Entity Source { get; }
    }
}

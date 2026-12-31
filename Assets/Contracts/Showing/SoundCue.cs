using System.Numerics;
using Overdue.Levels;

namespace Overdue.Showing
{
    /// <summary>A sound that is to begin, and how it is heard.</summary>
    public readonly struct SoundCue
    {
        private SoundCue(
            string name, Entity source, Vector3? place, float? volume, float? attenuation, int channel, bool isLooped,
            SoundKind? kind)
        {
            Name = name;
            Source = source;
            Place = place;
            Volume = volume;
            Attenuation = attenuation;
            Channel = channel;
            IsLooped = isLooped;
            Kind = kind;
        }

        /// <summary>One that somebody or something is heard with, as loud and as far as its words say.</summary>
        /// <param name="name">As the game's data writes it.</param>
        public SoundCue(string name, Entity source, bool isLooped = false)
            : this(name, source, null, null, null, 0, isLooped, null)
        {
        }

        /// <summary>
        /// One at somebody or something, which goes along with it and is heard from the middle of its box.
        /// </summary>
        public SoundCue(
            string name, Entity source, float volume, float attenuation = 1f, int channel = 0, bool isLooped = false)
            : this(name, source, null, volume, attenuation, channel, isLooped, null)
        {
        }

        /// <summary>One at a place of the level where nobody is.</summary>
        public SoundCue(string name, Vector3 place, float volume, float attenuation = 1f, bool isLooped = false)
            : this(name, null, place, volume, attenuation, 0, isLooped, null)
        {
        }

        /// <summary>One that is the same wherever one is: of a menu, a voice, music.</summary>
        /// <param name="kind">Null to go by the name, as most do.</param>
        public static SoundCue Everywhere(
            string name, float volume = 1f, bool isLooped = false, SoundKind? kind = null) =>
            new SoundCue(name, null, null, volume, null, 0, isLooped, kind);

        /// <summary>As the game's data writes it, and by which it is ended.</summary>
        public string Name { get; }

        /// <summary>Who or what is heard; null for nobody.</summary>
        public Entity Source { get; }

        /// <summary>Where it is heard from when that is nobody's place; null for none.</summary>
        public Vector3? Place { get; }

        /// <summary>How loud it is close by, from 0 to 1; null for what the words of the source say.</summary>
        public float? Volume { get; }

        /// <summary>
        /// How fast it gets softer with the distance, from 0 to 4; 0 is not at all, and null what the words of the source
        /// say.
        /// </summary>
        public float? Attenuation { get; }

        /// <summary>
        /// 1 and more: a new sound on a channel of its source ends the one before it there. 0: it is heard beside the
        /// others.
        /// </summary>
        public int Channel { get; }

        /// <summary>Whether it begins again at its end, for good.</summary>
        public bool IsLooped { get; }

        /// <summary>Null to go by whether it has a place, and by its name.</summary>
        public SoundKind? Kind { get; }
    }

    /// <summary>Which of the player's volumes a sound goes by.</summary>
    public enum SoundKind
    {
        /// <summary>None but the one that is over all.</summary>
        Full,

        /// <summary>What is heard from somewhere in a level, and what sounds like it.</summary>
        Ambient,

        Interface,

        Voice,

        /// <summary>It outlasts the level, and goes on while the game stands still.</summary>
        Music,
    }
}

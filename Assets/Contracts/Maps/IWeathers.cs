namespace Overdue.Maps
{
    /// <summary>
    /// The sky and the fog of a level. Kept by the part Maps; asked by Play as a level is entered and in each frame, and by
    /// the console, whose lines the scripts and the triggers of a map send.
    /// </summary>
    public interface IWeathers
    {
        /// <summary>The weather that a map begins with.</summary>
        Weather Of(IMap map);

        /// <summary>Changes the sky by the words of the console's line for it, without the line's name.</summary>
        void ChangeSky(Weather weather, string words);

        /// <summary>Changes the fog by the words of the console's line for it, without the line's name.</summary>
        void ChangeFog(Weather weather, string words);

        /// <summary>Lets time go by.</summary>
        void Advance(Weather weather, float seconds);
    }
}

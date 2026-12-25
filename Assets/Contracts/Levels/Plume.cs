namespace Overdue.Levels
{
    /// <summary>
    /// What streams out of somebody or something as a script describes it, such as smoke or sparks. It stands in
    /// <see cref="Entity.Plumes"/>; what flies by now is kept by the part Particles.
    /// </summary>
    public sealed class Plume
    {
        /// <param name="script">The name of the script, as the game's data writes it, such as "town/chimney".</param>
        /// <param name="spot">The spot of the model that it comes out of; null for the entity's place.</param>
        public Plume(string script, string spot = null, int number = 0)
        {
            Script = script;
            Spot = spot;
            Number = number;
        }

        public string Script { get; }

        public string Spot { get; }

        /// <summary>By which it can be ended. Several may have the same.</summary>
        public int Number { get; }

        /// <summary>For how long it has streamed. Written by Particles, and by Saves for one of a save.</summary>
        public float Seconds { get; set; }
    }
}

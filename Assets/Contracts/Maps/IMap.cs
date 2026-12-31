using System;
using System.Collections.Generic;
using System.Numerics;

namespace Overdue.Maps
{
    /// <summary>
    /// A map as its file has it: it never changes, and may be asked from any thread. How things stand in it now is in the
    /// level's record. Made by the part Maps, held by the level; read by who draws the map and by all who have to know
    /// what is in it.
    /// </summary>
    public interface IMap
    {
        /// <summary>The name it was asked for by.</summary>
        string Name { get; }

        /// <summary>
        /// What the map writes about each thing in it, such as a door, a light or a person: words by their keys, in any
        /// case. The first one is about the world itself.
        /// </summary>
        IReadOnlyList<IReadOnlyDictionary<string, string>> Things { get; }

        /// <summary>What <see cref="Things"/> were read from, to the letter: a save tells by it that its map is the same.</summary>
        string ThingsText { get; }

        /// <summary>
        /// The bodies the map is built of. The first is the world; each other one is a thing's that can stand elsewhere
        /// or be gone, such as a door. A thing names its body by "model" "*3", which is the one with the index 3.
        /// </summary>
        IReadOnlyList<Body> Bodies { get; }

        /// <summary>
        /// The faces that can be drawn, by their numbers. Those of bodies that are never shown, such as triggers, are among
        /// them: who draws the map leaves those out.
        /// </summary>
        IReadOnlyList<Face> Faces { get; }

        /// <summary>The lightmaps of the faces, for one who draws them. They are new each time.</summary>
        ILightmaps Light();

        /// <summary>The bodies that are fog, which are drawn after everything else.</summary>
        IReadOnlyList<FogBody> Fogs { get; }

        /// <summary>What can be seen from where, for one who draws the map. It is new each time.</summary>
        ISight Sight();

        /// <summary>
        /// Which of its areas are joined, for one who has to know what can be heard. It is new each time; null for a map
        /// that is not divided.
        /// </summary>
        IAreas Areas() => null;

        /// <summary>The light on what stands somewhere, as red, green and blue from 0 to 1.</summary>
        Vector3 LightAt(Vector3 place, Lights lights);
    }

    /// <summary>One of the bodies a map is built of.</summary>
    public sealed class Body
    {
        /// <param name="solids">Empty for a body that stops nobody.</param>
        /// <exception cref="ArgumentNullException">There are no solids given, not even an empty list.</exception>
        public Body(Vector3 lowest, Vector3 highest, IReadOnlyList<Solid> solids)
        {
            Lowest = lowest;
            Highest = highest;
            Solids = solids ?? throw new ArgumentNullException(nameof(solids));
        }

        /// <summary>The corners of its box, where the map has it.</summary>
        public Vector3 Lowest { get; }

        public Vector3 Highest { get; }

        /// <summary>What it is made of for one who moves against it. They may overlap.</summary>
        public IReadOnlyList<Solid> Solids { get; }
    }
}

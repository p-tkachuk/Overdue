using System.Collections.Generic;
using UnityEngine;

namespace Overdue.Unity.Levels
{
    /// <summary>
    /// What is drawn of a thing one after the other: first what is solid of it, and with all that is sorted the rest.
    /// It never changes, and things with the same look share it.
    /// </summary>
    internal sealed class Arrangement
    {
        public Arrangement(IReadOnlyList<Drawing> solid, IReadOnlyList<Drawing> sorted)
        {
            Solid = solid;
            Sorted = sorted;
        }

        public IReadOnlyList<Drawing> Solid { get; }

        public IReadOnlyList<Drawing> Sorted { get; }
    }

    /// <summary>A pass of a surface.</summary>
    internal sealed class Drawing
    {
        /// <param name="pass">Null for one that shows no picture.</param>
        /// <param name="light">
        /// The index of its light among <see cref="LookForm.Lights"/>; <see cref="LookForm.NO_LIGHT"/> for none.
        /// </param>
        public Drawing(Mesh mesh, Material material, PassLook pass, int light, AlphaFrom alpha)
        {
            Mesh = mesh;
            Material = material;
            Pass = pass;
            Light = light;
            Alpha = alpha;
        }

        public Mesh Mesh { get; }

        public Material Material { get; }

        public PassLook Pass { get; }

        public int Light { get; }

        public AlphaFrom Alpha { get; }
    }

    /// <summary>What a pass's alpha is multiplied by.</summary>
    internal enum AlphaFrom
    {
        /// <summary>Nothing.</summary>
        Itself,

        /// <summary>The alpha of the thing.</summary>
        Thing,

        /// <summary>How strongly the thing glows.</summary>
        Glow,
    }
}

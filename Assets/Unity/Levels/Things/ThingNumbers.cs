using System;
using UnityEngine;
using MapVector = System.Numerics.Vector3;

namespace Overdue.Unity.Levels
{
    /// <summary>All that the graphics card has to know of the things of a level anew from frame to frame.</summary>
    internal sealed class ThingNumbers : IDisposable
    {
        private static readonly int VECTORS = Shader.PropertyToID("_OverdueVectors");
        private static readonly int STANDINGS = Shader.PropertyToID("_OverdueStandings");
        private static readonly int DRAWINGS = Shader.PropertyToID("_OverdueDrawings");

        /// <summary>Places and normals of the models in their own space, and the light on their places.</summary>
        public SharedNumbers<MapVector> Vectors { get; } = new SharedNumbers<MapVector>();

        /// <summary>One for each thing.</summary>
        public SharedNumbers<StandingNumbers> Standings { get; } = new SharedNumbers<StandingNumbers>();

        /// <summary>One for each renderer.</summary>
        public SharedNumbers<DrawingNumbers> Drawings { get; } = new SharedNumbers<DrawingNumbers>();

        /// <summary>
        /// Sends what has changed to the graphics card and has the shader read these numbers, and not those of another
        /// level that was shown before.
        /// </summary>
        /// <remarks>
        /// They are given to all shaders at once, as the fog is. Materials with buffers of their own would take Unity
        /// several times as long to draw.
        /// </remarks>
        public void Send()
        {
            Shader.SetGlobalBuffer(VECTORS, Vectors.Send());
            Shader.SetGlobalBuffer(STANDINGS, Standings.Send());
            Shader.SetGlobalBuffer(DRAWINGS, Drawings.Send());
        }

        public void Dispose()
        {
            Vectors.Dispose();
            Standings.Dispose();
            Drawings.Dispose();
        }
    }
}

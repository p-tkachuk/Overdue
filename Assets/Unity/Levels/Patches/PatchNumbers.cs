using System;
using System.Runtime.InteropServices;
using UnityEngine;

namespace Overdue.Unity.Levels
{
    /// <summary>A corner of a patch as the shader takes it, which has the same fields.</summary>
    [StructLayout(LayoutKind.Sequential)]
    internal struct PatchCornerNumbers
    {
        /// <summary>In Unity.</summary>
        public Vector3 Place;

        /// <summary>From the upper left corner of the picture, in pictures.</summary>
        public Vector2 OnPicture;

        public Vector4 Color;
    }

    /// <summary>Which patches a renderer draws, as the shader takes it, which has the same fields.</summary>
    [StructLayout(LayoutKind.Sequential)]
    internal struct PatchRunNumbers
    {
        /// <summary>The index of its first patch among all of the frame.</summary>
        public int First;

        public int Count;
    }

    /// <summary>All that the graphics card has to know of the patches of a frame.</summary>
    internal sealed class PatchNumbers : IDisposable
    {
        public const int CORNERS = 4;

        private static readonly int ALL_CORNERS = Shader.PropertyToID("_OverduePatchCorners");
        private static readonly int ALL_RUNS = Shader.PropertyToID("_OverduePatchRuns");

        private readonly SharedNumbers<PatchCornerNumbers> corners = new SharedNumbers<PatchCornerNumbers>();
        private readonly SharedNumbers<PatchRunNumbers> runs = new SharedNumbers<PatchRunNumbers>();

        // For so many there is room.
        private int cornerRoom;
        private int runRoom;

        /// <summary>The corners of all patches of a frame, to write into.</summary>
        public Span<PatchCornerNumbers> WriteCorners(int patches) =>
            WriteFromStart(corners, ref cornerRoom, patches * CORNERS);

        /// <summary>One for each renderer that draws in the frame, to write into.</summary>
        public Span<PatchRunNumbers> WriteRuns(int count) => WriteFromStart(runs, ref runRoom, count);

        /// <summary>
        /// Sends what was written to the graphics card and has the shader read it, and not that of another level.
        /// </summary>
        public void Send()
        {
            Shader.SetGlobalBuffer(ALL_CORNERS, corners.Send());
            Shader.SetGlobalBuffer(ALL_RUNS, runs.Send());
        }

        public void Dispose()
        {
            corners.Dispose();
            runs.Dispose();
        }

        // Nothing is ever given back, so that what is taken lies behind what there is.
        private static Span<T> WriteFromStart<T>(SharedNumbers<T> numbers, ref int room, int count) where T : struct
        {
            if (count > room)
            {
                numbers.Take(count - room);
                room = count;
            }

            return numbers.Write(0, count);
        }
    }
}

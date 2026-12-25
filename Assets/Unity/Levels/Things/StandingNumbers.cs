using System.Runtime.InteropServices;
using Overdue.Models;
using Overdue.Unity.Space;
using UnityEngine;
using MapVector = System.Numerics.Vector3;

namespace Overdue.Unity.Levels
{
    /// <summary>How a thing stands, as the shader takes it, which has the same fields.</summary>
    /// <remarks>
    /// Unity is not told of the scale: it would turn the sides of a thing over that is mirrored, and they have to be
    /// told by where the corners then are.
    /// </remarks>
    [StructLayout(LayoutKind.Sequential)]
    internal struct StandingNumbers
    {
        // Where a unit along each axis of the model goes, and where its middle is, both in Unity.
        private Vector3 alongX;
        private Vector3 alongY;
        private Vector3 alongZ;
        private Vector3 move;

        // The axes of the model in the map, without the scale: for the normals.
        private MapVector turnedX;
        private MapVector turnedY;
        private MapVector turnedZ;

        private int places;
        private int normals;

        /// <param name="places">Where the places of its model begin among all vectors.</param>
        /// <param name="normals">The same for the normals.</param>
        public StandingNumbers(in Standing standing, int places, int normals)
        {
            turnedX = MapVector.Transform(MapVector.UnitX, standing.Turn);
            turnedY = MapVector.Transform(MapVector.UnitY, standing.Turn);
            turnedZ = MapVector.Transform(MapVector.UnitZ, standing.Turn);
            alongX = MapSpace.ToUnityPosition(turnedX * standing.Scale.X);
            alongY = MapSpace.ToUnityPosition(turnedY * standing.Scale.Y);
            alongZ = MapSpace.ToUnityPosition(turnedZ * standing.Scale.Z);
            move = MapSpace.ToUnityPosition(standing.Move);
            this.places = places;
            this.normals = normals;
        }

        /// <summary>The bounds in Unity of what is in a box of the model.</summary>
        public Bounds Around(in Box box)
        {
            MapVector middle = (box.Lowest + box.Highest) / 2;
            MapVector half = (box.Highest - box.Lowest) / 2;
            Vector3 reach = Abs(alongX) * half.X + Abs(alongY) * half.Y + Abs(alongZ) * half.Z;
            return new Bounds(move + alongX * middle.X + alongY * middle.Y + alongZ * middle.Z, reach * 2);
        }

        private static Vector3 Abs(Vector3 way) => new Vector3(Mathf.Abs(way.x), Mathf.Abs(way.y), Mathf.Abs(way.z));
    }
}

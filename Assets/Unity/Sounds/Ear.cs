using System;
using Overdue.Showing;
using Overdue.Unity.Space;
using UnityEngine;
using MapQuaternion = System.Numerics.Quaternion;
using MapVector = System.Numerics.Vector3;

namespace Overdue.Unity.Sounds
{
    /// <summary>Where everything is heard from: the only listener of the program.</summary>
    internal sealed class Ear : IDisposable
    {
        // Who looks along the map's +X looks along Unity's +X too, and there one without a turn looks along +Z.
        private static readonly Quaternion ALONG_X = Quaternion.Euler(0f, MapSpace.ToUnityYaw(0f), 0f);

        private readonly GameObject holder = Hidden.Make("Ear");
        private MapVector place;
        private MapVector angles;

        public Ear()
        {
            holder.AddComponent<AudioListener>();
            Turn();
        }

        public void Put(Eye eye)
        {
            if (eye.Place != place)
            {
                place = eye.Place;
                holder.transform.position = MapSpace.ToUnityPosition(place);
            }

            if (eye.Angles != angles)
            {
                angles = eye.Angles;
                Turn();
            }
        }

        public void Dispose() => Hidden.LetGo(holder);

        private void Turn()
        {
            // The one on the right turns first.
            MapQuaternion turned = About(MapVector.UnitZ, angles.Y) * About(MapVector.UnitY, angles.X)
                * About(MapVector.UnitX, angles.Z);
            holder.transform.rotation = MapSpace.ToUnityRotation(turned) * ALONG_X;
        }

        private static MapQuaternion About(MapVector axis, float degrees) =>
            MapQuaternion.CreateFromAxisAngle(axis, degrees * Mathf.Deg2Rad);
    }
}

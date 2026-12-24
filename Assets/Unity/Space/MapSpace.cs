using UnityEngine;

namespace Overdue.Unity.Space
{
    /// <summary>
    /// Converts from map space (Z up, angles counter-clockwise from +X) to Unity space
    /// (Y up, angles clockwise from +Z). Everything of Unity's side and every tool goes through here.
    /// </summary>
    public static class MapSpace
    {
        // One map unit is taken as one inch. Nothing in the game's files states the scale.
        private const float METERS_PER_UNIT = 0.0254f;
        private const float YAW_OFFSET_DEGREES = 90f;

        // Swapping Y and Z also mirrors handedness, so the maps' clockwise faces stay front faces in Unity.
        public static Vector3 ToUnityPosition(System.Numerics.Vector3 position) =>
            new Vector3(position.X, position.Z, position.Y) * METERS_PER_UNIT;

        public static System.Numerics.Vector3 ToMapPosition(Vector3 position) =>
            ToMapDirection(position / METERS_PER_UNIT);

        /// <summary>Converts a direction back, keeping its length.</summary>
        public static System.Numerics.Vector3 ToMapDirection(Vector3 direction) =>
            new System.Numerics.Vector3(direction.x, direction.z, direction.y);

        /// <summary>Converts a direction or a rotation axis, keeping its length.</summary>
        public static Vector3 ToUnityDirection(System.Numerics.Vector3 direction) =>
            new Vector3(direction.X, direction.Z, direction.Y);

        /// <summary>Converts factors along the three axes, such as the scale of a model.</summary>
        public static Vector3 ToUnityScale(System.Numerics.Vector3 scale) => new Vector3(scale.X, scale.Z, scale.Y);

        /// <summary>
        /// Converts a rotation. Swapping Y and Z mirrors space, which keeps the axis of a turn (swapped like any
        /// direction) and reverses its sense.
        /// </summary>
        public static Quaternion ToUnityRotation(System.Numerics.Quaternion rotation) =>
            new Quaternion(-rotation.X, -rotation.Z, -rotation.Y, rotation.W);

        public static float ToUnityLength(float mapUnits) => mapUnits * METERS_PER_UNIT;

        /// <summary>Converts a value measured per map unit, such as the density of fog.</summary>
        public static float ToUnityPerDistance(float perMapUnit) => perMapUnit / METERS_PER_UNIT;

        public static float ToUnityYaw(float mapYawDegrees) => YAW_OFFSET_DEGREES - mapYawDegrees;
    }
}

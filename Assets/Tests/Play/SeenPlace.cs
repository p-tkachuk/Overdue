using System;
using System.Numerics;
using Overdue.Showing;

namespace Overdue.Tests
{
    /// <summary>Where something in the level is on the picture, as a player sees it who wants to click on it.</summary>
    internal static class SeenPlace
    {
        public static Vector2 Of(Eye eye, Vector3 at)
        {
            Vector3 way = at - eye.Place;
            float yaw = eye.Angles.Y * MathF.PI / 180f;
            float pitch = eye.Angles.X * MathF.PI / 180f;
            var over = new Vector3(MathF.Cos(yaw), MathF.Sin(yaw), 0f);
            float ahead = (Vector3.Dot(way, over) * MathF.Cos(pitch)) - (way.Z * MathF.Sin(pitch));
            float up = (Vector3.Dot(way, over) * MathF.Sin(pitch)) + (way.Z * MathF.Cos(pitch));
            float right = Vector3.Dot(way, new Vector3(over.Y, -over.X, 0f));
            float unit = 320f / MathF.Tan(eye.FieldOfView * MathF.PI / 360f) / ahead;
            return new Vector2(320f + (right * unit), 240f - (up * unit));
        }
    }
}

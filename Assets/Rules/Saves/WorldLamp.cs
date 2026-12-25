using System;
using System.Collections.Generic;
using System.Numerics;
using Overdue.Levels;
using Overdue.Maps;
using Overdue.Models;

namespace Overdue.Saves
{
    /// <summary>
    /// The lamp of the world, whose color and direction stand in the block of the entity that is the world.
    /// </summary>
    internal sealed class WorldLamp
    {
        // Two lamps are the same if none of their numbers are farther apart.
        private const float SAME = 0.001f;

        // What stands for black, as that would say nothing. It is the same as 0 by the number above.
        private const float NEARLY_BLACK = 0.0005f;

        private const double HALF_TURN = 180;
        private const float WHOLE_TURN = 360f;

        private readonly IModelLights lights;

        public WorldLamp(IModelLights lights)
        {
            this.lights = lights;
        }

        /// <summary>What the map writes of the lamp, as somebody may have changed it since.</summary>
        public Lamp Read(IMap map, in SavedEntity world)
        {
            Dictionary<string, string> words = map.Things[0].Copy();
            Replace(words, WordKeys.COLOR, world.Three(EntityPlaces.LIGHTING_COLOR));
            Replace(words, WordKeys.ANGLES, world.Three(EntityPlaces.ANGLES));
            return lights.LampOf(words);
        }

        /// <summary>Writes the lamp of a level if the block says something else.</summary>
        /// <param name="world">What the block says.</param>
        /// <param name="numbers">The same block, to be written.</param>
        public void Write(Level level, in SavedEntity world, Draft numbers)
        {
            Lamp lamp = level.Lamp;
            Lamp before = Read(level.Map, world);
            if (lamp == null || (IsSame(lamp.Color, before.Color) && IsSame(lamp.Direction, before.Direction)))
            {
                return;
            }

            numbers.Three(
                EntityPlaces.LIGHTING_COLOR, lamp.Color == Vector3.Zero ? new Vector3(NEARLY_BLACK) : lamp.Color);
            numbers.Three(EntityPlaces.ANGLES, AnglesOf(lamp.Direction));
        }

        // One that is all 0 says nothing: then it is as the map writes it.
        private static void Replace(IDictionary<string, string> words, string key, Vector3 now)
        {
            if (now != Vector3.Zero)
            {
                words[key] = Words.Write(now);
            }
        }

        private static bool IsSame(Vector3 one, Vector3 other)
        {
            Vector3 apart = Vector3.Abs(one - other);
            return apart.X <= SAME && apart.Y <= SAME && apart.Z <= SAME;
        }

        private static Vector3 AnglesOf(Vector3 direction)
        {
            double length = Math.Max(direction.Length(), float.Epsilon);
            float pitch = (float)(0 - Degrees(Math.Asin(Math.Clamp(direction.Z / length, -1, 1))));
            float yaw = (float)Degrees(Math.Atan2(direction.Y, direction.X));
            if (yaw < 0f || (yaw == 0f && pitch == 0f))
            {
                yaw += WHOLE_TURN;
            }

            return new Vector3(pitch, yaw, 0f);
        }

        private static double Degrees(double angle) => angle * HALF_TURN / Math.PI;
    }
}

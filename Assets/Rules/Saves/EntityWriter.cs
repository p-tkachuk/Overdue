using System;
using System.Numerics;
using Overdue.Levels;
using Overdue.Models;

namespace Overdue.Saves
{
    /// <summary>
    /// Writes where an entity is, what it stops and what it looks like. What it does by itself others write.
    /// </summary>
    internal static class EntityWriter
    {
        public static void Write(EntityChange change, bool isLeader, Deeds deeds)
        {
            WritePlace(change);
            WriteStops(change, deeds);
            WriteLook(change);
            if (change.Now.Kind != null)
            {
                WriteModel(change);
            }

            if (isLeader && change.Now.Velocity != change.Was.Velocity)
            {
                change.Numbers.Three(EntityPlaces.VELOCITY, change.Now.Velocity);
            }

            if (change.Now.IsEmpty != change.Was.IsEmpty)
            {
                change.Numbers.Bits(EntityPlaces.STATE_BITS, EntityBits.IS_EMPTY, change.Now.IsEmpty);
                change.Numbers.Bits(EntityPlaces.STATE_BITS, EntityBits.IS_FULL, !change.Now.IsEmpty);
            }
        }

        private static void WritePlace(EntityChange change)
        {
            Entity now = change.Now;
            Entity was = change.Was;
            Draft numbers = change.Numbers;
            bool hasOtherPlace = now.Place != was.Place;
            bool hasOtherAngles = now.Angles != was.Angles;
            bool hasOtherBox = now.Lowest != was.Lowest || now.Highest != was.Highest;
            if (hasOtherPlace)
            {
                numbers.Three(EntityPlaces.PLACE, now.Place);
                numbers.Three(EntityPlaces.PLACE_AGAIN, now.Place);
                if (change.Saved.Three(EntityPlaces.THIRD_PLACE) == was.Place)
                {
                    numbers.Three(EntityPlaces.THIRD_PLACE, now.Place);
                }
            }

            if (hasOtherAngles)
            {
                numbers.Three(EntityPlaces.ANGLES, now.Angles);
            }

            if (hasOtherBox)
            {
                numbers.Three(EntityPlaces.LOWEST, now.Lowest);
                numbers.Three(EntityPlaces.HIGHEST, now.Highest);
                numbers.Three(EntityPlaces.BOX_SIZE, now.Highest - now.Lowest);
            }

            if (hasOtherPlace || hasOtherBox || (hasOtherAngles && now.Stops == Stops.Body))
            {
                WriteSpace(change);
            }
        }

        // The box in the map that it takes, with some room around it.
        private static void WriteSpace(EntityChange change)
        {
            bool hasSpace = change.Saved.Three(EntityPlaces.SPACE_LOWEST) != Vector3.Zero
                || change.Saved.Three(EntityPlaces.SPACE_HIGHEST) != Vector3.Zero;
            if (!hasSpace)
            {
                return;
            }

            Entity now = change.Now;
            Vector3 lowest = now.Lowest;
            Vector3 highest = now.Highest;
            if (now.Stops == Stops.Body && now.Angles != Vector3.Zero)
            {
                // However it is turned, no corner gets out of this.
                Vector3 most = Vector3.Max(Vector3.Abs(lowest), Vector3.Abs(highest));
                highest = new Vector3(Math.Max(most.X, Math.Max(most.Y, most.Z)));
                lowest = -highest;
            }

            change.Numbers.Three(EntityPlaces.SPACE_LOWEST, now.Place + lowest - Vector3.One);
            change.Numbers.Three(EntityPlaces.SPACE_HIGHEST, now.Place + highest + Vector3.One);
        }

        private static void WriteStops(EntityChange change, Deeds deeds)
        {
            Stops now = change.Now.Stops;
            if (now == change.Was.Stops)
            {
                return;
            }

            change.Numbers.Whole(EntityPlaces.STOPS, SavedNames.NumberOf(now));
            if (change.Class == Classes.ZONE || change.Class == Classes.ZONE_FOR_ONCE)
            {
                // Somebody has switched it on.
                if (change.Was.Stops == Stops.Nothing && now == Stops.Zone)
                {
                    change.Numbers.Whole(EntityPlaces.DEED_WHEN_USED, deeds.GoesOff);
                }
            }
            else if (change.Class == Classes.WALL && now == Stops.Nothing
                && !change.Saved.Has(EntityPlaces.FLAGS, EntityBits.CAN_COME_BACK))
            {
                change.Numbers.Whole(EntityPlaces.DEED_WHEN_USED, deeds.None);
            }
        }

        private static void WriteLook(EntityChange change)
        {
            Look now = change.Now.Look;
            Look was = change.Was.Look;
            Draft numbers = change.Numbers;
            if (now.Alpha != was.Alpha)
            {
                numbers.Number(EntityPlaces.ALPHA, now.Alpha);
            }

            if (now.Drift != was.Drift)
            {
                numbers.Number(EntityPlaces.DRIFT_ACROSS, now.Drift.X);
                numbers.Number(EntityPlaces.DRIFT_DOWN, now.Drift.Y);
            }

            if (now.Blend != was.Blend)
            {
                numbers.Byte(EntityPlaces.ADDS, now.Blend == Blend.Covers ? 0 : 1);
            }

            if (now.IsHidden != was.IsHidden)
            {
                numbers.Bits(EntityPlaces.SEEN_BITS, EntityBits.IS_NOT_SEEN, now.IsHidden);
                if (!now.IsHidden)
                {
                    numbers.Bits(EntityPlaces.LOOK_BITS, EntityBits.IS_PUT_AWAY, false);
                }
            }
        }

        // For one with a kind alone: for all others the same places mean nothing.
        private static void WriteModel(EntityChange change)
        {
            Look now = change.Now.Look;
            Look was = change.Was.Look;
            Draft numbers = change.Numbers;
            if (now.Scale != was.Scale)
            {
                numbers.Three(EntityPlaces.SCALE, now.Scale);
            }

            if (now.ScalesWhole != was.ScalesWhole)
            {
                numbers.Bits(EntityPlaces.LOOK_BITS, EntityBits.SCALES_WHOLE, now.ScalesWhole);
            }

            if (now.Offset != was.Offset)
            {
                numbers.Three(EntityPlaces.OFFSET, now.Offset);
            }

            bool hasLamp = now.Lighting.Lamp != null;
            if (now.Lighting.Number != was.Lighting.Number || now.Lighting.Color != was.Lighting.Color
                || hasLamp != (was.Lighting.Lamp != null))
            {
                numbers.Whole(EntityPlaces.LIGHTING_NUMBER, now.Lighting.Number);
                numbers.Three(EntityPlaces.LIGHTING_COLOR, now.Lighting.Color);
                numbers.Bits(EntityPlaces.LOOK_BITS, EntityBits.HAS_LAMP, hasLamp);
            }

            if (now.Model != was.Model)
            {
                numbers.Field(EntityPlaces.MODEL, EntityPlaces.WORD_SIZE, now.Model);
            }

            string name = change.Now.Kind.Name;
            if (!Classes.Is(name, change.Saved.Class))
            {
                numbers.Field(EntityPlaces.CLASS, EntityPlaces.WORD_SIZE, name);
            }
        }
    }
}

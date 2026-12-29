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
        /// <param name="lampOfWorld">The one of the level as it is now.</param>
        public static void Write(EntityChange change, bool isLeader, Lamp lampOfWorld)
        {
            WritePlace(change);
            WriteStops(change);
            WriteLook(change);
            if (change.Now.Kind != null)
            {
                WriteModel(change, lampOfWorld);
            }

            if (isLeader || change.Now.Kind?.Nature == Nature.Flyer)
            {
                WriteVelocity(change, isLeader);
            }

            if (!isLeader && change.Saved.Has(EntityPlaces.STATE_BITS, EntityBits.HAS_JOINED))
            {
                // He is only here because he has left the party. With the bit the first program would not keep him.
                change.Numbers.Bits(EntityPlaces.STATE_BITS, EntityBits.HAS_JOINED, false);
            }

            if (change.Now.IsEmpty != change.Was.IsEmpty)
            {
                change.Numbers.Bits(EntityPlaces.STATE_BITS, EntityBits.IS_EMPTY, change.Now.IsEmpty);
                change.Numbers.Bits(EntityPlaces.STATE_BITS, EntityBits.IS_FULL, !change.Now.IsEmpty);
            }
        }

        // Who flies because of what he does now goes on with that, and so does one of whom nobody has done anything
        // since he was read. Any other flyer would fly off with what is left of his last step.
        private static void WriteVelocity(EntityChange change, bool isLeader)
        {
            Vector3 now = change.Now.Velocity;
            Vector3 was = change.Was.Velocity;
            bool goesOn = isLeader || change.Now.Driver switch
            {
                Driver.Flight => true,
                Driver.Talk => true,
                Driver.Battle => true,
                Driver.Scene => true,
                Driver.Nobody => now == was,
                _ => false,
            };
            Vector3 counts = goesOn ? now : Vector3.Zero;
            if (counts != was)
            {
                change.Numbers.Three(EntityPlaces.VELOCITY, counts);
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

        // One that has taken no space gets none.
        private static void WriteSpace(EntityChange change)
        {
            bool hasSpace = change.Saved.Three(EntityPlaces.SPACE_LOWEST) != Vector3.Zero
                || change.Saved.Three(EntityPlaces.SPACE_HIGHEST) != Vector3.Zero;
            if (hasSpace)
            {
                EntitySpace.Write(change.Now, change.Numbers);
            }
        }

        private static void WriteStops(EntityChange change)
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
                    change.Numbers.Whole(EntityPlaces.DEED_WHEN_USED, Deeds.GOES_OFF);
                }
            }
            else if (change.Class == Classes.WALL && now == Stops.Nothing
                && !change.Saved.Has(EntityPlaces.FLAGS, FlagBits.WALL_CAN_COME_BACK))
            {
                change.Numbers.Whole(EntityPlaces.DEED_WHEN_USED, Deeds.NONE);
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
        private static void WriteModel(EntityChange change, Lamp lampOfWorld)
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

            bool hasLamp = IsLitByWorld(change.Now, lampOfWorld);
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

        // A scene can give somebody a lamp of his own for a while. No save has that one, and the world's would shine on
        // him for good instead: so only one of a kind that has the world's lamp anyway is written with it.
        private static bool IsLitByWorld(Entity entity, Lamp lampOfWorld)
        {
            Lamp lamp = entity.Look.Lighting.Lamp;
            return lamp != null && (lamp == lampOfWorld || entity.Kind.HasLamp);
        }
    }
}

using System.Collections.Generic;
using System.Numerics;
using Overdue.Animations;
using Overdue.Basics;
using Overdue.Levels;
using Overdue.Models;

namespace Overdue.Saves
{
    /// <summary>Makes an entity of a level as a save has it, but for what it goes on with by itself.</summary>
    internal sealed class EntityMaker
    {
        // For SOUND, LOOK_BITS, SEEN_BITS and STATE_BITS.
        private const int IS_HEARD = 0x4000;
        private const int HAS_LAMP = 0x800;
        private const int IS_PUT_AWAY = 0x2000;
        private const int SCALES_WHOLE = 0x4000000;
        private const int IS_NOT_SEEN = 0x1;
        private const int IS_EMPTY = 0x20000;

        // By the number for them.
        private static readonly Stops[] STOPS = { Stops.Nothing, Stops.Zone, Stops.Box, Stops.Body };

        private readonly IKinds kinds;
        private readonly ActReader acts;

        public EntityMaker(IKinds kinds, IAnimations animations)
        {
            this.kinds = kinds;
            acts = new ActReader(animations);
        }

        /// <param name="level">Has all entities with lower numbers, its lamp and its tick.</param>
        public Entity Make(Level level, in SavedEntity saved, IReadOnlyDictionary<string, string> words)
        {
            Entity entity = level.Add(saved.Number, words, kinds.Find(saved.Class));
            entity.Unread = saved.Copy();
            entity.PutAt(saved.Three(EntityPlaces.PLACE), saved.Three(EntityPlaces.ANGLES));
            entity.Lowest = saved.Three(EntityPlaces.LOWEST);
            entity.Highest = saved.Three(EntityPlaces.HIGHEST);
            entity.Stops = StopsOf(entity, saved);
            entity.IsEmpty = saved.Has(EntityPlaces.STATE_BITS, IS_EMPTY);
            entity.Hum = HumOf(entity, saved);
            if (entity.Number == SaveContents.LEADER)
            {
                entity.Velocity = saved.Three(EntityPlaces.VELOCITY);
            }

            SetLook(entity, saved, level);
            acts.Read(saved, entity.Animation);
            return entity;
        }

        private static void SetLook(Entity entity, in SavedEntity saved, Level level)
        {
            Look look = entity.Look;
            string model = saved.Model;
            look.Body = Words.Body(model, level.Map.Bodies.Count);
            look.IsHidden = saved.Has(EntityPlaces.SEEN_BITS, IS_NOT_SEEN)
                || saved.Has(EntityPlaces.LOOK_BITS, IS_PUT_AWAY);
            look.Blend = saved.Numbers.Byte(EntityPlaces.ADDS) != 0 ? Blend.Adds : Blend.Covers;
            look.Alpha = saved.Numbers.Number(EntityPlaces.ALPHA);
            look.Drift = new Vector2(
                saved.Numbers.Number(EntityPlaces.DRIFT_ACROSS), saved.Numbers.Number(EntityPlaces.DRIFT_DOWN));

            // For all others the same places mean nothing.
            if (entity.Kind != null)
            {
                look.Model = model.Length > 0 && !Words.IsBody(model) ? model : null;
                look.Scale = saved.Three(EntityPlaces.SCALE);
                look.ScalesWhole = saved.Has(EntityPlaces.LOOK_BITS, SCALES_WHOLE);
                look.Offset = saved.Three(EntityPlaces.OFFSET);
                look.Lighting = new Lighting(
                    saved.Numbers.Whole(EntityPlaces.LIGHTING_NUMBER), saved.Three(EntityPlaces.LIGHTING_COLOR),
                    saved.Has(EntityPlaces.LOOK_BITS, HAS_LAMP) ? level.Lamp : null);
            }
        }

        private static Stops StopsOf(Entity entity, in SavedEntity saved)
        {
            // A zone for once that is still there has gone off in the moment in which the save was made.
            bool isOver = Classes.Of(entity) == Classes.ZONE_FOR_ONCE && saved.Next != 0;
            if (entity.Number == SaveContents.WORLD || isOver)
            {
                return Stops.Nothing;
            }

            int number = saved.Numbers.Whole(EntityPlaces.STOPS);
            return number >= 0 && number < STOPS.Length ? STOPS[number] : Stops.Nothing;
        }

        private static string HumOf(Entity entity, in SavedEntity saved)
        {
            // One with pauses is heard again and again, and not all the time.
            bool hasPauses = Classes.Of(entity) == Classes.SPEAKER
                && LeadingNumber.Of(entity.Words.Find(WordKeys.WAIT)) != 0;
            string sound = entity.Words.Find(WordKeys.SOUND);
            return saved.Has(EntityPlaces.SOUND, IS_HEARD) && !hasPauses && sound.Length > 0 ? sound : null;
        }
    }
}

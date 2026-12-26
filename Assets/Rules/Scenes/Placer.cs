using System;
using System.Collections.Generic;
using System.Numerics;
using Overdue.Basics;
using Overdue.Collision;
using Overdue.Cutscenes;
using Overdue.Levels;
using Overdue.Maps;

namespace Overdue.Scenes
{
    /// <summary>Puts whom an actor has where the script has the actor.</summary>
    internal sealed class Placer
    {
        // From where to where one looks for the ground, seen from the actor's place.
        private const float ABOVE = 4f;
        private const float BELOW = 500f;

        private const Matter GROUND = Matter.Solid | Matter.Window | Matter.PlayerFence | Matter.CharacterFence;

        // How much higher one stands on what can carry him.
        private const float OVER_CARRIER = 1f;

        private const string FLAGS = "spawnflags";
        private const string TURNING = "func_rotating";
        private const int CARRIES_NOBODY = 32;

        private static readonly HashSet<string> CARRIERS = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "func_door", "func_door_rotating", "func_train", "func_plat", TURNING,
        };

        private readonly Level level;
        private readonly Casting casting;

        public Placer(Level level, Casting casting)
        {
            this.level = level;
            this.casting = casting;
        }

        /// <summary>
        /// Puts all whom a script has where it has them now, one after the other: who comes later can stand on one who
        /// came before.
        /// </summary>
        /// <param name="isBeginning">
        /// Whether the script only begins. Nobody is drawn on a way there then. Else it is a tick, in which those who
        /// spin turn on.
        /// </param>
        public void PutAll(Cast cast, IPlayback playback, bool isBeginning)
        {
            for (int actor = 0; actor < cast.Count; actor++)
            {
                Role role = cast[actor];
                if (casting.GripOf(role) is Grip grip)
                {
                    if (!isBeginning)
                    {
                        role.Spin.Tick();
                    }

                    Put(grip.Entity, role, playback, actor, isBeginning || grip.IsNew);
                    grip.IsNew = false;
                }
            }
        }

        private void Put(Entity entity, Role role, IPlayback playback, int actor, bool isAtOnce)
        {
            Vector3 place = playback.PlaceOf(actor);
            Vector3 angles = playback.AnglesOf(actor);
            if (role.IsOnFloor)
            {
                place = GroundBelow(place, entity);
                angles = new Vector3(0f, angles.Y, 0f);
            }
            else if (role.IsRollTurned)
            {
                angles.Z = 0f - angles.Z;
            }

            angles += role.Spin.Turn;
            if (playback.IsScaled(actor))
            {
                entity.Look.Scale = playback.ScaleOf(actor);
            }

            if (isAtOnce)
            {
                entity.PutAt(place, angles);
            }
            else
            {
                entity.MoveTo(place, angles);
            }
        }

        // Where his box comes to stand when it goes down there, also when it was inside something or meets nothing.
        private Vector3 GroundBelow(Vector3 place, Entity entity)
        {
            Meeting ground = level.Space.Move(
                place + Vector3.UnitZ * ABOVE, place - Vector3.UnitZ * BELOW, entity.Lowest, entity.Highest,
                new Obstacles(GROUND, GROUND, entity));
            return ground.Entity != null && IsCarrier(ground.Entity)
                ? ground.Place + Vector3.UnitZ * OVER_CARRIER : ground.Place;
        }

        private static bool IsCarrier(Entity entity)
        {
            string name = Finder.ClassOf(entity);
            return name != null && CARRIERS.Contains(name)
                && (!Finder.IsSame(name, TURNING) || (FlagsOf(entity) & CARRIES_NOBODY) == 0);
        }

        private static int FlagsOf(Entity entity) => (int)LeadingNumber.Of(Finder.WordOf(entity, FLAGS) ?? "");
    }
}

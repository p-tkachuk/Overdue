using System;
using System.Collections.Generic;
using Overdue.Levels;

namespace Overdue.Tools.Inspection
{
    /// <summary>Which group a thing belongs to, and what counts as probably interactive.</summary>
    internal static class ItemGroups
    {
        public const string WORLD = "worldspawn";
        public const string EDITORS_GROUP = "func_group";
        public const string DOOR = "func_door";
        public const string TURNING_DOOR = "func_door_rotating";
        public const string BUTTON = "func_button";
        public const string TRAIN = "func_train";
        public const string ROTATING = "func_rotating";
        public const string LIFT = "func_plat";
        public const string LIFT_ZONE = "lift_zone";
        public const string PARTICLES = "func_particle";
        public const string FOG = "func_fog";
        public const string PASSAGE = "func_areaportal";
        public const string EXIT = "trigger_changelevel";
        public const string LIGHT = "light";
        public const string SPEAKER = "target_speaker";
        public const string SAVE_SPOT = "npc_timeminder";

        private const string ZONES = "trigger";
        private const string ENEMIES = "monster_";
        private const string PEOPLE = "npc_";
        private const string PICKUPS = "get_";

        /// <summary>
        /// The group of a class of the game's table: by its name first, as its nature mostly says how it moves.
        /// </summary>
        public static SceneCategory OfKind(EntityKind kind)
        {
            if (Begins(kind.Name, ENEMIES))
            {
                return SceneCategory.Enemy;
            }

            // It has the name of a person, and is a thing to use.
            if (IsSaveSpot(kind))
            {
                return SceneCategory.Prop;
            }

            if (Begins(kind.Name, PEOPLE) || kind.Nature == Nature.Member)
            {
                return SceneCategory.Npc;
            }

            if (kind.Nature == Nature.Pickup || Begins(kind.Name, PICKUPS))
            {
                return SceneCategory.PickupItem;
            }

            return kind.Nature == Nature.Chest ? SceneCategory.Chest : SceneCategory.Prop;
        }

        public static bool IsSaveSpot(EntityKind kind) =>
            string.Equals(kind.Name, SAVE_SPOT, StringComparison.OrdinalIgnoreCase);

        public static bool IsZone(string name) => Begins(name, ZONES);

        public static bool IsDoor(string name) => name == DOOR || name == TURNING_DOOR;

        /// <summary>The group of a body of the map.</summary>
        /// <param name="name">Its class, in small letters.</param>
        /// <param name="hasFaces">Whether something of it could be seen.</param>
        /// <param name="hasUse">Whether <see cref="UseOf"/> finds something.</param>
        public static SceneCategory OfBody(string name, bool hasFaces, bool hasUse, bool stopsSomebody)
        {
            if (IsZone(name))
            {
                return name == EXIT ? SceneCategory.ExitZone : SceneCategory.TriggerZone;
            }

            if (name == PARTICLES)
            {
                return SceneCategory.Marker;
            }

            if (hasFaces)
            {
                return IsDoor(name) ? SceneCategory.Door
                    : IsMoving(name) ? SceneCategory.MovingPart : SceneCategory.MapPart;
            }

            return hasUse ? SceneCategory.TriggerZone
                : stopsSomebody ? SceneCategory.InvisibleWall : SceneCategory.Marker;
        }

        /// <summary>The first key that suggests that a thing is used or touched; null when it has none.</summary>
        /// <param name="isPlain">
        /// Whether an entry of the dialogs only says that the thing is made to be used, like any door.
        /// </param>
        public static string UseOf(IReadOnlyDictionary<string, string> words, Func<string, bool> isPlain)
        {
            foreach (string key in new[]
            {
                MapWords.SEQUENCE, MapWords.SKILL_SEQUENCE, MapWords.COMMAND, MapWords.TOUCH_COMMAND,
            })
            {
                if (words.Has(key) && !isPlain(words.Text(key)))
                {
                    return key;
                }
            }

            return null;
        }

        /// <summary>
        /// Why something would happen when a thing is used or touched, in words that follow "Probably interactive:";
        /// null when nothing suggests it.
        /// </summary>
        /// <param name="group">For something that is not there, the one it would be in.</param>
        /// <param name="use">That of <see cref="UseOf"/>.</param>
        public static string WhyInteractive(SceneCategory group, string name, string use) => group switch
        {
            // Nobody uses or touches these, whatever keys they have: the command of a path point is for who comes by.
            SceneCategory.Light or SceneCategory.Sound or SceneCategory.Marker or SceneCategory.InvisibleWall => null,
            SceneCategory.PickupItem => "it is an item to pick up",
            SceneCategory.Chest => "it is a chest",
            SceneCategory.Door => "it is a door",
            SceneCategory.ExitZone => "it leads to another map",
            _ when IsZone(name) => "it is a zone",
            _ when name == BUTTON => "it is a button",
            _ => use == null ? null : $"it has the key \"{use}\"",
        };

        private static bool IsMoving(string name) =>
            name is TRAIN or ROTATING or BUTTON or LIFT or "func_ridebox" or "func_water" or "func_conveyor";

        private static bool Begins(string name, string with) => name.StartsWith(with, StringComparison.OrdinalIgnoreCase);
    }
}

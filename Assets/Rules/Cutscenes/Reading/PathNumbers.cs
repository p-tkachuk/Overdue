using System;
using System.IO;

namespace Overdue.Cutscenes
{
    /// <summary>Tells whose path a path is, by its number, its type and its flags.</summary>
    internal static class PathNumbers
    {
        /// <summary>The flag of a path that belongs to the scene.</summary>
        private const long SCENE_FLAG = 4;

        private const int FIRST_VERSION_WITH_SIZES = 18;

        /// <summary>The types of an actor's paths in the order of their numbers. The size came last.</summary>
        private static readonly PathType[] ACTOR_PATHS =
        {
            PathType.Place, PathType.Roll, PathType.Choice, PathType.Orders, PathType.Size,
        };

        private static readonly PathType[] SCENE_PATHS = { PathType.Orders, PathType.AngleOfView, PathType.Choice };

        /// <summary>
        /// The actor a path belongs to, or <see cref="CutsceneLimits.SCENE"/>, whose paths may have any number.
        /// </summary>
        /// <exception cref="InvalidDataException">There is no such path.</exception>
        public static int OwnerOf(int number, PathType type, long flags, int version)
        {
            if ((flags & SCENE_FLAG) != 0)
            {
                return Array.IndexOf(SCENE_PATHS, type) >= 0
                    ? CutsceneLimits.SCENE
                    : throw new InvalidDataException($"The scene has no path of type {(int)type}.");
            }

            int pathsOfActor = version < FIRST_VERSION_WITH_SIZES ? ACTOR_PATHS.Length - 1 : ACTOR_PATHS.Length;
            bool isActors = number >= 0 && number < pathsOfActor * CutsceneLimits.ACTORS;
            if (!isActors || ACTOR_PATHS[number % pathsOfActor] != type)
            {
                throw new InvalidDataException($"No actor has a path {number} of type {(int)type}.");
            }

            return number / pathsOfActor;
        }
    }
}

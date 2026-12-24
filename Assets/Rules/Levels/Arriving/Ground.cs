using System;
using System.Collections.Generic;
using System.Numerics;
using Overdue.Collision;
using Overdue.Maps;

namespace Overdue.Levels
{
    /// <summary>
    /// Puts who walks on what is under him, as maps, dialogs and scenes place people only roughly: a little above the
    /// floor or a little in it. For one level and one thread.
    /// </summary>
    internal sealed class Ground
    {
        // From so far above the place down to so far below it something is looked for to stand on.
        private const float ABOVE = 1f;
        private const float BELOW = 250f;

        // Of the map and of the bodies. Water and mist hold nobody.
        private const Matter HOLDS = Matter.Solid | Matter.Window | Matter.PlayerFence | Matter.CharacterFence;

        private readonly ISpace space;
        private readonly List<Entity> touched = new List<Entity>();

        public Ground(ISpace space)
        {
            this.space = space;
        }

        /// <summary>Whether somebody walks, and so stands on the ground.</summary>
        public static bool IsFor(Entity entity) =>
            entity.Kind?.Nature is Nature.Character or Nature.Member or Nature.Scavenger;

        /// <summary>
        /// Puts down one of those who are there from the beginning. The boxes of others hold him too.
        /// </summary>
        public void PutDown(Entity walker) => PutDown(walker, walker.Lowest, walker.Highest, null);

        /// <summary>
        /// Puts down a place to come in at: a point, for which nothing is there that has a higher number.
        /// </summary>
        public void PutStartDown(Entity start) =>
            PutDown(start, Vector3.Zero, Vector3.Zero, entity => entity.Number > start.Number);

        /// <summary>Puts down one who comes later. The boxes of others are nothing to him.</summary>
        public void PutNewDown(Entity walker) =>
            walker.PutAt(
                FindRest(Above(walker), walker.Lowest, walker.Highest, new Obstacles(HOLDS, HOLDS, walker)),
                walker.Angles);

        private static Vector3 Above(Entity entity) => entity.Place + new Vector3(0, 0, ABOVE);

        private void PutDown(Entity entity, Vector3 lowest, Vector3 highest, Predicate<Entity> passes)
        {
            Vector3 above = Above(entity);
            var obstacles = new Obstacles(HOLDS, HOLDS | Matter.Somebody, entity, passes);
            Vector3 place = TouchesABox(above + lowest, above + highest, obstacles)
                ? above
                : FindRest(above, lowest, highest, obstacles);
            entity.PutAt(place, entity.Angles);
        }

        // Whether it is as close to somebody or something as people who sit side by side.
        private bool TouchesABox(Vector3 lowest, Vector3 highest, in Obstacles obstacles)
        {
            space.FindTouched(lowest, highest, Stops.Box, touched);
            foreach (Entity other in touched)
            {
                if (other != obstacles.Except && obstacles.Passes?.Invoke(other) != true)
                {
                    return true;
                }
            }

            return false;
        }

        // Where a box comes to rest that is let go here. It stays when nothing is under it, and when it does not come
        // out of what it is in.
        private Vector3 FindRest(Vector3 above, Vector3 lowest, Vector3 highest, in Obstacles obstacles)
        {
            Vector3 below = above - new Vector3(0, 0, ABOVE + BELOW);
            Meeting meeting = space.Move(above, below, lowest, highest, obstacles);
            if (meeting.BeginsIn != null)
            {
                // Somebody on a bench does not belong on the floor.
                var withoutMap = new Obstacles(
                    Matter.None, obstacles.OfEntities, obstacles.Except, obstacles.Passes);
                meeting = space.Move(above, below, lowest, highest, withoutMap);
            }

            return meeting.IsStopped && !meeting.StaysInside ? meeting.Place : above;
        }
    }
}

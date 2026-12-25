using System;
using System.Numerics;
using Overdue.Collision;
using Overdue.Levels;
using Overdue.Maps;

namespace Overdue.Leading
{
    /// <summary>
    /// The room around him. He is looked at as a whole, or as his trunk: his box without the part at the bottom that
    /// can be lifted over a step.
    /// </summary>
    internal sealed class Room
    {
        /// <summary>
        /// What is up to 18 units higher he steps on. The rest is for the small space that is left between him and what
        /// he stands on, and between him and what he steps over.
        /// </summary>
        public const float STEP = 18.2f;

        /// <summary>What is up to 46 units lower he is put down on, with a little for the same reason.</summary>
        public const float DROP = 46.1f;

        /// <summary>How close the ground is to who stands on it.</summary>
        private const float CLOSE = 0.25f;

        // The least height of a trunk, for a box that is hardly higher than a step.
        private const float LEAST_TRUNK = 1f;

        private const Matter WALLS = Matter.Solid | Matter.Window | Matter.PlayerFence;

        private ISpace space;
        private bool isInside;
        private Obstacles obstacles;
        private Vector3 lowest;
        private Vector3 highest;
        private Vector3 trunkLowest;
        private Vector3 trunkHighest;

        /// <summary>
        /// Whether he is high enough to have a trunk. One that is hardly higher than a step has none of his own: what
        /// stops the trunk may be over his head.
        /// </summary>
        public bool HasTrunk => trunkHighest.Z <= highest.Z;

        /// <summary>Looks from now on at the room around somebody, with the box that he has now.</summary>
        public void Enter(ISpace around, Entity him)
        {
            space = around;
            isInside = false;
            obstacles = new Obstacles(WALLS, WALLS | Matter.Somebody, him);
            lowest = him.Lowest;
            highest = him.Highest;
            trunkLowest = lowest + new Vector3(0f, 0f, STEP);
            trunkHighest = new Vector3(highest.X, highest.Y, MathF.Max(highest.Z, trunkLowest.Z + LEAST_TRUNK));
        }

        /// <summary>Moves all of him.</summary>
        public Meeting Move(Vector3 from, Vector3 to) => space.Move(from, to, lowest, highest, obstacles);

        /// <summary>Moves his trunk alone. The places are those of all of him.</summary>
        public Meeting MoveTrunk(Vector3 from, Vector3 to) =>
            space.Move(from, to, trunkLowest, trunkHighest, obstacles);

        /// <summary>
        /// Lets the legs down from the trunk, onto a step or down to 46 units below a height.
        /// </summary>
        /// <param name="feet">That height, as a place's.</param>
        /// <param name="place">Where all of him then is; when nothing is found, where the trunk is.</param>
        /// <returns>What the legs have found; nothing if there is nothing.</returns>
        public Footing LetDown(Vector3 trunk, float feet, out Vector3 place)
        {
            // Down to where the trunk itself would stand on it: his place is higher than that by a step.
            Meeting down = MoveTrunk(trunk, new Vector3(trunk.X, trunk.Y, feet - DROP - STEP));
            place = down.IsStopped ? down.Place + new Vector3(0f, 0f, STEP) : trunk;
            return down.IsStopped ? new Footing(down) : default;
        }

        /// <summary>
        /// From now on he is in something that he goes through, so that it does not count when it is asked whether he
        /// fits somewhere.
        /// </summary>
        public void GoThrough() => isInside = true;

        /// <summary>
        /// Whether all of him has room where his trunk and legs have come to: his head may not where he has got up, and
        /// beside a body that has turned he can be in the way as a whole where neither part is.
        /// </summary>
        public bool Fits(Vector3 place) => isInside
            ? !MoveTrunk(place - new Vector3(0f, 0f, STEP), place).IsStopped
            : !Move(place, place).BeginsInside;

        /// <summary>What is right under him.</summary>
        /// <param name="begin">The look down itself, which tells what he is in.</param>
        public Footing Under(Vector3 place, out Meeting begin)
        {
            begin = LookDown(place, CLOSE);
            if (!begin.IsStopped || Footing.IsFlat(begin.Normal))
            {
                return begin.IsStopped ? new Footing(begin) : default;
            }

            // At the foot of a steep slope that may be as close as the ground is: a little away from it he sees.
            Vector3 away = Vector3.Normalize(new Vector3(begin.Normal.X, begin.Normal.Y, 0f)) * CLOSE;
            Meeting beside = LookDown(Move(place, place + away).Place, CLOSE);
            return new Footing(beside.IsStopped && Footing.IsFlat(beside.Normal) ? beside : begin);
        }

        /// <summary>What he meets when he is moved straight down.</summary>
        public Meeting LookDown(Vector3 place, float depth) => Move(place, place - new Vector3(0f, 0f, depth));
    }
}
